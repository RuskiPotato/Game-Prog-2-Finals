using UnityEngine;

// What happens at the edges of a round, kept out of BattleController.
public class RoundFlow {
    // The enemy picks its move first (weighted random), so the clash card can show it and Defend moves take effect before you act.
    public void Begin(BattleContext ctx) {
        ctx.Enemy.ChooseMove();
        ctx.ClearRecords();
        ctx.SetTarget(EnemyTargeting.Pick(ctx));
        if (ctx.Party.IsParty && ctx.Target != null) ctx.Log($"{ctx.Enemy.DisplayName} has its eye on {ctx.Target.DisplayName}.");
        EnemyMoveRunner.OnRoundStart(ctx);
        ctx.RaiseChanged();
    }

    public void End(BattleContext ctx) {
        ctx.State = BattleState.RoundEnd;
        ctx.TickAllCooldowns();
        foreach (var hero in ctx.Heroes) {
            int heroRegen = hero.EndRound();
            if (heroRegen > 0) ctx.Log($"{hero.DisplayName} regenerates {heroRegen}.");
        }
        int enemyRegen = ctx.Enemy.EndRound();
        if (enemyRegen > 0) ctx.Log($"{ctx.Enemy.DisplayName} regenerates {enemyRegen}.");
        ctx.Fate.Audacity = Mathf.Min(5, ctx.Fate.Audacity + 1);
        ctx.RaiseChanged();
    }
}
