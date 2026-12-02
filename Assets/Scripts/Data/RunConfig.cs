using UnityEngine;

[CreateAssetMenu(menuName = "Paperboard God/Run Config", fileName = "RunConfig")]
public class RunConfig : ScriptableObject {
    [Header("Structure")]
    public int acts = 3;
    public int nodesPerAct = 5;              // node 1 is always a Fight, last node is always the Boss
    [Header("Guarantees (per act)")]
    public int minCombatPerAct = 2;          // Fight or Elite; the Boss is not counted
    public int shopsPerAct = 1;
    public int maxElitePerAct = 1;
    public int maxSnackPerAct = 1;
    [Header("Resources")]
    public int startingFate = 45;            // Fate when the prologue is skipped (placeholder)
    public int savestatesPerRun = 2;         // Flashback tokens, fixed for the whole run
    [Header("Fortune Die")]
    [Tooltip("Audacity paid when the hero rolls with the Fortune Die armed. 0 = free (but still opt-in).")]
    [Min(0)] public int fortuneAudacityCost = 1;
    [Header("Morale")]
    [Tooltip("Morale gained for winning a battle (party only, no effect in solo).")]
    [Min(0)] public int victoryMorale = 5;
    [Tooltip("Extra Morale for beating an Elite or Boss.")]
    [Min(0)] public int eliteBossMoraleBonus = 5;
    [Header("Party")]
    [Range(0.05f, 1f)] public float partyFateRamp = 0.35f;   // Fate ramps at this share of the solo speed per round, however many heroes are rolling
    public float enemyHpPerExtraHero = 0.8f;                 // enemy max HP grows by this fraction of base per extra hero (placeholder, tune with a sim)
    [Tooltip("Extra enemy attacks per round = this x (heroes - 1). 0.25 with 3 heroes = a 50% chance of a second attack each round. 0 = off.")]
    [Range(0f, 1f)] public float extraEnemyAttackPerExtraHero = 0.25f;
    [Tooltip("Never more than this many extra attacks in one round.")]
    public int maxExtraEnemyAttacks = 2;
    [Header("Weights for the free slots")]
    public int fightWeight = 4, eliteWeight = 1, snackWeight = 2, disputeWeight = 2;
}
