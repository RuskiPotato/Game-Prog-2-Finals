using UnityEngine;

[CreateAssetMenu(menuName = "Paperboard God/Cheats/Read Your Fate", fileName = "ReadYourFate")]
public class ReadYourFateCheat : CheatData {
    void Reset() => ApplyDefaults();
    public void ApplyDefaults() {
        id = "read_your_fate"; displayName = "Read Your Fate"; audacityCost = 1; needsSuspicionCheck = true; unlockAtAct = 2;
        description = "Peek at Destiny's mood and the enemy's next move.";
    }

    public override void Apply(ICheatHost host) {
        var f = host.Fate;
        string line = $"Fate reads {f.TierName}: {f.MaliceDice} Malice dice, enemies roll {1 + f.MaliceDice}.";
        var battle = host as IBattleCheatHost;
        if (battle != null && battle.Enemy != null && battle.Enemy.Attacks)
            line += $" {battle.Enemy.DisplayName} is about to use {battle.Enemy.CurrentMoveName}.";
        host.Log(line);
    }
}
