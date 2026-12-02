using UnityEngine;
using DG.Tweening;

public class CampaignIntro : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private CanvasGroup sceneFadeOverlay; 
    [SerializeField] private RectTransform popUpPanel;
    [SerializeField] private CanvasGroup panelCanvasGroup;

    [Header("Timing")]
    [SerializeField] private float fadeDuration = 0.75f;
    [SerializeField] private float extraDelayAfterFade = 0.2f; 
    [SerializeField] private float popDuration = 0.4f;

    private void Start()
    {
        PlayIntroSequence();
    }

    private void PlayIntroSequence()
    {
        sceneFadeOverlay.alpha = 1f;
        sceneFadeOverlay.gameObject.SetActive(true);

        popUpPanel.localScale = Vector3.zero;
        panelCanvasGroup.alpha = 0f;

        Sequence introSequence = DOTween.Sequence().SetUpdate(true);

        introSequence.Append(sceneFadeOverlay.DOFade(0f, fadeDuration));
        introSequence.AppendCallback(() => sceneFadeOverlay.gameObject.SetActive(false));

        introSequence.AppendInterval(extraDelayAfterFade);

        introSequence.Append(popUpPanel.DOScale(Vector3.one, popDuration).SetEase(Ease.OutBack));
        introSequence.Join(panelCanvasGroup.DOFade(1f, popDuration * 0.75f));
    }
}
