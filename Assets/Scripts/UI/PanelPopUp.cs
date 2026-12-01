using UnityEngine;
using DG.Tweening; 

[RequireComponent(typeof(CanvasGroup))]
public class PanelPopUp : MonoBehaviour
{
    [Header("Animation Settings")]
    [SerializeField] private float duration = 0.4f;
    [SerializeField] private float delay = 0.1f;
    [SerializeField] private Ease popEase = Ease.OutBack;

    private CanvasGroup canvasGroup;
    private RectTransform rectTransform;

    private void Awake()
    {
        canvasGroup = GetComponent<CanvasGroup>();
        rectTransform = GetComponent<RectTransform>();
    }

    private void OnEnable()
    {
        PlayPopUp();
    }

    public void PlayPopUp()
    {
        rectTransform.DOKill();
        canvasGroup.DOKill();

        rectTransform.localScale = Vector3.zero;
        canvasGroup.alpha = 0f;

        rectTransform.DOScale(Vector3.one, duration)
            .SetDelay(delay)
            .SetEase(popEase)
            .SetUpdate(true); 

        canvasGroup.DOFade(1f, duration * 0.75f)
            .SetDelay(delay)
            .SetUpdate(true);
    }
}
