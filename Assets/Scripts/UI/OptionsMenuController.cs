using TMPro;
using UnityEngine;
using UnityEngine.UI;


public class OptionsMenuController : MonoBehaviour
{
    [Header("Sliders")]
    public Slider sfxSlider;
    public Slider bgmSlider;
    public Slider masterSlider;                // optional

    [Header("Optional % readouts")]
    public TMP_Text sfxValueText;
    public TMP_Text bgmValueText;
    public TMP_Text masterValueText;

    [Header("Feedback")]
    public bool previewSfx = true;
    public float previewInterval = 0.15f;

    float lastPreview;
    bool bound;

    void Awake()
    {
        Bind(sfxSlider, v => { if (AudioManager.Instance != null) AudioManager.Instance.SfxVolume = v; Show(sfxValueText, v); Preview(); });
        Bind(bgmSlider, v => { if (AudioManager.Instance != null) AudioManager.Instance.MusicVolume = v; Show(bgmValueText, v); });
        Bind(masterSlider, v => { if (AudioManager.Instance != null) AudioManager.Instance.MasterVolume = v; Show(masterValueText, v); });
        bound = true;
    }

    // Every time the panel opens, show the saved values (without firing the change events).
    void OnEnable()
    {
        var a = AudioManager.Instance;
        if (a == null) return;
        Set(sfxSlider, sfxValueText, a.SfxVolume);
        Set(bgmSlider, bgmValueText, a.MusicVolume);
        Set(masterSlider, masterValueText, a.MasterVolume);
    }

    void Bind(Slider s, UnityEngine.Events.UnityAction<float> onChanged)
    {
        if (s == null) return;
        s.wholeNumbers = false;
        s.minValue = 0f;
        s.maxValue = 1f;
        s.onValueChanged.AddListener(onChanged);
    }

    static void Set(Slider s, TMP_Text label, float v)
    {
        if (s != null) s.SetValueWithoutNotify(v);
        Show(label, v);
    }

    static void Show(TMP_Text label, float v)
    {
        if (label != null) label.text = Mathf.RoundToInt(v * 100f) + "%";
    }

    void Preview()
    {
        if (!bound || !previewSfx || !isActiveAndEnabled) return;
        if (Time.unscaledTime - lastPreview < previewInterval) return;
        lastPreview = Time.unscaledTime;
        Sfx.Play(SoundCue.UiClick);
    }
}
