using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Click and hover sound (and an optional hover scale) for a Button. Add it to a button, or let UiButtonFxInstaller add it automatically.
// To keep a button silent, add this component and tick Silent.
[RequireComponent(typeof(Button))]
public class UiButtonFx : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public SoundCue clickCue = SoundCue.UiClick;
    public SoundCue hoverCue = SoundCue.UiHover;
    public bool silent;

    [Header("Own sound for this button (optional: overrides the cue above)")]
    public AudioClip clickClip;
    public AudioClip hoverClip;
    [Range(0f, 1f)] public float clipVolume = 1f;
    [Tooltip("1 = no scaling. Auto-added buttons use 1 so they never fight other tweens (cards, slots).")]
    public float hoverScale = 1.05f;

    Button button;
    Vector3 baseScale;
    bool captured;

    void Awake()
    {
        button = GetComponent<Button>();
        button.onClick.AddListener(OnClick);
    }

    void OnDestroy()
    {
        transform.DOKill();
        if (button != null) button.onClick.RemoveListener(OnClick);
    }

    void OnDisable()
    {
        if (captured) { transform.DOKill(); transform.localScale = baseScale; }
    }

    void OnClick()
    {
        if (silent) return;
        if (clickClip != null) { if (AudioManager.Instance != null) AudioManager.Instance.PlayClip(clickClip, clipVolume); }
        else Sfx.Play(clickCue);
    }

    public void OnPointerEnter(PointerEventData e)
    {
        if (button == null || !button.interactable) return;
        if (!silent)
        {
            if (hoverClip != null) { if (AudioManager.Instance != null) AudioManager.Instance.PlayClip(hoverClip, clipVolume); }
            else Sfx.Play(hoverCue);
        }

        if (Mathf.Approximately(hoverScale, 1f)) return;
        if (!captured) { baseScale = transform.localScale; captured = true; }
        transform.DOKill();
        transform.DOScale(baseScale * hoverScale, 0.12f).SetEase(Ease.OutQuad).SetUpdate(true);
    }

    public void OnPointerExit(PointerEventData e)
    {
        if (!captured) return;
        transform.DOKill();
        transform.DOScale(baseScale, 0.12f).SetEase(Ease.OutQuad).SetUpdate(true);
    }
}
