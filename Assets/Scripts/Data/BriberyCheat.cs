using UnityEngine;

[CreateAssetMenu(menuName = "Paperboard God/Cheats/Bribery", fileName = "Bribery")]
public class BriberyCheat : CheatData {
    public int goldCost = 30;
    public int suspicionDrop = 20;

    void Reset() => ApplyDefaults();
    public void ApplyDefaults() {
        id = "bribery"; displayName = "Bribery"; audacityCost = 0; needsSuspicionCheck = false; unlockAtAct = 2;
        goldCost = 30; suspicionDrop = 20;
        description = "Slip the GM some gold: -20 Suspicion. Once per fight. A payment, so no Suspicion check.";
    }

    public override bool CanUse(ICheatHost host) {
        var battle = host as IBattleCheatHost;
        return battle != null && !battle.BriberyUsed && host.Fate.Gold >= goldCost && host.Fate.Suspicion > 0;
    }

    public override void Apply(ICheatHost host) {
        var battle = host as IBattleCheatHost;
        if (battle == null) return;
        host.Fate.Gold -= goldCost;
        host.Fate.AddSuspicion(-suspicionDrop);
        battle.MarkBriberyUsed();
        host.Log($"You bribe the GM. -{goldCost} gold, Suspicion -{suspicionDrop}.");
    }

    public override string CostLabel(ICheatHost host) => $"{goldCost} gold, once per fight";
}
