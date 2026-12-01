using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// One unit in the turn order strip: portrait, small name, and a highlight for whoever is acting.
public class TurnOrderIcon : MonoBehaviour {
    public Image portrait;
    public TMP_Text nameText;                // optional
    public GameObject activeFrame;           // gold frame, starts inactive
    public CanvasGroup group;                // optional: dims downed units

    public Unit Unit { get; private set; }
    bool wasActive;

    public void Set(Unit unit, bool active) {
        Unit = unit;

        Sprite sprite = null;
        var hero = unit as HeroUnit;
        var enemy = unit as EnemyUnit;
        if (hero != null && hero.Class != null) sprite = hero.Class.portrait;
        else if (enemy != null && enemy.Data != null) sprite = enemy.Data.portrait;

        if (portrait != null) { portrait.sprite = sprite; portrait.enabled = sprite != null; }
        if (nameText != null) nameText.text = unit.DisplayName;
        if (activeFrame != null && activeFrame.activeSelf != active) activeFrame.SetActive(active);
        if (group != null) group.alpha = unit.IsDead ? 0.35f : 1f;

        if (active != wasActive) {
            transform.DOKill();
            transform.DOScale(active ? 1.15f : 1f, 0.15f).SetEase(Ease.OutBack).SetUpdate(true);
            wasActive = active;
        }
    }

    void OnDestroy() { transform.DOKill(); }
}
