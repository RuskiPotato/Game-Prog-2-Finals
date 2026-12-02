using UnityEngine;
using UnityEngine.UI;

// Volume sliders for an Options panel (main menu, pause menu, anywhere). Values are 0-1 and saved by AudioManager.
// Put it on the Options panel and assign the sliders. It re-syncs every time the panel is shown, so the handles always match the saved volume.
public class OptionsMenu : MonoBehaviour
{
    [Header("Sliders (any can be left empty)")]
    public Slider sfxSlider;
    public Slider bgmSlider;                 // the Music volume
    public Slider masterSlider;

    [Header("Preview")]
    [Tooltip("Plays a click while you drag the SFX slider so you can hear the level.")]
    public bool previewSfx = true;
    public SoundCue previewCue = SoundCue.UiClick;
    public float previewInterval = 0.15f;

    [Header("Optional")]
    public Button resetButton;               // back to default volumes

    float lastPreview;

    void Awake()
    {
        Bind(sfxSlider, v => { if (Audio != null) Audio.SfxVolume = v; Preview(); });
        Bind(bgmSlider, v => { if (Audio != null) Audio.MusicVolume = v; });
        Bind(masterSlider, v => { if (Audio != null) Audio.MasterVolume = v; });
        if (resetButton != null) resetButton.onClick.AddListener(ResetDefaults);
    }

    static AudioManager Audio { get { return AudioManager.Instance; } }

    static void Bind(Slider s, UnityEngine.Events.UnityAction<float> onChanged)
    {
        if (s == null) return;
        s.minValue = 0f;
        s.maxValue = 1f;
        s.wholeNumbers = false;
        s.onValueChanged.AddListener(onChanged);
    }

    void OnEnable() { Sync(); }

    public void Sync()
    {
        if (Audio == null) return;
        if (sfxSlider != null) sfxSlider.SetValueWithoutNotify(Audio.SfxVolume);
        if (bgmSlider != null) bgmSlider.SetValueWithoutNotify(Audio.MusicVolume);
        if (masterSlider != null) masterSlider.SetValueWithoutNotify(Audio.MasterVolume);
    }

    void Preview()
    {
        if (!previewSfx || Time.unscaledTime - lastPreview < previewInterval) return;
        lastPreview = Time.unscaledTime;
        Sfx.Play(previewCue);
    }

    public void ResetDefaults()
    {
        if (Audio == null) return;
        Audio.MasterVolume = 1f;
        Audio.MusicVolume = 0.8f;
        Audio.SfxVolume = 1f;
        Sync();
    }
}
