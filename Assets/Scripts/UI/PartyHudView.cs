using System;
using System.Collections.Generic;
using UnityEngine;

// The row of party portraits in the battle HUD. BattleHud owns one and calls Refresh with the context.
// Hidden for a solo hero unless showWhenSolo is on.
public class PartyHudView : MonoBehaviour {
    [Header("Row mode: slots are spawned from a prefab")]
    public RectTransform slotRoot;         // put a Horizontal Layout Group here
    public PartyMemberSlot slotPrefab;

    [Header("Stage mode: slots you placed by hand in the scene (Slot 1 = first hero ...). Unused ones are hidden.")]
    public PartyMemberSlot[] presetSlots;

    [Header("Shown only for a solo hero / hidden in a party")]
    public GameObject[] hideWhenParty;     // e.g. the old single hero image and its HeroText tag
    public bool showWhenSolo = false;      // false: this view hides itself while playing solo

    public event Action<HeroUnit> HeroClicked;

    readonly List<PartyMemberSlot> slots = new List<PartyMemberSlot>();
    PartyState built;

    public void Refresh(BattleContext ctx) {
        if (ctx == null || ctx.Party == null) return;
        bool show = ctx.Party.IsParty || showWhenSolo;
        if (hideWhenParty != null)
            foreach (var g in hideWhenParty) if (g != null && g.activeSelf == ctx.Party.IsParty) g.SetActive(!ctx.Party.IsParty);
        if (gameObject.activeSelf != show) gameObject.SetActive(show);
        if (!show) return;

        if (built != ctx.Party || slots.Count != Mathf.Min(ctx.Party.Count, SlotCapacity())) Rebuild(ctx.Party);

        foreach (var slot in slots) {
            bool active = slot.Hero == ctx.Hero;
            bool targeted = ctx.Target != null && slot.Hero == ctx.Target;
            slot.Refresh(active, targeted, ctx.AllyTarget == slot.Hero);
        }
    }

    // The RectTransform of the active hero's stage slot (null when not in stage mode or solo).
    public RectTransform ActiveSlotRect(BattleContext ctx)
    {
        if (ctx == null || ctx.Party == null || !ctx.Party.IsParty || presetSlots == null || presetSlots.Length == 0)
            return null;
        foreach (var slot in slots)
            if (slot != null && slot.Hero == ctx.Hero)
                return slot.GetComponent<RectTransform>();      // the whole slot slides, so its HP tag goes with it
        return null;
    }

    int SlotCapacity() => presetSlots != null && presetSlots.Length > 0 ? presetSlots.Length : int.MaxValue;

    bool IsPreset(PartyMemberSlot s) => presetSlots != null && System.Array.IndexOf(presetSlots, s) >= 0;

    void Rebuild(PartyState party) {
        foreach (var s in slots) if (s != null && !IsPreset(s)) Destroy(s.gameObject);
        slots.Clear();

        if (presetSlots != null && presetSlots.Length > 0) {
            for (int i = 0; i < presetSlots.Length; i++) {
                var slot = presetSlots[i];
                if (slot == null) continue;
                bool used = i < party.Heroes.Count;
                slot.gameObject.SetActive(used);
                if (!used) continue;
                slot.Bind(party.Heroes[i], h => HeroClicked?.Invoke(h));
                slots.Add(slot);
            }
            built = party;
            return;
        }

        if (slotPrefab == null || slotRoot == null) {
            Debug.LogError("PartyHudView: assign Slot Prefab and Slot Root.", this);
            return;
        }
        foreach (var hero in party.Heroes) {
            var slot = Instantiate(slotPrefab, slotRoot);
            slot.Bind(hero, h => HeroClicked?.Invoke(h));
            slots.Add(slot);
        }
        built = party;
    }
}
