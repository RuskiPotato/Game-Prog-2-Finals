using System;
using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;


public static class TutorialPopups
{
    // Look comes from Resources/TutorialStyle (optional) and the card from Resources/TutorialPopup (optional prefab).
    static TutorialStyle S;
    static Vector2 cardSize = new Vector2(820, 420);

    // True while a tutorial is on screen (the pause menu ignores Esc then).
    public static bool IsOpen { get; private set; }

    // Replays the whole tutorial from anywhere (pause menu, main menu). onDone runs when it closes.
    public static void Replay(Action onDone = null)
    {
        if (IsOpen) return;
        Play(TutorialContent.ReplayPages(GameManager.Instance), onDone);
    }

    public static void Play(IList<TutorialPage> pages, Action onDone = null)
    {
        if (IsOpen || pages == null || pages.Count == 0) { onDone?.Invoke(); return; }
        var go = new GameObject("TutorialRunner");
        go.AddComponent<TutorialRunner>().Begin(pages, onDone);
    }

    public static IEnumerator Show(IList<TutorialPage> pages)
    {
        if (pages == null || pages.Count == 0 || IsOpen) yield break;

        IsOpen = true;
        S = TutorialStyle.Load();
        var v = new View();
        v.Build();

        int index = 0;
        bool finished = false;

        void Go(int i, bool animate) { index = i; v.Go(pages, i, animate); }
        void Advance() { if (index + 1 >= pages.Count) finished = true; else Go(index + 1, true); }

        v.Next.onClick.AddListener(() => { Sfx.Play(SoundCue.UiClick); Advance(); });
        if (v.Skip != null) v.Skip.onClick.AddListener(() => { Sfx.Play(SoundCue.UiBack); finished = true; });

        try
        {
            // The canvas needs one frame before its size is known.
            yield return null;
            Go(0, false);
            Sfx.Play(SoundCue.PanelOpen);
            v.Group.DOFade(1f, S.fadeTime).SetUpdate(true);
            v.StartPulse();

            while (!finished)
            {
                var page = pages[index];
                if (page.Until != null && page.Until()) Advance();
                yield return null;
            }

            Sfx.Play(SoundCue.PanelClose);
            v.KillTweens();
            v.Group.DOFade(0f, 0.2f).SetUpdate(true);
            yield return new WaitForSecondsRealtime(0.2f);
        }
        finally
        {
            v.KillTweens();
            if (v.Root != null) Object.Destroy(v.Root);
            IsOpen = false;
        }
    }

    // ---- targets: the first key whose object is on screen wins ----
    static RectTransform ResolveTarget(string[] keys)
    {
        if (keys == null) return null;
        foreach (var key in keys)
        {
            var rt = Resolve(key);
            if (rt != null) return rt;
        }
        return null;
    }

    static RectTransform Resolve(string key)
    {
        var status = Object.FindFirstObjectByType<BattleStatusView>();
        switch (key)
        {
            case "hand": return Usable(Object.FindFirstObjectByType<HandView>());
            case "odds": return status != null ? Usable(status.oddsText) : null;
            case "fate": return status != null ? Usable(status.fatePanel) : null;
            case "suspicion": return status != null ? Usable(status.suspicionPanel) : null;
            case "morale": return status != null ? Usable(status.moralePanel) : null;
            case "audacity": return status != null ? Usable(status.audacityPips) : null;
            case "enemyhp": return status != null ? Usable(status.enemyHpBar) : null;
            case "cheats":
                var cheats = Object.FindFirstObjectByType<CheatPanelView>();
                return cheats != null ? Usable(cheats.openButton) : null;
            case "fortune":
                var hud = Object.FindFirstObjectByType<BattleHud>();
                return hud != null ? Usable(hud.fortuneBtn) : null;
        }
        return null;
    }

    static RectTransform Usable(Component c) => c != null ? Usable(c.gameObject) : null;

