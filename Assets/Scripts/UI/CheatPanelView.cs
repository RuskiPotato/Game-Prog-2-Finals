using System;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

public class CheatPanelView : MonoBehaviour {
    [Header("Panel")]
    public GameObject panel;                
    public RectTransform gridRoot;          
    public CardView cardPrefab;              

    [Header("Buttons")]
    public Button openButton;              
    public Button closeButton;              
    public bool hideOpenButtonUntilUnlocked = true;

    [Header("Slide animation")]
    public RectTransform slideTarget;
    [Min(0f)] public float openDuration = 0.35f;
    [Min(0f)] public float closeDuration = 0.22f;
    public Ease openEase = Ease.OutBack;
    public Ease closeEase = Ease.InCubic;
    public float hiddenMargin = 24f;
    public bool useUnscaledTime = true;

    [Header("Hover")]
    public float hoverScale = 1.06f;

    public event Action<ICard> CardClicked;
    public bool IsOpen { get; private set; }

    readonly List<ICard> order = new List<ICard>();
    readonly Dictionary<ICard, CardView> views = new Dictionary<ICard, CardView>();

    RectTransform slideRect;
    Vector2 shownPos;
    bool shownPosCaptured;
    Tween slide;

    void Awake() {
        if (openButton != null) openButton.onClick.AddListener(Toggle);
        if (closeButton != null) closeButton.onClick.AddListener(Close);
        CaptureShownPos();
        IsOpen = false;
        HideImmediate();
    }

    void OnDestroy() { slide?.Kill(); }

    void CaptureShownPos() {
        if (shownPosCaptured) return;
        slideRect = slideTarget != null ? slideTarget : (panel != null ? panel.GetComponent<RectTransform>() : null);
        if (slideRect == null) return;
        shownPos = slideRect.anchoredPosition;
        shownPosCaptured = true;
    }


    public void Build(IEnumerable<ICard> cheats) {
        Clear();
        if (cheats == null) return;
        if (cardPrefab == null || gridRoot == null) {
            Debug.LogError("CheatPanelView: assign Card Prefab and Grid Root in the Inspector.", this);
            return;
        }

        foreach (var card in cheats) {
            if (card == null) continue;
            var view = Instantiate(cardPrefab, gridRoot);
            var captured = card;
            view.Clicked += () => CardClicked?.Invoke(captured);
            order.Add(card);
            views[card] = view;
        }
    }

    void Clear() {
        foreach (var view in views.Values) if (view != null) Destroy(view.gameObject);
        order.Clear();
        views.Clear();
    }


    public void Refresh(BattleContext ctx) {
        bool anyUnlocked = false;
        foreach (var card in order) {
            var view = views[card];
            bool unlocked = card.IsAvailable(ctx);
            anyUnlocked |= unlocked;
            view.gameObject.SetActive(unlocked);
            if (unlocked) view.Set(card.Title, card.CostText(ctx), card.DetailText(ctx), card.Art, card.Kind, card.CanPlay(ctx));
            else view.transform.localScale = Vector3.one;
        }

        if (openButton != null) {
            if (hideOpenButtonUntilUnlocked) openButton.gameObject.SetActive(anyUnlocked);
            openButton.interactable = ctx.CanAct;
        }
        if (!ctx.CanAct && IsOpen) Close();
    }

    public void Open() { if (!IsOpen) { IsOpen = true; Show(); } }
    public void Close() { if (IsOpen) { IsOpen = false; Hide(); } }
    public void Toggle() { if (IsOpen) Close(); else Open(); }

    float HiddenDistance() {
        float distance = slideRect.rect.height;
        var canvas = slideRect.GetComponentInParent<Canvas>();
        var root = canvas != null ? canvas.rootCanvas.transform as RectTransform : null;
        if (root != null) {
            var panelCorners = new Vector3[4];
            var rootCorners = new Vector3[4];
            slideRect.GetWorldCorners(panelCorners);
            root.GetWorldCorners(rootCorners);
            float scale = Mathf.Max(0.0001f, slideRect.lossyScale.y);
            distance = Mathf.Max(distance, (panelCorners[1].y - rootCorners[0].y) / scale);   // [1] = top-left, [0] = bottom-left
        }
        return distance + hiddenMargin;
    }

    void Show() {
        if (panel == null) return;
        CaptureShownPos();
        slide?.Kill();
        bool wasVisible = panel.activeSelf;
        panel.SetActive(true);
        if (slideRect == null || openDuration <= 0f) return;

        if (!wasVisible) {
            slideRect.anchoredPosition = shownPos;
            UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate(slideRect);
            slideRect.anchoredPosition = shownPos + Vector2.down * HiddenDistance();
        }
        slide = DOTween.To(() => slideRect.anchoredPosition, v => slideRect.anchoredPosition = v, shownPos, openDuration)
            .SetEase(openEase).SetUpdate(useUnscaledTime).SetLink(panel);
    }

    void Hide() {
        if (panel == null) return;
        slide?.Kill();
        if (slideRect == null || closeDuration <= 0f || !panel.activeInHierarchy) { HideImmediate(); return; }
        slide = DOTween.To(() => slideRect.anchoredPosition, v => slideRect.anchoredPosition = v, shownPos + Vector2.down * HiddenDistance(), closeDuration)
            .SetEase(closeEase).SetUpdate(useUnscaledTime).SetLink(panel).OnComplete(HideImmediate);
    }

    void HideImmediate() {
        slide?.Kill();
        if (slideRect != null && shownPosCaptured) slideRect.anchoredPosition = shownPos;
        if (panel != null) panel.SetActive(false);
    }
}
