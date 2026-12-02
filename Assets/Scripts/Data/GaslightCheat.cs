using UnityEngine;

[CreateAssetMenu(menuName = "Paperboard God/Cheats/Gaslight", fileName = "Gaslight")]
public class GaslightCheat : CheatData {
    public int diceRemoved = 2;

    void Reset() => ApplyDefaults();
    public void ApplyDefaults() {
        id = "gaslight"; displayName = "Gaslight"; audacityCost = 2; needsSuspicionCheck = true; unlockAtAct = 2;
        description = "Play a decoy action. Destiny falls for it: remove 2 Malice dice from this roll (stacks with Loaded Dice).";
    }

    public override bool CanUse(ICheatHost host) {
        var battle = host as IBattleCheatHost;
        return battle != null && !battle.GaslightArmed;
    }

    public override void Apply(ICheatHost host) {
        var battle = host as IBattleCheatHost;
        if (battle != null) battle.ArmGaslight(diceRemoved);
    }
}
