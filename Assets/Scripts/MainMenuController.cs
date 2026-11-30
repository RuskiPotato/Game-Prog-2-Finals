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

    [Header("Options Panel")]
    [SerializeField] private RectTransform OptionsPanel;
    [SerializeField] private float swapDuration = 0.25f;

    [Header("Timings")]
    [SerializeField] private float bootDelay = 0.5f;
    [SerializeField] private float panelDuration = 0.5f;
    [SerializeField] private float buttonDuration = 0.3f;
    [SerializeField] private float buttonDelay = 0.1f;

    private Sequence openingSequence;
    private Tween swapTween;
    private Vector3 menuScale = Vector3.one;     // each panel pops back to the size you authored, not to 1
    private Vector3 partyScale = Vector3.one;
    private Vector3 optionsScale = Vector3.one;

    // The scale you set in the editor; a panel saved at zero scale falls back to 1.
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

    public void OpenOptions()
    {
        if (OptionsPanel == null) return;
        swapTween?.Kill();
        OptionsPanel.gameObject.SetActive(true);
        OptionsPanel.localScale = Vector3.zero;
        swapTween = DOTween.Sequence()
            .Append(menuPanel.DOScale(Vector3.zero, swapDuration).SetEase(Ease.InBack))
            .Append(OptionsPanel.DOScale(partyScale, swapDuration).SetEase(Ease.OutBack));
    }

    public void CloseOptions()
    {
        if (OptionsPanel == null) return;
        swapTween?.Kill();
        swapTween = DOTween.Sequence()
            .Append(OptionsPanel.DOScale(Vector3.zero, swapDuration).SetEase(Ease.InBack))
            .AppendCallback(() => OptionsPanel.gameObject.SetActive(false))
            .Append(menuPanel.DOScale(menuScale, swapDuration).SetEase(Ease.OutBack));
    }

    private void Start()
    {
        menuScale = AuthoredScale(menuPanel);
        if (partySelectPanel != null) partyScale = AuthoredScale(partySelectPanel);
        menuPanel.localScale = Vector3.zero;
        if (partySelectPanel != null) partySelectPanel.gameObject.SetActive(false);

        if (OptionsPanel != null) optionsScale = AuthoredScale(partySelectPanel);
        menuPanel.localScale = Vector3.zero;
        if (OptionsPanel != null) OptionsPanel.gameObject.SetActive(false);
        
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
