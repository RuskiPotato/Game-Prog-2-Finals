using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The Fortune Die button: arm it before acting, Audacity is paid when you roll.
// No scene setup needed: if nothing is assigned, the button is cloned from the Cheats button (so it matches the
// Bottom Bar) and placed just below it. To use your own, assign Fortune Button / Fortune Label on BattleHud.
public partial class BattleHud
{
    [Header("Fortune Die")]
    public Button fortuneBtn;
    public TMP_Text fortuneLabel;
    [Tooltip("Vertical gap between the Cheats button and the cloned Fortune Die button.")]
    public float fortuneButtonGap = 6f;
    public Color fortuneArmedColor = new Color(1f, 0.82f, 0.25f, 1f);

    Image fortuneImage;
    Color fortuneIdleColor = Color.white;

    void SetupFortuneButton()
    {
        if (fortuneBtn == null)
            fortuneBtn = CloneFromCheatsButton();

        if (fortuneBtn == null)
        {
            Debug.LogWarning("BattleHud: no Fortune Die button. Assign Fortune Button, or assign the Cheat Panel's Open Button so one can be cloned. The Fortune Die can't be armed without it.", this);
            return;
        }

        if (fortuneLabel == null)
            fortuneLabel = fortuneBtn.GetComponentInChildren<TMP_Text>(true);

        fortuneImage = fortuneBtn.targetGraphic as Image;
        if (fortuneImage != null)
            fortuneIdleColor = fortuneImage.color;

        fortuneBtn.onClick.AddListener(() => FortuneClicked?.Invoke());
        fortuneBtn.gameObject.SetActive(false);
    }

    Button CloneFromCheatsButton()
    {
        var source = cheatPanel != null ? cheatPanel.openButton : null;
        if (source == null)
            return null;

        var clone = Instantiate(source.gameObject, source.transform.parent);
        clone.name = "FortuneDie";

        var rt = clone.GetComponent<RectTransform>();
        var srcRt = source.GetComponent<RectTransform>();
        if (rt != null && srcRt != null)
            rt.anchoredPosition = srcRt.anchoredPosition + new Vector2(0f, -(srcRt.rect.height + fortuneButtonGap));

        var button = clone.GetComponent<Button>();
        if (button != null)
            button.onClick = new Button.ButtonClickedEvent();     // drop anything copied from the Cheats button

        return button;
    }

    void RefreshFortuneButton(BattleContext ctx)
    {
        if (fortuneBtn == null)
            return;

        bool show = ctx.State == BattleState.HeroTurn && ctx.FortuneAvailable;
        SetActive(fortuneBtn.gameObject, show);
        if (!show)
            return;

        bool armed = ctx.FortuneArmed;
        bool affordable = ctx.CanAffordFortune;
        int cost = ctx.FortuneCost;

        fortuneBtn.interactable = armed || affordable;

        if (fortuneImage != null)
            fortuneImage.color = armed ? fortuneArmedColor : fortuneIdleColor;

        if (fortuneLabel != null)
        {
            string price = cost > 0 ? $"-{cost} Audacity" : "free";
            fortuneLabel.text = armed
                ? "FORTUNE DIE: ON"
                : affordable ? $"Fortune Die ({price})" : $"Fortune Die (need {cost} Audacity)";
        }
    }
}
