
using System.Collections;
using DG.Tweening;
using TMPro;
using UnityEngine;

// The clash on screen: both dice trays, the two combatants sliding together,
// and the floating CLASH WON/LOST/TIED text.
// BattleHud forwards the IBattleView dice/clash calls here.
public class ClashPresenter : MonoBehaviour
{
    [Header("Dice")]
    public DiceTray diceTray;
    public DiceTray enemyDiceTray;

    [Header("Clash presentation")]
    public RectTransform heroCombatant;
    public RectTransform enemyCombatant;
    public float clashMovePixels = 58f;
    public float clashMoveDuration = 0.28f;
    public float clashResultDuration = 0.95f;
    public float clashWinnerPushPixels = 82f;
    public float clashLoserPushPixels = 80f;

    [Header("Clash cards (optional): the hero and enemy action cards beside the dice")]
    public RectTransform heroCard;           // the panel BattleStatusView > Hero Action Panel
    public RectTransform enemyCard;          // BattleStatusView > Enemy Action Panel
    public float cardApproachPixels = 36f;
    public float cardScaleUp = 1.06f;
    public float cardLoserAlpha = 0.55f;

    [Header("Final power (die + attack modifier)")]
    public bool powerOnDice = true;          // true: the kept die itself shows the final power (see Dice > Mod Label)
    public TMP_Text heroPowerText;           // optional text fallback / extra readout under the hero tray
    public TMP_Text enemyPowerText;          // same for the enemy tray
    public int powerDelayFrames = 8;         // frames to wait after the dice settle
    public float powerCountDuration = 0.35f; // die value ticks up to the final total
    public string powerLabel = "POWER";
    public Color positiveModColor = new Color(0.45f, 1f, 0.55f);
    public Color negativeModColor = new Color(1f, 0.45f, 0.4f);

    Vector2 heroHome, enemyHome;
    bool clashPositionsCached;
    Canvas rootCanvas;

    void Awake()
    {
        if (heroCombatant == null)
        {
            var go = GameObject.Find("HeroImage");
            if (go != null)
                heroCombatant = go.GetComponent<RectTransform>();
        }

        if (enemyCombatant == null)
        {
            var go = GameObject.Find("EnemyImage");
            if (go != null)
                enemyCombatant = go.GetComponent<RectTransform>();
        }

        rootCanvas = GetComponentInParent<Canvas>();

        if (rootCanvas == null)
            rootCanvas = FindFirstObjectByType<Canvas>();

        CacheClashPositions();
    }

    // Party mode: the hero that clashes is whichever slot is active, so BattleHud hands it over here.
    public void SetHeroCombatant(RectTransform combatant)
    {
        if (combatant == null || combatant == heroCombatant)
            return;

        heroCombatant = combatant;
        CacheClashPositions();
    }

    public void ClearDice()
    {
        HidePower(heroPowerText);
        HidePower(enemyPowerText);

        if (diceTray != null)
            diceTray.Clear();

        if (enemyDiceTray != null)
            enemyDiceTray.Clear();
    }

    public IEnumerator Tumble(int diceCount, int fortuneIndex = -1)
    {
        if (diceTray == null)
            yield break;

        yield return diceTray.Tumble(diceCount, fortuneIndex: fortuneIndex);
    }

    public void ShowRoll(RollResult roll)
    {
        if (diceTray != null)
            diceTray.ShowRoll(roll);
    }

    public IEnumerator TumbleEnemy(int diceCount)
    {
        if (enemyDiceTray == null)
            yield break;

        yield return enemyDiceTray.Tumble(diceCount);
    }

    public void ShowEnemyRoll(int[] dice, int keptIndex)
    {
        if (enemyDiceTray != null)
            enemyDiceTray.ShowValues(dice, keptIndex);
    }

    public IEnumerator TumbleClash(
        int heroDiceCount,
        int enemyDiceCount,
        int heroFortuneIndex = -1)
    {
        Coroutine hero = diceTray != null
            ? StartCoroutine(diceTray.Tumble(heroDiceCount, 0.72f, 0.045f, heroFortuneIndex))
            : null;

        Coroutine enemy = enemyDiceTray != null
            ? StartCoroutine(enemyDiceTray.Tumble(enemyDiceCount, 0.72f, 0.045f))
            : null;

        if (hero != null)
            yield return hero;

        if (enemy != null)
            yield return enemy;
    }

