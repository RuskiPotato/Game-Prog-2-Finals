using System.Collections;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem;
#endif

public class PauseMenu : MonoBehaviour
{
    [Header("Panel)")]
    public GameObject panel;
    public CanvasGroup group;                 
    public RectTransform window;              

    [Header("Masked transitio")]
    public RectTransform maskRect;             // has Mask + a circle Image; its size is animated
    public RectTransform maskContent;          // full-screen child of maskRect holding the dim + window
    public RectTransform irisOrigin;           // where the circle grows from (e.g. the Pause button). Empty = screen centre
    public float irisDuration = 0.45f;
    public Ease irisEase = Ease.InOutCubic;

    [Header("Buttons")]
    public Button openButton; 
    public Button resumeButton;
    public Button mainMenuButton;
    public Button quitButton;                
    
    [Header("Tutorial (replay)")]
    [Tooltip("Replays the tutorial. Leave empty and one is cloned from the Options button.")]
    public Button tutorialButton;

    [Header("Option")]
    public Button optionsButton;
    public GameObject optionsPanel;
    public Button optionsBackButton;

    [Header("Volume (0-1 sliders)")]
    public Slider masterSlider;
    public Slider musicSlider;
    public Slider sfxSlider;

    [Header("Leave")]
    public string mainMenuScene = "MainMenu";
    public string confirmText = "SURE?";

    public bool IsPaused { get; private set; }

    float prevTimeScale = 1f;
    TMP_Text menuLabel;
    string menuLabelDefault;
    Coroutine confirmRoutine;
    bool confirming;

    void Awake()
    {
        if (panel != null) panel.SetActive(false);
        if (optionsPanel != null) optionsPanel.SetActive(false);

        if (openButton != null) openButton.onClick.AddListener(Open);
        if (resumeButton != null) resumeButton.onClick.AddListener(Close);
        if (mainMenuButton != null)
        {
            mainMenuButton.onClick.AddListener(OnMainMenu);
            menuLabel = mainMenuButton.GetComponentInChildren<TMP_Text>();
            if (menuLabel != null) menuLabelDefault = menuLabel.text;
        }
        if (tutorialButton == null && optionsButton != null) tutorialButton = CloneButton(optionsButton, "TutorialButton", "Tutorial");
        if (tutorialButton != null) tutorialButton.onClick.AddListener(OnTutorial);
        if (optionsButton != null) optionsButton.onClick.AddListener(() => ShowOptions(true));
        if (optionsBackButton != null) optionsBackButton.onClick.AddListener(() => ShowOptions(false));

        if (quitButton != null)
        {
#if UNITY_EDITOR || UNITY_WEBGL
            quitButton.gameObject.SetActive(false);
#else
            quitButton.onClick.AddListener(Application.Quit);
#endif
        }

        BindSlider(masterSlider, v => { if (AudioManager.Instance != null) AudioManager.Instance.MasterVolume = v; });
        BindSlider(musicSlider, v => { if (AudioManager.Instance != null) AudioManager.Instance.MusicVolume = v; });
        BindSlider(sfxSlider, v => { if (AudioManager.Instance != null) AudioManager.Instance.SfxVolume = v; });
    }

    // Copy of an existing menu button (same look), placed right after it.
    static Button CloneButton(Button source, string objectName, string label)
    {
        var clone = Instantiate(source.gameObject, source.transform.parent);
        clone.name = objectName;
        clone.transform.SetSiblingIndex(source.transform.GetSiblingIndex() + 1);

        var rt = clone.GetComponent<RectTransform>();
        var srcRt = source.GetComponent<RectTransform>();
        var parent = source.transform.parent;
        bool laidOut = parent != null && parent.GetComponent<LayoutGroup>() != null;
        if (!laidOut && rt != null && srcRt != null)
            rt.anchoredPosition = srcRt.anchoredPosition + new Vector2(0f, -(srcRt.rect.height + 8f));

        var button = clone.GetComponent<Button>();
        button.onClick = new Button.ButtonClickedEvent();         // drop anything copied from the source button
        var text = clone.GetComponentInChildren<TMP_Text>(true);
        if (text != null) text.text = label;
        return button;
    }

    // Hide the menu while the tutorial plays, bring it back when it closes. The game stays paused the whole time.
    void OnTutorial()
    {
        if (TutorialPopups.IsOpen) return;
        Sfx.Play(SoundCue.UiClick);
        if (panel != null) panel.SetActive(false);
        TutorialPopups.Replay(() =>
        {
            if (this != null && IsPaused && panel != null) panel.SetActive(true);
        });
    }

    static void BindSlider(Slider s, UnityEngine.Events.UnityAction<float> onChanged)
    {
        if (s == null) return;
        s.minValue = 0f; s.maxValue = 1f;
        s.onValueChanged.AddListener(onChanged);
    }

    void SyncSliders()
    {
        var a = AudioManager.Instance;
        if (a == null) return;
        if (masterSlider != null) masterSlider.SetValueWithoutNotify(a.MasterVolume);
        if (musicSlider != null) musicSlider.SetValueWithoutNotify(a.MusicVolume);
        if (sfxSlider != null) sfxSlider.SetValueWithoutNotify(a.SfxVolume);
    }

