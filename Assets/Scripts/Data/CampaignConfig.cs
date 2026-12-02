using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class ShopEntry {
    public CombatCardData card;
    [Min(0)] public int price = 0;          // fill in
}

// Everything the exploration map, rewards, shop, events and Savestate retry read. All numbers here are PLACEHOLDERS: tune them.
// Create: Create > Paperboard God > Campaign Config, then drag it into GameConfig > Campaign. (Left empty, defaults are used: no loot pool/shop stock.)
[CreateAssetMenu(menuName = "Paperboard God/Campaign Config", fileName = "CampaignConfig")]
public class CampaignConfig : ScriptableObject {
    [Header("Scenes")]
    public string mapScene = "Campaign";

    [Header("Loot (after each win)")]
    public List<CombatCardData> lootPool = new List<CombatCardData>();
    [Min(1)] public int rewardChoices = 3;
    [Min(1)] public int maxRewardChoices = 3;    // hard cap on cards offered, elites and bosses included
    [Min(0)] public int eliteExtraChoices = 1;    // Elites and Bosses offer this many extra cards
    public int skipRewardGold = 10;               // gold for skipping the card reward

    [Header("Shop")]
    public List<ShopEntry> shopStock = new List<ShopEntry>();
    [Min(0)] public int shopCardSlots = 3;       // most cards a shop can roll (also limited by Shop Max Options)
    [Min(1)] public int shopMaxOptions = 3;      // a shop rolls at most this many offers (cards + services); Leave is always there
    [Min(0)] public int shopServiceSlots = 1;    // how many of those offers are services (Heal / Lay low), picked at random
    public int healPrice = 15, healAmount = 10;
    public int layLowPrice = 20, layLowSuspicion = 15;   // pay gold to cut Suspicion

    [Header("Snack Break (pick one)")]
    public int snackMorale = 8;                   // "Eat": Morale restored (party only) on top of the heal
    public int snackSuspicion = 10;               // "Lay low": Suspicion removed. "Eat" heals GameConfig.snackHeal

    [Header("Rules Dispute (pick one)")]
    public int bluffGold = 25;                    // Bluff passes the Suspicion check: gold
    public int bluffFailFate = 8;                 // Bluff fails: Fate's Ire rises (the check itself also adds Suspicion)
    public int concedeGold = 15;                  // Concede: pay this much gold...
    public int concedeFateDrop = 5;               // ...and Fate's Ire drops by this much

    [Header("Savestate retry (after a Table Wipe)")]
    public int retryMoraleLoss = 10;              // GDD: Flashback lowers Morale by 10 (party only)
}
