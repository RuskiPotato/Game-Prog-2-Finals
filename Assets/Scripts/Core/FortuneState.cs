using System;

// The Fortune Die is an extra fair d20 that can replace the Malice-lowest die. It only exists while Destiny has at
// least one Malice die, it is never available in the scripted fight, and it costs Audacity.
//
// The player ARMS it before acting (free to arm or disarm). Audacity is only taken when the hero actually rolls
// (Settle), so Defend or a support skill costs nothing. A Loaded Dice reroll keeps the die without paying again.
// Pure C#, no Unity types, so it can be unit tested.
public sealed class FortuneState
{
    public enum Settlement { NotArmed, AlreadyPaid, PaidNow, Dropped }

    public bool Armed { get; private set; }
    public bool HasPaid { get; private set; }

    public static bool CanUse(int maliceDice, bool scripted) => maliceDice > 0 && !scripted;

    // True when the die will really be rolled: armed, still allowed, and either paid already or affordable right now.
    public bool IsActive(int maliceDice, bool scripted, int audacity, int cost) =>
        Armed && CanUse(maliceDice, scripted) && (HasPaid || audacity >= cost);

    // The button. Arming needs the Audacity to be there; disarming is free because nothing is paid until the roll.
    public bool Toggle(int maliceDice, bool scripted, int audacity, int cost)
    {
        if (Armed)
        {
            if (!HasPaid) Armed = false;
        }
        else if (CanUse(maliceDice, scripted) && audacity >= cost)
        {
            Armed = true;
        }

        return Armed;
    }

    // Called once when the hero rolls. PaidNow means the caller must now take `cost` Audacity.
    public Settlement Settle(int maliceDice, bool scripted, int audacity, int cost)
    {
        if (!Armed) return Settlement.NotArmed;
        if (HasPaid) return Settlement.AlreadyPaid;

        if (IsActive(maliceDice, scripted, audacity, cost))
        {
            HasPaid = true;
            return Settlement.PaidNow;
        }

        Armed = false;                     // Audacity fell below the cost (a cheat, All In...) before the roll
        return Settlement.Dropped;
    }

    public void Reset()
    {
        Armed = false;
        HasPaid = false;
    }
}
