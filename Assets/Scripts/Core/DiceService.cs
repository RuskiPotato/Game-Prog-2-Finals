using System;

public readonly struct RollResult
{
    public readonly int[] Dice;
    // Lowest Malice die, retained for compatibility with existing tools/tests.
    public readonly int Lowest;
    public readonly bool Fumble;
    public readonly int LowestIndex;
    // The die actually used for the final total. This may be the Fortune Die.
    public readonly int KeptIndex;
    public readonly int KeptValue;
    public readonly int FortuneIndex;

    public RollResult(int[] dice, int lowest, bool fumble, int lowestIndex = 0)
    {
        Dice = dice;
        Lowest = lowest;
        Fumble = fumble;
        LowestIndex = lowestIndex;
        KeptIndex = lowestIndex;
        KeptValue = lowest;
        FortuneIndex = -1;
    }

    public RollResult(
        int[] dice,
        int lowest,
        bool fumble,
        int lowestIndex,
        int keptIndex,
        int keptValue,
        int fortuneIndex)
    {
        Dice = dice;
        Lowest = lowest;
        Fumble = fumble;
        LowestIndex = lowestIndex;
        KeptIndex = keptIndex;
        KeptValue = keptValue;
        FortuneIndex = fortuneIndex;
    }
}

// The ONLY place combat dice are generated, always from the Combat stream.
public static class DiceService
{
    static Random R => Rng.Get(RngStream.Combat);

    public static void Seed(int seed) => Rng.Seed(seed);

    public static int D20() => R.Next(1, 21);

    public static int Die(int sides) =>
        R.Next(1, Math.Max(2, sides + 1));

    // Enemies keep the highest result.
    public static int RollHighest(int n, int sides = 20)
    {
        n = Math.Max(1, n);
        sides = Math.Max(1, sides);

        int best = 0;

        for (int i = 0; i < n; i++)
        {
            int value = R.Next(1, sides + 1);

            if (value > best)
                best = value;
        }

        return best;
    }

    public static int RollHighestDice(
        int n,
        out int[] dice,
        out int highestIndex,
        int sides = 20)
    {
        n = Math.Max(1, n);
        sides = Math.Max(1, sides);

        dice = new int[n];

        int best = 0;
        highestIndex = 0;

        for (int i = 0; i < n; i++)
        {
            int value = R.Next(1, sides + 1);
            dice[i] = value;

            if (value > best)
            {
                best = value;
                highestIndex = i;
            }
        }

        return best;
    }

    // Hero keeps the lowest result.
    public static RollResult RollMalice(int n, int sides = 20)
    {
        n = Math.Max(1, n);
        sides = Math.Max(1, sides);

        var dice = new int[n];

        int lowest = int.MaxValue;
        int lowestIndex = 0;
        bool fumble = false;

        for (int i = 0; i < n; i++)
        {
            int value = R.Next(1, sides + 1);

            dice[i] = value;

            if (value < lowest)
            {
                lowest = value;
                lowestIndex = i;
            }

            if (value == 1)
                fumble = true;
        }

        return new RollResult(dice, lowest, fumble, lowestIndex);
    }

    // The hero keeps the lowest Malice die, then may use one separate Fortune Die
    // if it rolled higher. The Fortune Die is deliberately not another Malice die.
    public static RollResult RollMaliceWithFortune(int n, int sides = 20) => RollMaliceWithBonus(n, 1, sides);

    // Kept for older callers: Focused Roll bonus d20s use the same rule as the Fortune Die.
    public static RollResult RollMaliceWithBonusDice(int maliceDiceCount, int bonusDiceCount, int sides = 20) => RollMaliceWithBonus(maliceDiceCount, bonusDiceCount, sides);

    // Malice pool keeps its lowest die. Every bonus die (the Fortune Die and any Focused Roll dice) is a separate fair d20.
    // The final die is the highest of [Malice lowest, bonus dice]. Bonus dice sit after the Malice dice in Dice[];
    // FortuneIndex is the first bonus die, so the tray styles everything from there as a bonus die.
    public static RollResult RollMaliceWithBonus(int n, int bonusCount, int sides = 20)
    {
        n = Math.Max(1, n);
        bonusCount = Math.Max(0, bonusCount);
        sides = Math.Max(1, sides);

        RollResult malice = RollMalice(n, sides);
        if (bonusCount == 0) return malice;

        int[] dice = new int[n + bonusCount];
        Array.Copy(malice.Dice, dice, n);

        int keptIndex = malice.LowestIndex;
        int keptValue = malice.Lowest;
        for (int i = 0; i < bonusCount; i++)
        {
            int value = R.Next(1, sides + 1);
            dice[n + i] = value;
            if (value > keptValue)
            {
                keptValue = value;
                keptIndex = n + i;
            }
        }

        // A natural 1 only fumbles if it is the die actually kept.
        return new RollResult(dice, malice.Lowest, keptValue == 1, malice.LowestIndex, keptIndex, keptValue, n);
    }

    // Scripted loss: one Malice die is guaranteed to remain below minNeeded.
    // Scripted encounters intentionally do not receive the Fortune Die.
    public static RollResult RollForcedMiss(
        int n,
        int minNeeded,
        int sides = 20)
    {
        n = Math.Max(1, n);
        sides = Math.Max(1, sides);

        var dice = new int[n];

        int lowest = int.MaxValue;
        int lowestIndex = 0;
        bool fumble = false;

        int riggedIndex = R.Next(0, n);

        // Keep the forced value below the required number,
        // while never allowing it to exceed the die's sides.
        int cap = Math.Min(
            sides + 1,
            Math.Max(2, minNeeded)
        );

        for (int i = 0; i < n; i++)
        {
            int value = i == riggedIndex
                ? R.Next(1, cap)
                : R.Next(1, sides + 1);

            dice[i] = value;

            if (value < lowest)
            {
                lowest = value;
                lowestIndex = i;
            }

            if (value == 1)
                fumble = true;
        }

        return new RollResult(dice, lowest, fumble, lowestIndex);
    }
}