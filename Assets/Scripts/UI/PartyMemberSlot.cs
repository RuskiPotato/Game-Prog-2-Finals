using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// One hero in the party row: portrait, name, HP bar, and markers. Put it on the slot prefab root (with a Button).
public class PartyMemberSlot : MonoBehaviour {
    public Button button;                 // click = pick this hero as the target of the next ally skill
    public Image portrait;
    public TMP_Text nameText, hpText;
    public UnitHpTag hpTag;               // optional: your existing name + HP tag (use this on the stage, instead of Name/Hp Text/Hp Bar)
    public Slider hpBar;                  // Min 0, Max 1, Interactable off
    public GameObject activeMarker;       // highlight: this hero is acting now
    public GameObject targetMarker;       // the enemy has its eye on this hero this round
    public GameObject allyMarker;         // picked as the ally for a support skill
    public GameObject downedOverlay;      // shown at 0 HP

    public HeroUnit Hero { get; private set; }

    public void Bind(HeroUnit hero, Action<HeroUnit> clicked) {
        Hero = hero;
        if (portrait != null) {
            // No portrait on the class: hide the Image instead of showing a white box. Assign ClassData > Portrait.
            Sprite art = hero.Class != null ? hero.Class.portrait : null;
            portrait.sprite = art;
            portrait.enabled = art != null;
            if (art == null) Debug.LogWarning($"PartyMemberSlot: {hero.DisplayName} has no portrait on its ClassData.", this);
        }
        if (nameText != null) nameText.text = hero.DisplayName;
        if (button != null) {
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => clicked?.Invoke(hero));
        }
    }

    public void Refresh(bool active, bool targeted, bool allyPicked) {
        if (Hero == null) return;
        if (hpTag != null) hpTag.Set(Hero.DisplayName, Hero.Hp, Hero.MaxHp, true);
        if (portrait != null) portrait.color = Hero.IsDead ? new Color(0.35f, 0.35f, 0.35f, 1f) : Color.white;
        if (hpText != null) hpText.text = $"{Hero.Hp}/{Hero.MaxHp}";
        if (hpBar != null) hpBar.value = Hero.MaxHp > 0 ? Mathf.Clamp01((float)Hero.Hp / Hero.MaxHp) : 0f;
        Set(activeMarker, active && !Hero.IsDead);
        Set(targetMarker, targeted && !Hero.IsDead);
        Set(allyMarker, allyPicked && !Hero.IsDead);
        Set(downedOverlay, Hero.IsDead);
        if (button != null) button.interactable = !Hero.IsDead;
    }

    static void Set(GameObject g, bool on) { if (g != null && g.activeSelf != on) g.SetActive(on); }
}
