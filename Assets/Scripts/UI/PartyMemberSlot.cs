using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;


public class PartyMemberSlot : MonoBehaviour
{
    public Button button;               
    public Button heroTargetButton;       

    public Image portrait;
    public TMP_Text nameText, hpText;

    public UnitHpTag hpTag;
    public Slider hpBar;

    public GameObject activeMarker;
    public GameObject targetMarker;
    public GameObject allyMarker;
    public GameObject downedOverlay;

    public HeroUnit Hero { get; private set; }

    public void Bind(HeroUnit hero, Action<HeroUnit> clicked)
    {
        Hero = hero;

        if (portrait != null)
        {
            Sprite art = hero.Class != null ? hero.Class.portrait : null;
            portrait.sprite = art;
            portrait.enabled = art != null;

            if (art == null)
                Debug.LogWarning(
                    $"PartyMemberSlot: {hero.DisplayName} has no portrait on its ClassData.",
                    this
                );
        }

        if (nameText != null)
            nameText.text = hero.DisplayName;

       
        if (button != null)
        {
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => clicked?.Invoke(hero));
        }

       
        if (heroTargetButton != null)
        {
            heroTargetButton.onClick.RemoveAllListeners();
            heroTargetButton.onClick.AddListener(() => clicked?.Invoke(hero));
        }
    }

    public void Refresh(bool active, bool targeted, bool allyPicked)
    {
        if (Hero == null)
            return;

        if (hpTag != null)
            hpTag.Set(Hero.DisplayName, Hero.Hp, Hero.MaxHp, true);

        if (portrait != null)
        {
            portrait.color = Hero.IsDead
                ? new Color(0.35f, 0.35f, 0.35f, 1f)
                : Color.white;
        }

        if (hpText != null)
            hpText.text = $"{Hero.Hp}/{Hero.MaxHp}";

        if (hpBar != null)
        {
            hpBar.value = Hero.MaxHp > 0
                ? Mathf.Clamp01((float)Hero.Hp / Hero.MaxHp)
                : 0f;
        }

        Set(activeMarker, active && !Hero.IsDead);
        Set(targetMarker, targeted && !Hero.IsDead);
        Set(allyMarker, allyPicked && !Hero.IsDead);
        Set(downedOverlay, Hero.IsDead);

        if (button != null)
            button.interactable = !Hero.IsDead;

        if (heroTargetButton != null)
            heroTargetButton.interactable = !Hero.IsDead;
    }

    static void Set(GameObject g, bool on)
    {
        if (g != null && g.activeSelf != on)
            g.SetActive(on);
    }
}