    // The modifier never changes the dice themselves, so the total is shown separately:
    // a few frames after the dice land, "POWER 9" pops in and counts up with the modifier beside it.
    public IEnumerator ShowFinalPower(int heroDie, int heroMod, int heroTotal, int enemyDie, int enemyMod, int enemyTotal)
    {
        bool onDice = powerOnDice && (diceTray != null || enemyDiceTray != null);
        if (!onDice && heroPowerText == null && enemyPowerText == null)
            yield break;

        for (int i = 0; i < powerDelayFrames; i++)
            yield return null;

        if (onDice)
        {
            if (diceTray != null && heroTotal != int.MinValue) diceTray.ShowPower(heroDie, heroMod, heroTotal);
            if (enemyTotal >= 0 && enemyDiceTray != null) enemyDiceTray.ShowPower(enemyDie, enemyMod, enemyTotal);
            yield return new WaitForSeconds(0.9f);
            yield break;
        }

        if (heroTotal != int.MinValue) PopPower(heroPowerText, heroDie, heroMod, heroTotal);
        if (enemyTotal >= 0)
            PopPower(enemyPowerText, enemyDie, enemyMod, enemyTotal);

        yield return new WaitForSeconds(powerCountDuration + 0.2f);
    }

    void PopPower(TMP_Text label, int die, int mod, int total)
    {
        if (label == null)
            return;

        label.DOKill();
        label.transform.DOKill();
        label.gameObject.SetActive(true);
        label.alpha = 0f;
        label.transform.localScale = Vector3.one * 0.6f;

        string modHex = ColorUtility.ToHtmlStringRGB(mod < 0 ? negativeModColor : positiveModColor);
        string modPart = mod == 0 ? "" : $"  <size=65%><color=#{modHex}>({die}{mod:+0;-0})</color></size>";

        label.DOFade(1f, 0.12f).SetUpdate(true);
        label.transform.DOScale(1f, 0.25f).SetEase(Ease.OutBack).SetUpdate(true);

        int shown = die;
        DOTween.To(() => shown, v => {
            shown = v;
            if (label != null) label.text = $"{powerLabel} {shown}{(shown == total ? modPart : "")}";
        }, total, mod == 0 ? 0.01f : powerCountDuration).SetEase(Ease.OutCubic).SetUpdate(true).SetTarget(label);
    }

    void HidePower(TMP_Text label)
    {
        if (label == null)
            return;

        label.DOKill();
        label.transform.DOKill();
        label.gameObject.SetActive(false);
    }

    void CacheClashPositions()
    {
        if (heroCombatant != null)
            heroHome = heroCombatant.anchoredPosition;

        if (enemyCombatant != null)
            enemyHome = enemyCombatant.anchoredPosition;

        clashPositionsCached =
            heroCombatant != null &&
            enemyCombatant != null;
    }

    public IEnumerator ClashApproach()
    {
        CardsApproach();
        Sfx.Play(SoundCue.ClashApproach);

        // Re-read in case layout groups moved the units since Awake.
        CacheClashPositions();

        if (!clashPositionsCached)
            yield break;

        yield return MoveCombatants(
            heroHome + Vector2.right * clashMovePixels,
            enemyHome + Vector2.left * clashMovePixels,
            clashMoveDuration
        );
    }

    IEnumerator MoveCombatants(
        Vector2 heroTarget,
        Vector2 enemyTarget,
        float duration)
    {
        if (!clashPositionsCached)
            yield break;

        Vector2 h = heroCombatant.anchoredPosition;
        Vector2 e = enemyCombatant.anchoredPosition;

        float t = 0f;

        while (t < duration)
        {
            t += Time.deltaTime;

            float eased = Mathf.SmoothStep(
                0f,
                1f,
                Mathf.Clamp01(t / duration)
            );

            heroCombatant.anchoredPosition =
                Vector2.LerpUnclamped(h, heroTarget, eased);

            enemyCombatant.anchoredPosition =
                Vector2.LerpUnclamped(e, enemyTarget, eased);

            yield return null;
        }

        heroCombatant.anchoredPosition = heroTarget;
        enemyCombatant.anchoredPosition = enemyTarget;
    }

    // Original method retained for compatibility with existing calls.
    public IEnumerator ClashOutcome(bool heroWon, bool enemyWon)
    {
        yield return ClashOutcome(heroWon, enemyWon, false);
    }

