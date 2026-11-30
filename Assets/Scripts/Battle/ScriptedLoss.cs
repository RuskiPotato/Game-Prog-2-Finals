using UnityEngine;

// The scripted first fight is unwinnable. With a party it has to take the whole party down, not just the hero the enemy aimed at:
// every living hero is beaten down a little each round, and by round scriptedLossRounds (GameConfig, default 5) nobody is left standing.
public static class ScriptedLoss
{
    static int Rounds(BattleContext ctx) => Mathf.Max(1, ctx.Game.Config.scriptedLossRounds);

    // After the targeted hero has taken the scripted hit, the rest of the party takes theirs.
    public static void SweepOthers(BattleContext ctx, HeroUnit alreadyHit)
    {
        if (!ctx.Scripted || !ctx.Party.IsParty)
            return;

        int rounds = Rounds(ctx);
        bool swept = false;

        foreach (var h in ctx.Party.Heroes)
        {
            if (h == alreadyHit || h.IsDead)
                continue;

            int dmg = Balance.ScriptedLossDamage(h.MaxHp, h.Hp, rounds, ctx.Round, false);
            if (ctx.Round >= rounds)
                dmg = h.Hp + h.Shield;                     // the shield cannot save anyone on the last round

            h.TakeDamage(dmg);
            swept = true;
            if (h.IsDead)
                ctx.Fate.AddFate(ctx.Fate.HeroKODelta);
        }

        if (swept)
            ctx.Log($"{ctx.Enemy.DisplayName} tramples the rest of the party.");
    }

    // Safety net: if the enemy skipped its attack on the final round (Defend/Skill move), Destiny finishes the job anyway.
    public static bool ForceWipeIfDue(BattleContext ctx)
    {
        if (!ctx.Scripted || ctx.Round < Rounds(ctx) || ctx.Party.AllDown)
            return false;

        foreach (var h in ctx.Party.Heroes)
        {
            if (h.IsDead)
                continue;

            h.TakeDamage(h.Hp + h.Shield);
            ctx.Fate.AddFate(ctx.Fate.HeroKODelta);
        }

        ctx.Log("Destiny snaps its fingers. The party falls.");
        ctx.RaiseChanged();
        return true;
    }
}
