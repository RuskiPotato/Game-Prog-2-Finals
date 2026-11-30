using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// One die on screen. Regular dice and Malice dice can look different: give the prefab (or a second prefab)
// a Malice sprite and tint below. Anything left empty keeps the regular look.
public class Dice : MonoBehaviour {
    public Image background;
    public TMP_Text label;
    public Color normal = Color.white;
    public Color lowest = new Color(0.7f, 0.3f, 1f);        // highlight for the kept die

    [Header("Malice dice (the extra dice Destiny adds) - all optional")]
    public Sprite normalSprite;                              // empty = keep whatever sprite the prefab already has
    public Sprite maliceSprite;                              // the different image for Malice dice
    public Color maliceNormal = Color.white;
    public Color maliceLowest = new Color(0.7f, 0.3f, 1f);

    [Header("Fortune Die (optional distinct look)")]
    public Sprite fortuneSprite;
    public Color fortuneNormal = new Color(0.35f, 0.85f, 0.55f);
    public Color fortuneKept = new Color(0.15f, 1f, 0.4f);

    [Header("Final power (optional): the attack modifier shown on the kept die")]
    public TMP_Text modLabel;                                // small child text above the die, e.g. "+3". Start inactive.
    public Image powerGlow;                                  // optional glow/outline Image behind the die. Start inactive.
    public Color positiveModColor = new Color(0.45f, 1f, 0.55f);
    public Color negativeModColor = new Color(1f, 0.45f, 0.4f);
    public float powerCountDuration = 0.35f;

    Sprite prefabSprite;
    bool captured;

    public void Show(int value, bool isLowest) => Show(value, isLowest, false);

    public void Show(int value, bool isKept, bool isMalice) =>
        Show(value, isKept, isMalice, false);

    public void Show(int value, bool isKept, bool isMalice, bool isFortune) {
        gameObject.SetActive(true);
        ClearPower();
        if (!captured) { prefabSprite = background.sprite; captured = true; }

        label.text = value.ToString();
        if (isFortune) {
            background.sprite = fortuneSprite != null
                ? fortuneSprite
                : normalSprite != null ? normalSprite : prefabSprite;
            background.color = isKept ? fortuneKept : fortuneNormal;
        }
        else if (isMalice) {
            if (maliceSprite != null) background.sprite = maliceSprite;
            else background.sprite = normalSprite != null ? normalSprite : prefabSprite;
            background.color = isKept ? maliceLowest : maliceNormal;
        } else {
            background.sprite = normalSprite != null ? normalSprite : prefabSprite;
            background.color = isKept ? lowest : normal;
        }
    }

    // The die face counts from its rolled value up to the final power (die + attack modifier),
    // while the modifier pops in above it and drops into the die.
    public void ShowPower(int die, int mod, int total) {
        if (!gameObject.activeSelf) return;
        ClearPower();
        Sfx.Play(SoundCue.PowerTick);

        if (powerGlow != null) {
            powerGlow.gameObject.SetActive(true);
            powerGlow.DOFade(1f, 0.15f).From(0f).SetUpdate(true);
        }

        var seq = DOTween.Sequence().SetUpdate(true).SetTarget(this);

        if (mod != 0 && modLabel != null) {
            modLabel.gameObject.SetActive(true);
            modLabel.text = mod.ToString("+0;-0");
            Sfx.Play(SoundCue.PowerMod);
            modLabel.color = mod < 0 ? negativeModColor : positiveModColor;
            var rt = modLabel.rectTransform;
            Vector2 home = rt.anchoredPosition;
            modLabel.alpha = 0f;
            rt.localScale = Vector3.one * 0.5f;
            seq.Append(modLabel.DOFade(1f, 0.1f));
            seq.Join(rt.DOScale(1.2f, 0.18f).SetEase(Ease.OutBack));
            seq.AppendInterval(0.1f);
            // drop into the die as the number ticks up
            seq.Append(rt.DOAnchorPos(Vector2.zero, 0.18f).SetEase(Ease.InCubic));
            seq.Join(modLabel.DOFade(0f, 0.18f));
            seq.AppendCallback(() => { modLabel.gameObject.SetActive(false); rt.anchoredPosition = home; });
        }

        int shown = die;
        seq.Append(DOTween.To(() => shown, v => { shown = v; label.text = shown.ToString(); }, total, mod == 0 ? 0.01f : powerCountDuration).SetEase(Ease.OutCubic));
        seq.Join(transform.DOPunchScale(Vector3.one * 0.25f, 0.3f, 6, 0.6f));
        seq.AppendCallback(() => { label.text = total.ToString(); Sfx.Play(SoundCue.PowerLand); });
    }

    void ClearPower() {
        DOTween.Kill(this);
        if (modLabel != null) modLabel.gameObject.SetActive(false);
        if (powerGlow != null) powerGlow.gameObject.SetActive(false);
    }

    void OnDestroy() => DOTween.Kill(this);

    public void Hide() { ClearPower(); gameObject.SetActive(false); }
}