    // New overload supports ties.
    public IEnumerator ClashOutcome(
        bool heroWon,
        bool enemyWon,
        bool tied)
    {
        CardsOutcome(heroWon, enemyWon, tied);
        Sfx.Play(SoundCue.ClashImpact);
        Sfx.Play(tied ? SoundCue.ClashTied : heroWon ? SoundCue.ClashWon : enemyWon ? SoundCue.ClashLost : SoundCue.Miss);
        yield return ClashOutcomeCore(heroWon, enemyWon, tied);
        CardsReset(0.22f);
    }

    IEnumerator ClashOutcomeCore(
        bool heroWon,
        bool enemyWon,
        bool tied)
    {
        string label = tied
            ? "CLASH TIED!"
            : heroWon
                ? "CLASH WON!"
                : enemyWon
                    ? "CLASH LOST!"
                    : "BOTH MISSED";

        if (clashPositionsCached)
        {
            Vector2 heroTarget = heroHome;
            Vector2 enemyTarget = enemyHome;

            if (heroWon)
            {
                heroTarget +=
                    Vector2.right * clashWinnerPushPixels;

                enemyTarget +=
                    Vector2.left * clashLoserPushPixels;
            }
            else if (enemyWon)
            {
                enemyTarget +=
                    Vector2.left * clashWinnerPushPixels;

                heroTarget +=
                    Vector2.right * clashLoserPushPixels;
            }

            // On a tie, neither combatant gets pushed back.
            yield return MoveCombatants(
                heroTarget,
                enemyTarget,
                0.16f
            );

            Color resultColor = tied
                ? Color.white
                : heroWon
                    ? new Color(0.28f, 1f, 0.48f)
                    : enemyWon
                        ? new Color(1f, 0.28f, 0.25f)
                        : Color.white;

            RectTransform textTarget =
                heroWon
                    ? heroCombatant
                    : enemyWon
                        ? enemyCombatant
                        : null;

            ShowFloatingClashText(
                label,
                textTarget,
                resultColor
            );

            yield return new WaitForSeconds(
                clashResultDuration
            );

            // Return both combatants to their original positions.
            yield return MoveCombatants(
                heroHome,
                enemyHome,
                0.22f
            );
        }
        else
        {
            ShowFloatingClashText(
                label,
                null,
                Color.white
            );

            yield return new WaitForSeconds(
                clashResultDuration
            );
        }
    }

    // ---------------- Clash cards (DOTween) ----------------
    Vector2 heroCardHome, enemyCardHome;
    Vector3 heroCardScale = Vector3.one, enemyCardScale = Vector3.one;
    bool cardsOut;

    void CacheCards()
    {
        if (cardsOut)
            return;                          // already displaced: keep the real home positions

        if (heroCard != null) { heroCardHome = heroCard.anchoredPosition; heroCardScale = heroCard.localScale; }
        if (enemyCard != null) { enemyCardHome = enemyCard.anchoredPosition; enemyCardScale = enemyCard.localScale; }
    }

    static CanvasGroup GroupOf(RectTransform r)
    {
        var g = r.GetComponent<CanvasGroup>();
        return g != null ? g : r.gameObject.AddComponent<CanvasGroup>();
    }

    // Both cards slide toward the middle and grow a little as the combatants close in.
    void CardsApproach()
    {
        if (heroCard == null && enemyCard == null)
            return;

        CacheCards();
        cardsOut = true;

        if (heroCard != null)
        {
            heroCard.DOKill();
            heroCard.DOAnchorPos(heroCardHome + Vector2.right * cardApproachPixels, clashMoveDuration).SetEase(Ease.OutCubic).SetUpdate(true);
            heroCard.DOScale(heroCardScale * cardScaleUp, clashMoveDuration).SetEase(Ease.OutBack).SetUpdate(true);
        }

        if (enemyCard != null)
        {
            enemyCard.DOKill();
            enemyCard.DOAnchorPos(enemyCardHome + Vector2.left * cardApproachPixels, clashMoveDuration).SetEase(Ease.OutCubic).SetUpdate(true);
            enemyCard.DOScale(enemyCardScale * cardScaleUp, clashMoveDuration).SetEase(Ease.OutBack).SetUpdate(true);
        }
    }

