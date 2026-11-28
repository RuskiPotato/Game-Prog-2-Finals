using DG.Tweening; 
using UnityEngine;

public class MainMenuController : MonoBehaviour
{
    // DOTween shenanigans 

    [Header("UI Elements")]
    [SerializeField] private RectTransform menuPanel;
    [SerializeField] private RectTransform[] buttons;

    [Header("Timings")]
    [SerializeField] private float bootDelay = 0.5f;
    [SerializeField] private float panelDuration = 0.5f;
    [SerializeField] private float buttonDuration = 0.3f;
    [SerializeField] private float buttonDelay = 0.1f;

    private Sequence openingSequence;

    private void Start()
    {
        menuPanel.localScale = Vector3.zero;
        foreach (RectTransform btn in buttons)
        {
            btn.localScale = Vector3.zero;
        }

        openingSequence = DOTween.Sequence();

        openingSequence.AppendInterval(bootDelay);

        openingSequence.Append(menuPanel.DOScale(Vector3.one, panelDuration).SetEase(Ease.OutBack));

        foreach (RectTransform btn in buttons)
        {
            openingSequence.AppendInterval(buttonDelay);
            openingSequence.Append(btn.DOScale(Vector3.one, buttonDuration).SetEase(Ease.OutBack));
        }

    }
    private void OnDestroy()
    {
        openingSequence?.Kill();
    }

    // Button Functions

    public void QuitGame()
    {
        Application.Quit();

        UnityEditor.EditorApplication.isPlaying = false; 
    }
}
