using System;
using System.Collections.Generic;

// Loot after a win: a few distinct cards from the loot pool; pick one for the run deck, or skip for gold.
public static class RewardLogic {
    public static List<CombatCardData> Roll(CampaignConfig cfg, Random rng, bool bonus = false) {
        var pool = new List<CombatCardData>();
        foreach (var c in cfg.lootPool) if (c != null) pool.Add(c);
        var result = new List<CombatCardData>();
        int count = System.Math.Min(cfg.rewardChoices + (bonus ? cfg.eliteExtraChoices : 0), System.Math.Max(1, cfg.maxRewardChoices));
        for (int i = 0; i < count && pool.Count > 0; i++) {
            int pick = rng.Next(pool.Count);
            result.Add(pool[pick]);
            pool.RemoveAt(pick);
        }
        return result;
    }

    public static void Claim(CombatCardData card, RunState run) {
        if (card != null) run.Deck.Add(card);
        run.PendingReward = null;
    }

    public static void Skip(CampaignConfig cfg, FateState fate, RunState run) {
        fate.Gold += cfg.skipRewardGold;
        fate.Notify();
        run.PendingReward = null;
    }
}