    static RectTransform Usable(GameObject go)
    {
        if (go == null || !go.activeInHierarchy) return null;
        var rt = go.transform as RectTransform;
        return rt != null && rt.rect.width > 20f && rt.rect.height > 20f ? rt : null;
    }

    // The target's rectangle in the overlay canvas, measured from the bottom-left corner.
    static Rect ToCanvasRect(RectTransform target, RectTransform rootRt)
    {
        var corners = new Vector3[4];
        target.GetWorldCorners(corners);

        var tc = target.GetComponentInParent<Canvas>();
        Camera cam = tc != null && tc.renderMode != RenderMode.ScreenSpaceOverlay ? tc.worldCamera : null;

        Vector2 min = new Vector2(float.MaxValue, float.MaxValue), max = new Vector2(float.MinValue, float.MinValue);
        foreach (var c in corners)
        {
            Vector2 screen = RectTransformUtility.WorldToScreenPoint(cam, c);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(rootRt, screen, null, out Vector2 local);
            local -= rootRt.rect.min;
            min = Vector2.Min(min, local);
            max = Vector2.Max(max, local);
        }
        return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
    }

    // ---- where everything goes for one page ----
    struct PageLayout
    {
        public bool HasTarget, Arrow;
        public Rect Hole;              // collapsed to a point in the middle when there is no target
        public float CardY;            // card center, from the bottom of the screen
        public Vector2 From, Tip;
        public float Angle;
    }

    static PageLayout Compute(TutorialPage p, float w, float h)
    {
        var L = new PageLayout { CardY = h * 0.5f, Hole = new Rect(w * 0.5f, h * 0.5f, 0f, 0f) };
        RectTransform target = ResolveTarget(p.Targets);
        if (target == null) return L;

        var tmpRoot = View.Current != null ? View.Current.RootRt : null;
        if (tmpRoot == null) return L;

        Rect r = ToCanvasRect(target, tmpRoot);
        float pad = S.targetPadding;
        r = new Rect(r.x - pad, r.y - pad, r.width + pad * 2f, r.height + pad * 2f);
        r = Rect.MinMaxRect(Mathf.Clamp(r.xMin, 0f, w), Mathf.Clamp(r.yMin, 0f, h), Mathf.Clamp(r.xMax, 0f, w), Mathf.Clamp(r.yMax, 0f, h));
        L.HasTarget = true;
        L.Hole = r;

        // Card goes on whichever side of the screen the target is not on.
        float lowerY = h * 0.30f, upperY = h * 0.70f;
        bool targetHigh = r.center.y > h * 0.5f;
        float cy = targetHigh ? lowerY : upperY;
        if (CardRect(w, cy).Overlaps(r)) cy = targetHigh ? upperY : lowerY;
        L.CardY = cy;

        // Arrow: stem from the card to the frame, with a square head whose corner points at the target.
        Vector2 from = new Vector2(w * 0.5f, cy), to = r.center, d = to - from;
        if (d.sqrMagnitude < 1f) return L;
        Vector2 n = d.normalized;
        float s = Mathf.Min(r.width * 0.5f / Mathf.Max(Mathf.Abs(n.x), 0.001f), r.height * 0.5f / Mathf.Max(Mathf.Abs(n.y), 0.001f));
        Vector2 tip = to - n * (s + 24f);
        if (Vector2.Dot(tip - from, n) <= 30f) return L;

        L.Arrow = S.showArrow;
        L.From = from;
        L.Tip = tip;
        L.Angle = Mathf.Atan2(n.y, n.x) * Mathf.Rad2Deg;
        return L;
    }

    static Rect CardRect(float w, float centerY) =>
        new Rect(w * 0.5f - cardSize.x * 0.5f, centerY - cardSize.y * 0.5f, cardSize.x, cardSize.y);

    static Rect LerpRect(Rect a, Rect b, float t) => new Rect(
        Mathf.Lerp(a.x, b.x, t), Mathf.Lerp(a.y, b.y, t), Mathf.Lerp(a.width, b.width, t), Mathf.Lerp(a.height, b.height, t));

