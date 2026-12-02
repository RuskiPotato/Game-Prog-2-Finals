using DG.Tweening; 
using UnityEngine;

public class MainMenuController : MonoBehaviour
{
    // DOTween shenanigans 

    [Header("UI Elements")]
    [SerializeField] private RectTransform menuPanel;
    [SerializeField] private RectTransform[] buttons;

    [Header("Party select (New Game opens this panel)")]
    [SerializeField] private RectTransform partySelectPanel;   // has PartySelectController on it; leave inactive in the scene
    [SerializeField] private float swapDuration = 0.25f;

    [Header("Options / Credits (OPTIONS and CREDITS buttons open these; leave a slot empty to skip it)")]
    [SerializeField] private RectTransform optionsPanel;       
    [SerializeField] private RectTransform creditsPanel;

    [Header("Timings")]
    [SerializeField] private float bootDelay = 0.5f;
    [SerializeField] private float panelDuration = 0.5f;
    [SerializeField] private float buttonDuration = 0.3f;
    [SerializeField] private float buttonDelay = 0.1f;

    private Sequence openingSequence;
    private Tween swapTween;
    private Vector3 menuScale = Vector3.one;     
    private Vector3 partyScale = Vector3.one;
    private Vector3 optionsScale = Vector3.one;
    private Vector3 creditsScale = Vector3.one;

    private static Vector3 AuthoredScale(RectTransform rt)
    {
        Vector3 s = rt.localScale;
        return Mathf.Approximately(s.x, 0f) || Mathf.Approximately(s.y, 0f) ? Vector3.one : s;
    }

    // New Game button: hide the main panel, pop the party select panel in.
    public void OpenPartySelect()
    {
        if (partySelectPanel == null) return;
        swapTween?.Kill();
        partySelectPanel.gameObject.SetActive(true);
        partySelectPanel.localScale = Vector3.zero;
        swapTween = DOTween.Sequence()
            .Append(menuPanel.DOScale(Vector3.zero, swapDuration).SetEase(Ease.InBack))
            .Append(partySelectPanel.DOScale(partyScale, swapDuration).SetEase(Ease.OutBack));
    }

    // Back button on the party select panel.
    public void ClosePartySelect()
    {
        if (partySelectPanel == null) return;
        swapTween?.Kill();
        swapTween = DOTween.Sequence()
            .Append(partySelectPanel.DOScale(Vector3.zero, swapDuration).SetEase(Ease.InBack))
            .AppendCallback(() => partySelectPanel.gameObject.SetActive(false))
            .Append(menuPanel.DOScale(menuScale, swapDuration).SetEase(Ease.OutBack));
    }

    // OPTIONS button / the Options panel's Back button.
    public void OpenOptions() => OpenPanel(optionsPanel, optionsScale);
    public void CloseOptions() => ClosePanel(optionsPanel);

    // TUTORIAL button: plays the tutorial again (hook this to a button's OnClick, like OpenOptions).
    public void ShowTutorial() => TutorialPopups.Replay();

    // CREDITS button / the Credits panel's Back button.
    public void OpenCredits() => OpenPanel(creditsPanel, creditsScale);
    public void CloseCredits() => ClosePanel(creditsPanel);

    // Same swap the party select uses: the main panel shrinks away, the other pops in (and the reverse on close).
    private void OpenPanel(RectTransform panel, Vector3 scale)
    {
        if (panel == null) return;
        swapTween?.Kill();
        panel.gameObject.SetActive(true);
        panel.localScale = Vector3.zero;
        swapTween = DOTween.Sequence()
            .Append(menuPanel.DOScale(Vector3.zero, swapDuration).SetEase(Ease.InBack))
            .Append(panel.DOScale(scale, swapDuration).SetEase(Ease.OutBack));
    }

    private void ClosePanel(RectTransform panel)
    {
        if (panel == null) return;
        swapTween?.Kill();
        swapTween = DOTween.Sequence()
            .Append(panel.DOScale(Vector3.zero, swapDuration).SetEase(Ease.InBack))
            .AppendCallback(() => panel.gameObject.SetActive(false))
            .Append(menuPanel.DOScale(menuScale, swapDuration).SetEase(Ease.OutBack));
    }

    private void Start()
    {
        menuScale = AuthoredScale(menuPanel);
        if (optionsPanel != null) { optionsScale = AuthoredScale(optionsPanel); optionsPanel.gameObject.SetActive(false); }
        if (creditsPanel != null) { creditsScale = AuthoredScale(creditsPanel); creditsPanel.gameObject.SetActive(false); }
        if (partySelectPanel != null) partyScale = AuthoredScale(partySelectPanel);
        menuPanel.localScale = Vector3.zero;
        if (partySelectPanel != null) partySelectPanel.gameObject.SetActive(false);
        foreach (RectTransform btn in buttons)
        {
            btn.localScale = Vector3.zero;
        }

        openingSequence = DOTween.Sequence();

        openingSequence.AppendInterval(bootDelay);

        openingSequence.Append(menuPanel.DOScale(menuScale, panelDuration).SetEase(Ease.OutBack));

        foreach (RectTransform btn in buttons)
        {
            openingSequence.AppendInterval(buttonDelay);
            openingSequence.Append(btn.DOScale(Vector3.one, buttonDuration).SetEase(Ease.OutBack));
        }

    }
    private void OnDestroy()
    {
        openingSequence?.Kill();
        swapTween?.Kill();
    }

    // Button Functions

    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;     // in a build this line does not exist, so the build compiles
#else
        Application.Quit();
#endif
    }
}
