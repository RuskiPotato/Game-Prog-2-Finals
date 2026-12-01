
using UnityEngine;

public static class Odds
{
    // Probability that the lowest of n d20 rolls meets the DC.
    public static float HitChance(int dc, int mod, int n, bool fortuneDie) => HitChance(dc, mod, n, fortuneDie ? 1 : 0);

    // bonusDice = Fortune Die + Focused Roll dice: each is a separate fair d20 that can replace the Malice-lowest.
    public static float HitChance(int dc, int mod, int n, int bonusDice = 0)
    {
        int k = dc - mod;

        if (k <= 1) return 1f;
        if (k > 20) return 0f;

        if (bonusDice <= 0)
            return Mathf.Pow((21 - k) / 20f, n);

        // P(max(minimum Malice die, best bonus die) >= k).
        float minimumBelow = 1f - Mathf.Pow((21f - k) / 20f, Mathf.Max(1, n));
        float fortuneBelow = Mathf.Pow((k - 1) / 20f, bonusDice);
        return Mathf.Clamp01(1f - minimumBelow * fortuneBelow);
    }

    // Probability that the highest of n d20 rolls meets the DC.
    public static float EnemyHitChance(int dc, int mod, int n)
    {
        int k = dc - mod;

        if (k <= 1) return 1f;
        if (k > 20) return 0f;

        return 1f - Mathf.Pow((k - 1) / 20f, n);
    }

    // Probability that the hero's lowest die total beats
    // the enemy's highest die total.
    public static float OpposedWinChance(
        int heroMod,
        int heroDice,
        int enemyMod,
        int enemyDice,
        bool fortuneDie)
        => OpposedWinChance(heroMod, heroDice, enemyMod, enemyDice, fortuneDie ? 1 : 0);

    public static float OpposedWinChance(
        int heroMod,
        int heroDice,
        int enemyMod,
        int enemyDice,
        int bonusDice = 0)
    {
        heroDice = Mathf.Max(1, heroDice);
        enemyDice = Mathf.Max(1, enemyDice);

        if (bonusDice > 0)
            return FortuneOpposedWinChance(heroMod, heroDice, enemyMod, enemyDice, bonusDice);

        float winChance = 0f;

        // Enumerate possible kept hero die results.
        for (int heroRoll = 1; heroRoll <= 20; heroRoll++)
        {
            float heroProbability =
                Mathf.Pow((21f - heroRoll) / 20f, heroDice) -
                Mathf.Pow((20f - heroRoll) / 20f, heroDice);

            int heroTotal = heroRoll + heroMod;

            // Probability the enemy's highest die is lower.
            int enemyThreshold = heroTotal - enemyMod - 1;

            float enemyProbability;

            if (enemyThreshold <= 0)
                enemyProbability = 0f;
            else if (enemyThreshold >= 20)
                enemyProbability = 1f;
            else
                enemyProbability =
                    Mathf.Pow(enemyThreshold / 20f, enemyDice);

            winChance += heroProbability * enemyProbability;
        }

        return Mathf.Clamp01(winChance);
    }


    // Exact distribution for max(lowest of n Malice dice, one Fortune Die).
    static float FortuneOpposedWinChance(
        int heroMod,
        int heroDice,
        int enemyMod,
        int enemyDice,
        int bonusDice)
    {
        float winChance = 0f;
        float previousHeroCdf = 0f;

        for (int heroRoll = 1; heroRoll <= 20; heroRoll++)
        {
            float minimumCdf = 1f - Mathf.Pow((20f - heroRoll) / 20f, heroDice);
            float heroCdf = minimumCdf * Mathf.Pow(heroRoll / 20f, bonusDice);
            float heroProbability = heroCdf - previousHeroCdf;
            previousHeroCdf = heroCdf;

            int enemyThreshold = heroRoll + heroMod - enemyMod - 1;
            float enemyProbability = enemyThreshold <= 0
                ? 0f
                : enemyThreshold >= 20
                    ? 1f
                    : Mathf.Pow(enemyThreshold / 20f, enemyDice);

            winChance += heroProbability * enemyProbability;
        }

        return Mathf.Clamp01(winChance);
    }
}