    // ---- the on-screen objects ----
    sealed class View
    {
        public static View Current;

        public GameObject Root;
        public RectTransform RootRt;
        public CanvasGroup Group;
        public Button Next, Skip;

        Image dimBottom, dimTop, dimLeft, dimRight, blocker;
        RectTransform frameRt;
        CanvasGroup frameShow, framePulse, arrowGroup, cardGroup;
        Image stem, head;
        RectTransform cardRt;
        TMP_Text title, body, counter, nextLabel;

        Rect holeNow;
        Sequence moveSeq;
        float t;

        float W => RootRt.rect.width;
        float H => RootRt.rect.height;

        public void Build()
        {
            Current = this;
            Root = new GameObject("TutorialOverlay", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(CanvasGroup));
            var canvas = Root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = S.sortingOrder;
            var scaler = Root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            RootRt = (RectTransform)Root.transform;
            Group = Root.GetComponent<CanvasGroup>();
            Group.alpha = 0f;

            dimBottom = MakeImage("DimBottom", Root.transform, S.dimColor);
            dimTop = MakeImage("DimTop", Root.transform, S.dimColor);
            dimLeft = MakeImage("DimLeft", Root.transform, S.dimColor);
            dimRight = MakeImage("DimRight", Root.transform, S.dimColor);
            blocker = MakeImage("HoleBlocker", Root.transform, new Color(0f, 0f, 0f, 0f));

            var frame = new GameObject("Frame", typeof(RectTransform), typeof(CanvasGroup));
            frame.transform.SetParent(Root.transform, false);
            frameRt = (RectTransform)frame.transform;
            frameShow = frame.GetComponent<CanvasGroup>();
            frameShow.blocksRaycasts = false;
            frameShow.alpha = 0f;
            var pulse = new GameObject("Pulse", typeof(RectTransform), typeof(CanvasGroup));
            pulse.transform.SetParent(frameRt, false);
            var pulseRt = (RectTransform)pulse.transform;
            pulseRt.anchorMin = Vector2.zero; pulseRt.anchorMax = Vector2.one;
            pulseRt.offsetMin = pulseRt.offsetMax = Vector2.zero;
            framePulse = pulse.GetComponent<CanvasGroup>();
            framePulse.blocksRaycasts = false;

            if (S.frameSprite != null)
            {
                var fi = MakeImage("FrameSprite", pulseRt, S.accent);
                fi.sprite = S.frameSprite;
                fi.type = Image.Type.Sliced;
                fi.raycastTarget = false;
                fi.rectTransform.anchorMin = Vector2.zero; fi.rectTransform.anchorMax = Vector2.one;
                fi.rectTransform.offsetMin = fi.rectTransform.offsetMax = Vector2.zero;
            }
            else
            {
                float f = S.frameThickness;
                MakeBar(pulseRt, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, f));
                MakeBar(pulseRt, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, f));
                MakeBar(pulseRt, new Vector2(0, 0), new Vector2(0, 1), new Vector2(0, 0.5f), new Vector2(f, 0));
                MakeBar(pulseRt, new Vector2(1, 0), new Vector2(1, 1), new Vector2(1, 0.5f), new Vector2(f, 0));
            }

            var arrow = new GameObject("Arrow", typeof(RectTransform), typeof(CanvasGroup));
            arrow.transform.SetParent(Root.transform, false);
            var arrowRt = (RectTransform)arrow.transform;
            arrowRt.anchorMin = Vector2.zero; arrowRt.anchorMax = Vector2.one;
            arrowRt.offsetMin = arrowRt.offsetMax = Vector2.zero;
            arrowGroup = arrow.GetComponent<CanvasGroup>();
            arrowGroup.blocksRaycasts = false;
            arrowGroup.alpha = 0f;
            stem = MakeImage("Stem", arrowRt, S.accent);
            head = MakeImage("Head", arrowRt, S.accent);
            stem.raycastTarget = head.raycastTarget = false;
            if (S.arrowHeadSprite != null)
            {
                head.sprite = S.arrowHeadSprite;
                head.preserveAspect = true;
                head.color = S.accent;
            }

