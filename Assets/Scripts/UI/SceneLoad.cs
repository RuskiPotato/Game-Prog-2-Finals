using DG.Tweening;
using UnityEngine;
public class SceneLoad : MonoBehaviour
{
    [SerializeField] private CanvasGroup fadeCanvasGroup;
    [SerializeField] private float fadeDuration = 0.75f;
    [SerializeField] private Ease fadeEase = Ease.OutQuad;

    private void Awake()
    {
        if (fadeCanvasGroup != null)
        {
            fadeCanvasGroup.alpha = 1f;
            fadeCanvasGroup.blocksRaycasts = true;
            fadeCanvasGroup.interactable = true;
        }
    }

    private void Start()
    {
        if (fadeCanvasGroup == null) return;

        fadeCanvasGroup.alpha = 1f;
        fadeCanvasGroup.DOFade(0f, fadeDuration)
            .SetEase(fadeEase)
            .SetUpdate(true) 
            .OnComplete(() =>
            {
                fadeCanvasGroup.blocksRaycasts = false;
                fadeCanvasGroup.interactable = false;
                fadeCanvasGroup.gameObject.SetActive(false);
            });
    }
}
