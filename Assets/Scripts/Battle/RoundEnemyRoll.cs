using UnityEngine;

// One enemy attack roll per round. Every hero's attack clashes against this same roll, so the first
// hero to attack (or the enemy phase, if nobody attacked) rolls it and everyone after reuses it.
public static class RoundEnemyRoll
{
    static BattleContext owner;
    static int round = -1;
    static int best, kept;
    static int[] dice;

    public static bool TryGet(BattleContext ctx, out int bestOut, out int[] diceOut, out int keptOut)
    {
        bool valid = owner == ctx && round == ctx.Round && dice != null;
        bestOut = valid ? best : 0;
        diceOut = valid ? (int[])dice.Clone() : null;
        keptOut = valid ? kept : -1;
        return valid;
    }

    public static void Set(BattleContext ctx, int bestValue, int[] diceValues, int keptIndex)
    {
        owner = ctx;
        round = ctx.Round;
        best = bestValue;
        dice = diceValues != null ? (int[])diceValues.Clone() : null;
        kept = keptIndex;
    }
}
