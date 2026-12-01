using System.Collections;
using UnityEngine;

public class EnemyTurnHandler : ITurnHandler
{
    readonly EnemyDiceMode mode;

    public EnemyTurnHandler(EnemyDiceMode mode = EnemyDiceMode.Visual)
    {
        this.mode = mode;
    }

    // Resolves one enemy attack against the currently active hero.
    // Attack actions have already performed their opposed clash in HeroAttackResolver;
    // defend/support actions come here without a prepared clash and use Defense DC.
    public IEnumerator Run(BattleContext ctx)
    {
        ctx.State = BattleState.EnemyTurn;
        ctx.RaiseChanged();

        yield return new WaitForSeconds(0.15f);

        var enemy = ctx.Enemy;
        var hero = ctx.Hero;
        var fate = ctx.Fate;

        if (enemy == null || enemy.IsDead || hero == null || hero.IsDead || !enemy.AttacksThisTurn)
            yield break;

        bool opposed =
            mode == EnemyDiceMode.Real &&
            ctx.HeroClashed &&
            ctx.EnemyClashRollPrepared;

        bool landed;
        bool tied = false;

        if (opposed)
        {
            // The clash was already revealed during the hero's turn. Do not roll twice.
            if (ctx.HeroLanded)
            {
                landed = false;
            }
            else if (ctx.ClashTie)
            {
                landed = false;
                tied = true;
            }
            else
            {
                // The active hero lost the clash, so the enemy follows through.
                landed = true;
            }
        }
        else if (mode == EnemyDiceMode.Real)
        {
            // Defend/support actions do not have an opposed hero roll.
            // Resolve the enemy's normal attack against this active hero.
            int n = 1 + fate.MaliceDice;
            int best = DiceService.RollHighestDice(
                n,
                out ctx.EnemyClashDice,
                out ctx.EnemyClashKeptIndex
            );

            ctx.EnemyClashBest = best;
            ctx.EnemyClashRollPrepared = true;
            ctx.EnemyClashTotal = best + enemy.AttackModifier;

            yield return ctx.View.TumbleEnemy(n);
            ctx.View.ShowEnemyRoll(ctx.EnemyClashDice, ctx.EnemyClashKeptIndex);

            yield return ctx.View.ShowFinalPower(
                int.MinValue, 0, int.MinValue,
                best, enemy.AttackModifier, ctx.EnemyClashTotal
            );

            ctx.ResolveEnemyAttackRollDefense(ctx.EnemyClashTotal);

            int def = hero.DefenseDc;
            landed = ctx.Scripted || ctx.EnemyClashTotal >= def;

            if (!landed)
                ctx.Log($"{enemy.DisplayName} uses {enemy.CurrentMoveName} ({ctx.EnemyClashTotal} vs {def}): misses.");
        }
        else
        {
            // Visual mode: a hero win/tie stops the attack; otherwise it follows through.
            landed = !ctx.HeroLanded && !ctx.ClashTie;
            tied = ctx.ClashTie;

            if (!ctx.HeroClashed)
            {
                int shown = 1 + fate.MaliceDice;
                int[] fake = EnemyFakeRoll.Make(shown, landed, out int kept);
                yield return ctx.View.TumbleEnemy(shown);
                ctx.View.ShowEnemyRoll(fake, kept);
            }
        }

        if (!landed)
        {
            if (tied)
            {
                ctx.Log($"{enemy.DisplayName} and {hero.DisplayName} tie. Neither side deals damage.");
            }
            else if (ctx.HeroLanded)
            {
                ctx.Log($"{enemy.DisplayName}'s {enemy.CurrentMoveName} is beaten back by {hero.DisplayName}.");
            }

            ctx.Defending = false;
            ctx.RaiseChanged();
            yield return new WaitForSeconds(0.35f);
            yield break;
        }

        // Actual enemy follow-through: the clash has finished, and now the selected
        // enemy move deals damage to the active hero.
        int dmg;

        if (ctx.Scripted)
        {
            dmg = Balance.ScriptedLossDamage(
                hero.MaxHp, hero.Hp, ctx.Game.Config.scriptedLossRounds, ctx.Round, ctx.Defending
            );

            if (ctx.Defending)
                dmg = Mathf.Max(0, dmg - ctx.CardDefendReduction);
        }
        else
        {
            dmg = enemy.RollDamage();

            if (ctx.Defending)
            {
                dmg = (dmg + 1) / 2;
                dmg = Mathf.Max(0, dmg - ctx.CardDefendReduction);
            }
        }

        ctx.Defending = false;

        ctx.RecordEnemyHit(hero);
        dmg = hero.ReceiveHit(dmg);
        Sfx.Play(hero.IsDead ? SoundCue.HeroDown : SoundCue.HeroHit);

        ctx.Log($"{enemy.DisplayName} uses {enemy.CurrentMoveName} on {hero.DisplayName}: {dmg} damage.");

        // Attack effects remain post-hit, matching the existing EnemyMoveRunner semantics.
        if (!hero.IsDead)
            EnemyMoveRunner.OnLand(ctx);
        else
            fate.AddFate(fate.HeroKODelta);

        ScriptedLoss.SweepOthers(ctx, hero);

        ctx.RaiseChanged();
        yield return new WaitForSeconds(0.6f);
    }
}
