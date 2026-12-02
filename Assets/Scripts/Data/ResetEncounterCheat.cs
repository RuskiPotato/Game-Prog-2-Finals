using UnityEngine;

[CreateAssetMenu(menuName = "Paperboard God/Cheats/Reset Encounter", fileName = "ResetEncounter")]
public class ResetEncounterCheat : CheatData {
    public int usesPerAct = 3;

    void Reset() => ApplyDefaults();
    public void ApplyDefaults() {
        id = "reset_encounter"; displayName = "Reset Encounter"; audacityCost = 3; needsSuspicionCheck = true; unlockAtAct = 2;
        usesPerAct = 3;
        description = "Re-randomize the enemy for a different one at full HP. 3 per act. Not on bosses.";
    }

    public override bool CanUse(ICheatHost host) {
        var battle = host as IBattleCheatHost;
        return battle != null && battle.CanResetEncounter && battle.ResetsUsedThisAct < usesPerAct;
    }

    public override void Apply(ICheatHost host) {
        var battle = host as IBattleCheatHost;
        if (battle != null) battle.RerollEncounter();
    }

    public override string CostLabel(ICheatHost host) {
        var battle = host as IBattleCheatHost;
        int left = battle != null ? Mathf.Max(0, usesPerAct - battle.ResetsUsedThisAct) : 0;
        return base.CostLabel(host) + $", {left} left this act";
    }
}