            if (!BuildFromPrefab()) BuildDefaultCard();

            if (cardGroup == null) cardGroup = cardRt.gameObject.AddComponent<CanvasGroup>();
            cardRt.SetAsLastSibling();
        }

        // Your own card: Resources/TutorialPopup.prefab with a TutorialPopupSkin on it.
        bool BuildFromPrefab()
        {
            var prefab = Resources.Load<GameObject>("TutorialPopup");
            if (prefab == null) return false;

            var go = Object.Instantiate(prefab, Root.transform);
            var skin = go.GetComponent<TutorialPopupSkin>();
            if (skin == null || skin.title == null || skin.body == null || skin.next == null)
            {
                Debug.LogWarning("Tutorial: Resources/TutorialPopup needs a TutorialPopupSkin with Title, Body and Next assigned. Using the built-in card instead.");
                Object.Destroy(go);
                return false;
            }

            cardRt = skin.card != null ? skin.card : (RectTransform)go.transform;
            Vector2 size = cardRt.rect.size;
            cardRt.anchorMin = cardRt.anchorMax = new Vector2(0.5f, 0.5f);
            cardRt.pivot = new Vector2(0.5f, 0.5f);
            cardRt.sizeDelta = size;
            cardRt.anchoredPosition = Vector2.zero;
            cardSize = size;

            cardGroup = cardRt.GetComponent<CanvasGroup>();
            if (cardGroup == null) cardGroup = cardRt.gameObject.AddComponent<CanvasGroup>();

            title = skin.title;
            body = skin.body;
            counter = skin.counter;
            Next = skin.next;
            Skip = skin.skip;
            nextLabel = skin.nextLabel != null ? skin.nextLabel : Next.GetComponentInChildren<TMP_Text>(true);
            return true;
        }

        void BuildDefaultCard()
        {
            cardSize = new Vector2(820, 420);
            var card = MakeImage("Card", Root.transform, S.cardColor);
            if (S.cardSprite != null) { card.sprite = S.cardSprite; card.type = Image.Type.Sliced; }
            cardRt = card.rectTransform;
            cardRt.anchorMin = cardRt.anchorMax = new Vector2(0.5f, 0.5f);
            cardRt.pivot = new Vector2(0.5f, 0.5f);
            cardRt.sizeDelta = cardSize;
            cardGroup = card.gameObject.AddComponent<CanvasGroup>();
            if (S.cardSprite == null)
            {
                var outline = card.gameObject.AddComponent<Outline>();
                outline.effectColor = S.accent;
                outline.effectDistance = new Vector2(3, -3);
            }

            title = MakeText("Title", card.transform, 44, S.accent, TextAlignmentOptions.Center);
            Anchor(title.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -30), new Vector2(-60, 70));
            title.fontStyle = FontStyles.Bold;

            body = MakeText("Body", card.transform, 30, S.bodyColor, TextAlignmentOptions.TopLeft);
            Anchor(body.rectTransform, new Vector2(0, 0), new Vector2(1, 1), new Vector2(0, -110), new Vector2(-90, -220));

            counter = MakeText("Counter", card.transform, 24, new Color(S.bodyColor.r, S.bodyColor.g, S.bodyColor.b, 0.6f), TextAlignmentOptions.BottomLeft);
            Anchor(counter.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(40, 30), new Vector2(160, 40));
            counter.rectTransform.pivot = new Vector2(0, 0);

            Next = MakeButton("Next", card.transform, new Vector2(1, 0), new Vector2(-40, 30), new Vector2(190, 60), out nextLabel);
            Skip = MakeButton("Skip", card.transform, new Vector2(0.5f, 0), new Vector2(0, 30), new Vector2(150, 50), out TMP_Text skipLabel);
            skipLabel.text = "Skip";
            skipLabel.fontSize = 24;
            Skip.GetComponent<Image>().color = new Color(0.3f, 0.3f, 0.34f, 1f);
        }

        public void StartPulse() =>
            framePulse.DOFade(S.pulseMinAlpha, S.pulseTime).SetLoops(-1, LoopType.Yoyo).SetUpdate(true);

        public void KillTweens()
        {
            if (moveSeq != null && moveSeq.IsActive()) moveSeq.Kill();
            if (framePulse != null) framePulse.DOKill();
            if (Group != null) Group.DOKill();
        }

        void SetText(IList<TutorialPage> pages, int i)
        {
            var p = pages[i];
            title.text = p.Title;
            body.text = p.Body;
            if (counter != null) counter.text = $"{i + 1} / {pages.Count}";
            bool last = i == pages.Count - 1;
            bool practice = p.Until != null;
            if (nextLabel != null) nextLabel.text = last ? "Got it" : "Next";
            Next.gameObject.SetActive(!practice);
            if (Skip != null) Skip.gameObject.SetActive(practice || !last);
        }

        void ApplyHole(Rect r)
        {
            holeNow = r;
            float w = W, h = H;
            SetRect(dimBottom.rectTransform, 0, 0, w, r.yMin);
            SetRect(dimTop.rectTransform, 0, r.yMax, w, h - r.yMax);
            SetRect(dimLeft.rectTransform, 0, r.yMin, r.xMin, r.height);
            SetRect(dimRight.rectTransform, r.xMax, r.yMin, w - r.xMax, r.height);
            SetRect(blocker.rectTransform, r.x, r.y, r.width, r.height);
            SetRect(frameRt, r.x, r.y, r.width, r.height);
        }

        void ApplyArrow(PageLayout L)
        {
            if (!L.Arrow) return;
            var sr = stem.rectTransform;
            sr.anchorMin = sr.anchorMax = Vector2.zero;
            sr.pivot = new Vector2(0f, 0.5f);
            sr.anchoredPosition = L.From;
            sr.sizeDelta = new Vector2((L.Tip - L.From).magnitude, S.arrowThickness);
            stem.gameObject.SetActive(S.arrowThickness > 0f);
            sr.localRotation = Quaternion.Euler(0f, 0f, L.Angle);

            var hr = head.rectTransform;
            hr.anchorMin = hr.anchorMax = Vector2.zero;
            hr.pivot = new Vector2(0.5f, 0.5f);
            hr.anchoredPosition = L.Tip;
            hr.sizeDelta = new Vector2(S.arrowHeadSize, S.arrowHeadSize);
            hr.localRotation = Quaternion.Euler(0f, 0f, S.arrowHeadSprite != null ? L.Angle : L.Angle + 45f);
        }

        public void Go(IList<TutorialPage> pages, int i, bool animate)
        {
            var p = pages[i];
            var L = Compute(p, W, H);
            bool clickThrough = p.Until != null;
            float cardLocalY = L.CardY - H * 0.5f;

            if (!animate)
            {
                SetText(pages, i);
                ApplyHole(L.Hole);
                blocker.gameObject.SetActive(L.HasTarget && !clickThrough);
                cardRt.anchoredPosition = new Vector2(0f, cardLocalY);
                cardGroup.alpha = 1f;
                frameShow.alpha = L.HasTarget ? 1f : 0f;
                ApplyArrow(L);
                arrowGroup.alpha = L.Arrow ? 1f : 0f;
                return;
            }

            if (moveSeq != null && moveSeq.IsActive()) moveSeq.Kill();

            Rect from = holeNow;
            t = 0f;

            moveSeq = DOTween.Sequence().SetUpdate(true);
            // 1) the card and arrow dip out
            moveSeq.Append(cardGroup.DOFade(0f, 0.12f));
            moveSeq.Join(arrowGroup.DOFade(0f, 0.12f));
            // 2) swap the text, then glide the spotlight and the card to their new places
            moveSeq.AppendCallback(() =>
            {
                SetText(pages, i);
                blocker.gameObject.SetActive(L.HasTarget && !clickThrough);
            });
            moveSeq.Append(DOTween.To(() => t, x => { t = x; ApplyHole(LerpRect(from, L.Hole, t)); }, 1f, S.moveTime).SetEase(Ease.OutCubic));
            moveSeq.Join(cardRt.DOAnchorPosY(cardLocalY, S.moveTime).SetEase(Ease.OutCubic));
            moveSeq.Join(frameShow.DOFade(L.HasTarget ? 1f : 0f, S.moveTime));
            // 3) the card and arrow come back in
            moveSeq.AppendCallback(() => ApplyArrow(L));
            moveSeq.Append(cardGroup.DOFade(1f, 0.15f));
            moveSeq.Join(arrowGroup.DOFade(L.Arrow ? 1f : 0f, 0.15f));
        }
    }

    // ---- tiny UI helpers ----
    static void SetRect(RectTransform rt, float x, float y, float w, float h)
    {
        rt.anchorMin = rt.anchorMax = Vector2.zero;
        rt.pivot = Vector2.zero;
        rt.anchoredPosition = new Vector2(x, y);
        rt.sizeDelta = new Vector2(Mathf.Max(0f, w), Mathf.Max(0f, h));
        rt.localRotation = Quaternion.identity;
    }

    static void MakeBar(RectTransform parent, Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 size)
    {
        var img = MakeImage("Bar", parent, S.accent);
        img.raycastTarget = false;
        var rt = img.rectTransform;
        rt.anchorMin = aMin; rt.anchorMax = aMax; rt.pivot = pivot;
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = size;
    }

    static Image MakeImage(string name, Transform parent, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.color = color;
        return img;
    }

    static TextMeshProUGUI MakeText(string name, Transform parent, float size, Color color, TextAlignmentOptions align)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        var t = go.GetComponent<TextMeshProUGUI>();
        t.font = S.font != null ? S.font : TMP_Settings.defaultFontAsset;
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        t.raycastTarget = false;
        return t;
    }

    static Button MakeButton(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, out TMP_Text label)
    {
        var img = MakeImage(name, parent, S.buttonColor);
        if (S.buttonSprite != null) { img.sprite = S.buttonSprite; img.type = Image.Type.Sliced; }
        var rt = img.rectTransform;
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = new Vector2(anchor.x, 0);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        var btn = img.gameObject.AddComponent<Button>();
        btn.targetGraphic = img;
        var t = MakeText("Label", img.transform, 30, Color.white, TextAlignmentOptions.Center);
        t.rectTransform.anchorMin = Vector2.zero; t.rectTransform.anchorMax = Vector2.one;
        t.rectTransform.offsetMin = t.rectTransform.offsetMax = Vector2.zero;
        label = t;
        return btn;
    }

    // Stretches between two anchors with an offset and a size delta.
    static void Anchor(RectTransform rt, Vector2 min, Vector2 max, Vector2 pos, Vector2 sizeDelta)
    {
        rt.anchorMin = min; rt.anchorMax = max;
        rt.pivot = new Vector2(0.5f, max.y);
        rt.anchoredPosition = pos;
        rt.sizeDelta = sizeDelta;
    }
}

// Runs a tutorial from a button click (pause menu, main menu) and cleans itself up afterwards.
public class TutorialRunner : MonoBehaviour
{
    public void Begin(IList<TutorialPage> pages, Action onDone) => StartCoroutine(Run(pages, onDone));

    IEnumerator Run(IList<TutorialPage> pages, Action onDone)
    {
        yield return TutorialPopups.Show(pages);
        onDone?.Invoke();
        Destroy(gameObject);
    }
}
