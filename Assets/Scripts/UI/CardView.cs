using System;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class CardView : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler {
    [Header("Slots")]
    public RectTransform rect;
    public TMP_Text titleText, costText, detailText;
    public Image artImage;
    public Image frame;
    public CanvasGroup canvasGroup;

    [Header("Tween")]
    public float moveTime = 0.18f;
    public Ease moveEase = Ease.OutCubic;
    public float fadeInTime = 0.25f;
    public float playFadeOut = 0.12f;
    public float playFadeIn = 0.2f;

    public event Action Clicked;
    public event Action<bool> HoverChanged;

    bool posed, playable, fading;
    float restAlpha = 1f;
    Tween alphaTween;

    public void Set(string title, string cost, string detail, Sprite art, CardKind kind, bool canPlay) {
        titleText.text = title;
        costText.text = cost;
        detailText.text = detail;
        if (artImage != null) { artImage.sprite = art; artImage.enabled = art != null; }
        playable = canPlay;
        restAlpha = canPlay ? 1f : 0.55f;
        if (!fading) canvasGroup.alpha = restAlpha;    
    }

 
    public void MoveTo(Vector2 pos, float rotZ, float scale, bool instant = false) {
        rect.DOKill();
        if (!posed || instant) {
            rect.anchoredPosition = pos;
            rect.localRotation = Quaternion.Euler(0f, 0f, rotZ);
            rect.localScale = new Vector3(scale, scale, 1f);
            posed = true;
            return;
        }
        DOTween.Sequence().SetTarget(rect).SetUpdate(true)
            .Join(rect.DOAnchorPos(pos, moveTime).SetEase(moveEase))
            .Join(rect.DOLocalRotate(new Vector3(0f, 0f, rotZ), moveTime).SetEase(moveEase))
            .Join(rect.DOScale(new Vector3(scale, scale, 1f), moveTime).SetEase(moveEase));
    }

    
    public void FadeIn(float delay) {
        Sfx.Play(SoundCue.CardDraw);
        KillAlpha();
        fading = true;
        canvasGroup.alpha = 0f;
        alphaTween = canvasGroup.DOFade(restAlpha, fadeInTime).SetDelay(delay).SetUpdate(true)
            .OnComplete(EndFade).OnKill(EndFade);
    }

    
    public void PlayFade() {
        KillAlpha();
        fading = true;
        alphaTween = DOTween.Sequence().SetUpdate(true)
            .Append(canvasGroup.DOFade(0f, playFadeOut))
            .Append(canvasGroup.DOFade(restAlpha, playFadeIn))
            .OnComplete(EndFade).OnKill(EndFade);
    }

    void EndFade() { fading = false; if (canvasGroup != null) canvasGroup.alpha = restAlpha; }
    void KillAlpha() { if (alphaTween != null && alphaTween.IsActive()) { alphaTween.OnKill(null); alphaTween.Kill(); } fading = false; }

    void OnDisable() {
        posed = false;            
        KillAlpha();
        rect.DOKill();
    }

    void OnDestroy() { KillAlpha(); if (rect != null) rect.DOKill(); }

    public void OnPointerEnter(PointerEventData e) => HoverChanged?.Invoke(true);
    public void OnPointerExit(PointerEventData e) => HoverChanged?.Invoke(false);
    public void OnPointerClick(PointerEventData e) { if (playable) Clicked?.Invoke(); }
}