    // Winner's card punches; loser's card shakes and dims. A tie gives both a small bump.
    void CardsOutcome(bool heroWon, bool enemyWon, bool tied)
    {
        if (heroCard == null && enemyCard == null)
            return;

        CacheCards();
        cardsOut = true;

        ResolveCard(heroCard, heroCardHome + Vector2.right * cardApproachPixels, heroCardScale, tied ? 0 : heroWon ? 1 : enemyWon ? -1 : 0);
        ResolveCard(enemyCard, enemyCardHome + Vector2.left * cardApproachPixels, enemyCardScale, tied ? 0 : enemyWon ? 1 : heroWon ? -1 : 0);
    }

    // result: 1 = won, -1 = lost, 0 = tie or nobody
    void ResolveCard(RectTransform card, Vector2 pos, Vector3 baseScale, int result)
    {
        if (card == null)
            return;

        card.DOKill();
        card.anchoredPosition = pos;
        card.localScale = baseScale * cardScaleUp;

        if (result > 0)
        {
            card.DOPunchScale(baseScale * 0.16f, 0.4f, 6, 0.6f).SetUpdate(true);
        }
        else if (result < 0)
        {
            card.DOShakeAnchorPos(0.35f, 14f, 22, 90f, false, true).SetUpdate(true);
            GroupOf(card).DOFade(cardLoserAlpha, 0.2f).SetUpdate(true);
        }
        else
        {
            card.DOPunchScale(baseScale * 0.07f, 0.3f, 5, 0.6f).SetUpdate(true);
        }
    }

    // Cards glide home and return to full opacity.
    void CardsReset(float duration)
    {
        ResetCard(heroCard, heroCardHome, heroCardScale, duration);
        ResetCard(enemyCard, enemyCardHome, enemyCardScale, duration);
        cardsOut = false;
    }

    static void ResetCard(RectTransform card, Vector2 home, Vector3 baseScale, float duration)
    {
        if (card == null)
            return;

        card.DOKill();
        card.DOAnchorPos(home, duration).SetEase(Ease.InOutQuad).SetUpdate(true);
        card.DOScale(baseScale, duration).SetEase(Ease.InOutQuad).SetUpdate(true);
        GroupOf(card).DOFade(1f, duration).SetUpdate(true);
    }

    void OnDestroy()
    {
        if (heroCard != null) heroCard.DOKill();
        if (enemyCard != null) enemyCard.DOKill();
    }

    void ShowFloatingClashText(
        string message,
        RectTransform target,
        Color color)
    {
        if (rootCanvas == null)
            return;

        var go = new GameObject(
            "FloatingClashResult",
            typeof(RectTransform),
            typeof(CanvasGroup),
            typeof(TextMeshProUGUI)
        );

        var rect = go.GetComponent<RectTransform>();

        rect.SetParent(rootCanvas.transform, false);
        rect.sizeDelta = new Vector2(440f, 72f);

        Vector2 localPoint = Vector2.zero;

        if (target != null)
        {
            Vector2 screen =
                RectTransformUtility.WorldToScreenPoint(
                    rootCanvas.worldCamera,
                    target.position
                );

            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                rootCanvas.transform as RectTransform,
                screen,
                rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay
                    ? null
                    : rootCanvas.worldCamera,
                out localPoint
            );

            localPoint += new Vector2(0f, 125f);
        }

        rect.anchoredPosition = localPoint;

        var text = go.GetComponent<TextMeshProUGUI>();

        text.text = message;
        text.font = TMP_Settings.defaultFontAsset;
        text.fontSize = 38f;
        text.fontStyle = FontStyles.Bold;
        text.alignment = TextAlignmentOptions.Center;
        text.color = color;
        text.outlineWidth = 0.18f;
        text.outlineColor = Color.black;

        StartCoroutine(
            FadeFloatingText(
                rect,
                go.GetComponent<CanvasGroup>()
            )
        );
    }

    IEnumerator FadeFloatingText(
        RectTransform rect,
        CanvasGroup group)
    {
        float duration = clashResultDuration;

        Vector2 start = rect.anchoredPosition;
        float t = 0f;

        while (t < duration)
        {
            t += Time.deltaTime;

            float p = Mathf.Clamp01(t / duration);

            rect.anchoredPosition =
                start + Vector2.up * (34f * p);

            group.alpha = p < 0.7f
                ? 1f
                : 1f - (p - 0.7f) / 0.3f;

            yield return null;
        }

        Destroy(rect.gameObject);
    }
}