    // Reads Esc whichever input system the project uses.
    static bool EscapePressed()
    {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        return Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.Escape);
#endif
    }

    // LateUpdate so BattleHud (which uses Esc to close the cheat panel / selection) gets first claim on the key this frame.
    void LateUpdate()
    {
        if (!EscapePressed()) return;
        if (TutorialPopups.IsOpen) return;
        if (BattleHud.EscapeHandledFrame == Time.frameCount) return;

        if (!IsPaused) Open();
        else if (optionsPanel != null && optionsPanel.activeSelf) ShowOptions(false);
        else Close();
    }

    public void Toggle() { if (IsPaused) Close(); else Open(); }

    public void Open()
    {
        if (IsPaused || panel == null) return;
        IsPaused = true;
        prevTimeScale = Time.timeScale > 0f ? Time.timeScale : 1f;
        Time.timeScale = 0f;

        SyncSliders();
        ShowOptions(false);
        ResetConfirm();
        panel.SetActive(true);

        if (maskRect != null && maskContent != null)
        {
            PlayIris(true);
        }
        else
        {
            if (group != null) { group.DOKill(); group.alpha = 0f; group.DOFade(1f, 0.15f).SetUpdate(true); }
            if (window != null) { window.DOKill(); window.localScale = Vector3.one * 0.9f; window.DOScale(1f, 0.2f).SetEase(Ease.OutBack).SetUpdate(true); }
        }

        Sfx.Play(SoundCue.PauseOpen);
        if (AudioManager.Instance != null) AudioManager.Instance.Duck(true);
    }

    public void Close()
    {
        if (!IsPaused) return;
        IsPaused = false;
        Time.timeScale = prevTimeScale;
        ResetConfirm();

        if (window != null) window.DOKill();
        if (group != null) group.DOKill();

        if (maskRect != null && maskContent != null) PlayIris(false);
        else panel.SetActive(false);

        Sfx.Play(SoundCue.PauseClose);
        if (AudioManager.Instance != null) AudioManager.Instance.Duck(false);
    }

    // The panel is revealed through a growing circle (a UI Mask), and closes by shrinking it again.
    // maskRect is moved to the origin point and resized; maskContent is kept pinned to the screen so the menu itself never moves.
    void PlayIris(bool opening)
    {
        var parent = maskRect.parent as RectTransform;
        if (parent == null) return;

        maskRect.DOKill();
        if (irisTween != null && irisTween.IsActive()) irisTween.Kill();

        Vector2 size = parent.rect.size;
        Vector2 origin = irisOrigin != null ? (Vector2)parent.InverseTransformPoint(irisOrigin.position) : Vector2.zero;

        maskRect.anchorMin = maskRect.anchorMax = maskRect.pivot = new Vector2(0.5f, 0.5f);
        maskRect.anchoredPosition = origin;

        maskContent.anchorMin = maskContent.anchorMax = maskContent.pivot = new Vector2(0.5f, 0.5f);
        maskContent.sizeDelta = size;
        maskContent.anchoredPosition = -origin;

        // Diameter that covers the screen from the origin: twice the distance to the farthest corner.
        float reach = Mathf.Sqrt(Mathf.Pow(Mathf.Abs(origin.x) + size.x * 0.5f, 2f) + Mathf.Pow(Mathf.Abs(origin.y) + size.y * 0.5f, 2f));
        Vector2 full = new Vector2(reach * 2f, reach * 2f);

        if (opening) maskRect.sizeDelta = Vector2.zero;

        irisTween = DOTween.To(() => maskRect.sizeDelta, v => maskRect.sizeDelta = v, opening ? full : Vector2.zero, irisDuration)
            .SetEase(irisEase)
            .SetUpdate(true)
            .OnComplete(() => { if (!opening && !IsPaused) panel.SetActive(false); });
    }

    Tween irisTween;

    void ShowOptions(bool on)
    {
        if (optionsPanel == null) return;
        optionsPanel.SetActive(on);
    }

    // First click asks "SURE?", second click within 3 seconds leaves the battle.
    void OnMainMenu()
    {
        if (!confirming)
        {
            confirming = true;
            if (menuLabel != null) menuLabel.text = confirmText;
            if (confirmRoutine != null) StopCoroutine(confirmRoutine);
            confirmRoutine = StartCoroutine(ConfirmTimeout());
            return;
        }

        Time.timeScale = 1f;
        IsPaused = false;
        if (AudioManager.Instance != null) AudioManager.Instance.Duck(false);
        var gm = GameManager.Instance;
        if (gm != null) gm.LoadScene(mainMenuScene);
        else SceneManager.LoadScene(mainMenuScene);
    }

    IEnumerator ConfirmTimeout()
    {
        yield return new WaitForSecondsRealtime(3f);
        ResetConfirm();
    }

    void ResetConfirm()
    {
        confirming = false;
        if (confirmRoutine != null) { StopCoroutine(confirmRoutine); confirmRoutine = null; }
        if (menuLabel != null && menuLabelDefault != null) menuLabel.text = menuLabelDefault;
    }

    void OnDestroy()
    {
        if (IsPaused) Time.timeScale = 1f;       // never leave the next scene frozen
    }
}
