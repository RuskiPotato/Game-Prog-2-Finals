using System.Collections.Generic;
using UnityEngine;

// The one config asset every scene reads, through GameManager.Instance.Config.
// Must live at Assets/Resources/GameConfig.asset (Paperboard God > Create Default Assets makes it).
[CreateAssetMenu(menuName = "Paperboard God/Game Config", fileName = "GameConfig")]
public class GameConfig : ScriptableObject {
    public ClassRegistry classes;
    public RunConfig run;
    [Tooltip("Classes the run starts with when no party was picked (1-4). Empty = the registry's default class, solo.")]
    public List<ClassData> startingParty = new List<ClassData>();
    public CheatRegistry cheats;
    public CampaignConfig campaign;    // optional: loot, shop, events, Savestate retry (defaults are used when empty)

    [Header("Hand (left to right)")]
    [Tooltip("The unique, permanent Attack and Defend core actions. Cheats live in CheatRegistry.")]
    public List<CardData> hand = new List<CardData>();

    [Header("Combat deck (collectible cards only)")]
    public List<CombatCardData> combatDeck = new List<CombatCardData>();
    [Min(1)] public int combatHandSize = 3;

    [Header("Prologue enemies")]
    public EnemyData dummy;            // tutorial target
    public EnemyData scriptedBrute;    // the unwinnable first encounter

    [Header("Run enemies")]
    public List<EnemyData> fights = new List<EnemyData>();
    public List<EnemyData> elites = new List<EnemyData>();
    public List<EnemyData> bosses = new List<EnemyData>();    // one per act, in order

    [Header("Battle tuning (placeholders)")]
    public int scriptedLossRounds = 5;        // the scripted fight wipes the whole party by this round
    public int snackHeal = 10;
    [TextArea] public string[] taunts = {
        "Oh, was that supposed to hit?",
        "Roll again. It will not help.",
        "Adorable.",
        "The dice and I have an understanding."
    };
}
