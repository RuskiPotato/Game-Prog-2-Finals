using System;
using System.Collections.Generic;
using DG.Tweening; 
using TMPro;
using UnityEngine;

public class ChoiceOption {
    public string label;
    public string detail;
    public bool enabled = true;
    public Action onPick;
    public ChoiceOption(string label, string detail, Action onPick, bool enabled = true) {
        this.label = label; 
        this.detail = detail; 
        this.onPick = onPick; 
        this.enabled = enabled;
    }
}

// One reusable pop-up for every campaign decision: loot, shop, snack, dispute, Savestate retry.
// The map screen calls Show(title, body, options); picking an option runs its callback (which usually calls Show again or Hide).
public class ChoicePanel : MonoBehaviour {
    public GameObject root;                // the panel; hidden at the start
    public TMP_Text titleText, bodyText;
    public RectTransform optionRoot;       // put a Vertical Layout Group here
    public ChoiceButton buttonPrefab;

    [Header("Animation)")]
    public float animDuration = 0.2f; 

    readonly List<ChoiceButton> spawned = new List<ChoiceButton>();

    RectTransform rootRect;
    CanvasGroup canvasGroup;
    Tween currentTween;
    public bool IsOpen => root != null && root.activeSelf;

    void Awake() 
    {
        if (root != null)
        {
            rootRect = root.GetComponent<RectTransform>();
            canvasGroup = root.GetComponent<CanvasGroup>();
            if (canvasGroup == null) canvasGroup = root.AddComponent<CanvasGroup>();
            
            root.SetActive(false);
        }
    }

    public void Show(string title, string body, IList<ChoiceOption> options) {
        Sfx.Play(SoundCue.PanelOpen);
        if (buttonPrefab == null || optionRoot == null) {
            Debug.LogError("ChoicePanel: assign Button Prefab and Option Root.", this);
            return;
        }

        currentTween?.Kill(); 

        foreach (var b in spawned) if (b != null) Destroy(b.gameObject);
        spawned.Clear();
        if (titleText != null) titleText.text = title;
        if (bodyText != null) bodyText.text = body;
        foreach (var option in options) {
            var b = Instantiate(buttonPrefab, optionRoot);
            b.Set(option);
            spawned.Add(b);
        }
        if (root != null)
        {
            root.SetActive(true);
            canvasGroup.interactable = true;

            rootRect.localScale = Vector3.one * 0.85f;
            canvasGroup.alpha = 0f;

            currentTween = DOTween.Sequence()
                .Join(rootRect.DOScale(1f, animDuration).SetEase(Ease.OutBack))
                .Join(canvasGroup.DOFade(1f, animDuration * 0.75f))
                .SetUpdate(true);
        }
    }

    public void Hide() {
        if (root == null || !root.activeSelf) return;

        currentTween?.Kill();
        canvasGroup.interactable = false; 

        currentTween = DOTween.Sequence()
            .Join(rootRect.DOScale(0.85f, animDuration * 0.8f).SetEase(Ease.InBack))
            .Join(canvasGroup.DOFade(0f, animDuration * 0.8f))
            .SetUpdate(true)
            .OnComplete(() =>
            {
                foreach (var b in spawned) if (b != null) Destroy(b.gameObject);
                spawned.Clear();
                root.SetActive(false);
            });
    }

    void OnDestroy()
    {
        currentTween?.Kill(); 
    }
}
