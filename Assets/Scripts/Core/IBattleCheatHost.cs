// The extra things the mid-game cheats need from a battle. Only BattleContext implements this;
// the Dice Lab sandbox does not, so those cheats simply report "can't use that here" there.
public interface IBattleCheatHost : ICheatHost {
    EnemyUnit Enemy { get; }

    // Loaded Dice and Gaslight track separately so they can stack in one turn.
    bool LoadedDiceUsed { get; }
    bool GaslightArmed { get; }
    void ArmGaslight(int diceRemoved);

    // Bribery: once per fight.
    bool BriberyUsed { get; }
    void MarkBriberyUsed();

    // Flashback: rewinds the last hit the enemy landed, and spends one run Savestate.
    int SavestatesLeft { get; }
    bool CanRewindLastHit { get; }
    bool RewindLastEnemyHit();

    // Reset Encounter: swaps the enemy for a different one, limited per act.
    int ResetsUsedThisAct { get; }
    bool CanResetEncounter { get; }
    bool RerollEncounter();
}
