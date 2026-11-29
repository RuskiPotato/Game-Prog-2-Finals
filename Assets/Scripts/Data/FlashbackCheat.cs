using UnityEngine;

[CreateAssetMenu(menuName = "Paperboard God/Cheats/Flashback", fileName = "Flashback")]
public class FlashbackCheat : CheatData {
    [Tooltip("Extra Morale lost on top of the Suspicion check's -3 (so 7 + 3 = 10 in all).")]
    public int extraMoraleCost = 7;

    void Reset() => ApplyDefaults();
    public void ApplyDefaults() {
        id = "flashback"; displayName = "Flashback"; audacityCost = 3; needsSuspicionCheck = true; unlockAtAct = 2;
        extraMoraleCost = 7;
        description = "Use a Savestate to undo the last hit the enemy landed.";
    }

    public override bool CanUse(ICheatHost host) {
        var battle = host as IBattleCheatHost;
        return battle != null && battle.CanRewindLastHit;
    }

    public override void Apply(ICheatHost host) {
        var battle = host as IBattleCheatHost;
        if (battle != null && battle.RewindLastEnemyHit()) host.Fate.AddMorale(-extraMoraleCost);
    }

    public override string CostLabel(ICheatHost host) {
        var battle = host as IBattleCheatHost;
        return base.CostLabel(host) + (battle != null ? $", {battle.SavestatesLeft} Savestate(s)" : "");
    }
}
