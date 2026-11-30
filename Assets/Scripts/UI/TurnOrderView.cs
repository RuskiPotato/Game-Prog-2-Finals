using System.Collections.Generic;
using TMPro;
using UnityEngine;

// The turn order as a row of portraits instead of "RogueVSWizardVSDummy" text.
// BattleStatusView feeds it; it rebuilds only when the order changes.
public class TurnOrderView : MonoBehaviour {
    public RectTransform iconRoot;           // put a Horizontal Layout Group here (Child Force Expand off)
    public TurnOrderIcon iconPrefab;
    public TMP_Text roundText;               // optional: "ROUND 3"

    readonly List<TurnOrderIcon> icons = new List<TurnOrderIcon>();
    readonly List<Unit> built = new List<Unit>();

    public void Refresh(BattleContext ctx, IList<Unit> order) {
        if (roundText != null) roundText.text = ctx.Round > 0 ? $"ROUND {ctx.Round}" : "";
        if (order == null) return;
        if (iconPrefab == null || iconRoot == null) { Debug.LogError("TurnOrderView: assign Icon Prefab and Icon Root.", this); return; }

        if (!SameOrder(order)) Rebuild(order);

        Unit active = null;
        switch (ctx.State) {
            case BattleState.HeroTurn:
            case BattleState.Roll:
            case BattleState.Resolve: active = ctx.Hero; break;
            case BattleState.EnemyTurn: active = ctx.Enemy; break;
        }
        foreach (var icon in icons) icon.Set(icon.Unit, icon.Unit == active);
    }

    bool SameOrder(IList<Unit> order) {
        if (order.Count != built.Count) return false;
        for (int i = 0; i < order.Count; i++) if (!ReferenceEquals(order[i], built[i])) return false;
        return true;
    }

    void Rebuild(IList<Unit> order) {
        foreach (var i in icons) if (i != null) Destroy(i.gameObject);
        icons.Clear(); built.Clear();
        foreach (var unit in order) {
            var icon = Instantiate(iconPrefab, iconRoot);
            icon.Set(unit, false);
            icons.Add(icon);
            built.Add(unit);
        }
    }
}
