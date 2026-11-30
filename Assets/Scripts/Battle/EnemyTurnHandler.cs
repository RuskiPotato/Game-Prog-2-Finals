
using System.Collections;
using UnityEngine;

public class EnemyTurnHandler : ITurnHandler
{
    readonly EnemyDiceMode mode;
    AudioManager audioManager;

    public EnemyTurnHandler(EnemyDiceMode mode = EnemyDiceMode.Visual)
    {
        this.mode = mode;
        GameObject audioObject = GameObject.FindGameObjectWithTag("Audio");
        if (audioObject != null)
            audioManager = audioObject.GetComponent<AudioManager>();
    }

    public IEnumerator Run(BattleContext ctx)
    {
        yield return RunPrimary(ctx);
        yield return RunExtraAttacks(ctx);
    }

    // Bigger parties draw extra enemy attacks. Each one targets a random living hero, rolls its own attack against that
    // hero's Defense DC (no clash: the heroes' clash is with the main attack), and its damage goes through the normal hit pipeline.
    IEnumerator RunExtraAttacks(BattleContext ctx)
    {
        var enemy = ctx.Enemy;
        var run = ctx.Game != null && ctx.Game.Config != null ? ctx.Game.Config.run : null;

        if (run == null || ctx.Scripted || enemy == null || enemy.IsDead || !enemy.AttacksThisTurn)
            yield break;

        int heroes = ctx.Party.Count;
        float expected = run.extraEnemyAttackPerExtraHero * Mathf.Max(0, heroes - 1);
        int count = Mathf.FloorToInt(expected);
        if (Random.value < expected - count) count++;
        count = Mathf.Min(count, Mathf.Max(0, run.maxExtraEnemyAttacks));

        for (int i = 0; i < count; i++)
        {
            var living = ctx.Party.LivingHeroes();
            if (living.Count == 0) yield break;

            var target = living[Random.Range(0, living.Count)];
            ctx.BeginEnemyResolution(target);
            var hero = ctx.Hero;

            int n = 1 + ctx.Fate.MaliceDice;
            int best = DiceService.RollHighestDice(n, out int[] dice, out int kept);
            int total = best + enemy.AttackModifier;

            yield return ctx.View.TumbleEnemy(n);
            ctx.View.ShowEnemyRoll(dice, kept);
            yield return ctx.View.ShowFinalPower(int.MinValue, 0, int.MinValue, best, enemy.AttackModifier, total);

            int def = hero.DefenseDc;

            if (total < def)
            {
                ctx.Log($"{enemy.DisplayName} strikes again at {hero.DisplayName} ({total} vs {def}): misses.");
            }
            else
            {
                int dmg = enemy.RollDamage();

                if (ctx.Defending)
                    dmg = Mathf.Max(0, (dmg + 1) / 2 - ctx.CardDefendReduction);

                dmg = hero.ReceiveHit(dmg);
                ctx.Log($"{enemy.DisplayName} strikes again at {hero.DisplayName} ({total} vs {def}): {dmg} damage.");

                if (!hero.IsDead)
                    EnemyMoveRunner.OnLand(ctx);
                else
                    ctx.Fate.AddFate(ctx.Fate.HeroKODelta);
            }

            ctx.RaiseChanged();
            yield return new WaitForSeconds(0.6f);
        }
    }

    IEnumerator RunPrimary(BattleContext ctx)
    {
        ctx.State = BattleState.EnemyTurn;
        ctx.RaiseChanged();

        yield return new WaitForSeconds(0.3f);

        // The targeted hero becomes the active one, with what it did this round put back.
        ctx.BeginEnemyResolution(ctx.Target);

        var enemy = ctx.Enemy;
        var hero = ctx.Hero;
        var fate = ctx.Fate;

        // The move was already chosen at round start.
        // Do not call ChooseMove() again here.
        if (!enemy.Attacks)
        {
            ctx.Log($"{enemy.DisplayName} just stands there.");
            yield return new WaitForSeconds(0.5f);
            yield break;
        }

        // Defend and Skill moves do not perform attack clashes.
        if (!enemy.AttacksThisTurn)
        {
            if (enemy.CurrentMoveType == EnemyMoveType.Skill)
                EnemyMoveRunner.OnSkillPhase(ctx);

            ctx.Defending = false;
            ctx.RaiseChanged();

            yield return new WaitForSeconds(0.6f);
            yield break;
        }

        bool isDefendClash =
            ctx.ChosenAction == PlayerAction.Defend;

        if (isDefendClash)
            yield return ctx.View.ClashApproach();

        bool landed;
        bool tied = false;

        if (mode == EnemyDiceMode.Real)
        {
            // Another hero may already have clashed with this round's enemy roll even if the target did not attack.
            if (!ctx.EnemyClashRollPrepared &&
                RoundEnemyRoll.TryGet(ctx, out int sharedBest, out int[] sharedDice, out int sharedKept))
            {
                ctx.EnemyClashBest = sharedBest;
                ctx.EnemyClashDice = sharedDice;
                ctx.EnemyClashKeptIndex = sharedKept;
                ctx.EnemyClashRollPrepared = true;
            }

            // The real enemy roll may already have been prepared
            // during the hero's opposed attack roll.
            if (!ctx.EnemyClashRollPrepared)
            {
                int n = 1 + fate.MaliceDice;

                ctx.EnemyClashBest = DiceService.RollHighestDice(
                    n,
                    out ctx.EnemyClashDice,
                    out ctx.EnemyClashKeptIndex
                );

                ctx.EnemyClashRollPrepared = true;
                RoundEnemyRoll.Set(ctx, ctx.EnemyClashBest, ctx.EnemyClashDice, ctx.EnemyClashKeptIndex);

                yield return ctx.View.TumbleEnemy(n);

                ctx.View.ShowEnemyRoll(
                    ctx.EnemyClashDice,
                    ctx.EnemyClashKeptIndex
                );
            }

            else if (ctx.Party != null && ctx.Party.IsParty && ctx.EnemyClashDice != null)
            {
                // Party: the enemy's roll was made during this hero's turn, but the other heroes have acted since
                // and the dice tray was cleared. Show the stored roll again so the enemy visibly rolls its attack.
                yield return ctx.View.TumbleEnemy(ctx.EnemyClashDice.Length);

                ctx.View.ShowEnemyRoll(
                    ctx.EnemyClashDice,
                    ctx.EnemyClashKeptIndex
                );
            }

            int total =
                ctx.EnemyClashBest + enemy.AttackModifier;

            ctx.EnemyClashTotal = total;

            // Final power on the enemy's kept die (the hero side is skipped).
            yield return ctx.View.ShowFinalPower(
                int.MinValue, 0, int.MinValue,
                ctx.EnemyClashBest, enemy.AttackModifier, total);

            ctx.ResolveEnemyAttackRollDefense(total);

            int def = hero.DefenseDc;

            // If the hero already won the opposed clash,
            // the enemy's attack is cancelled.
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
                landed = ctx.Scripted || total >= def;
            }

            if (tied)
            {
                ctx.Log(
                    $"{enemy.DisplayName} and the hero tie in the clash. Neither lands a hit."
                );
            }
            else if (!landed && !ctx.HeroLanded)
            {
                ctx.Log(
                    $"{enemy.DisplayName} uses {enemy.CurrentMoveName} ({total} vs {def}): misses."
                );
            }
            else if (landed && !ctx.Scripted)
            {
                ctx.Log(
                    $"{enemy.DisplayName} uses {enemy.CurrentMoveName} ({total} vs {def}): lands."
                );
            }
        }
        else if (ctx.HeroLanded || ctx.ClashTie)
        {
            // Visual mode: a hero win or tie prevents enemy damage.
            landed = false;
            tied = ctx.ClashTie;

            int shown = 1 + fate.MaliceDice;

            int[] fake = EnemyFakeRoll.Make(
                shown,
                false,
                out int fk
            );

            yield return ctx.View.TumbleEnemy(shown);

            ctx.View.ShowEnemyRoll(fake, fk);
        }
        else
        {
            // Visual mode: a hero miss means the enemy lands.
            landed = true;

            int shown = 1 + fate.MaliceDice;

            if (ctx.NeedsEnemyAttackRollForDefense)
            {
                int rolled = DiceService.RollHighestDice(
                    shown,
                    out ctx.EnemyClashDice,
                    out ctx.EnemyClashKeptIndex
                );

                ctx.ResolveEnemyAttackRollDefense(
                    rolled + enemy.AttackModifier
                );

                yield return ctx.View.TumbleEnemy(shown);

                ctx.View.ShowEnemyRoll(
                    ctx.EnemyClashDice,
                    ctx.EnemyClashKeptIndex
                );
            }
            else
            {
                int[] fake = EnemyFakeRoll.Make(
                    shown,
                    true,
                    out int fk
                );

                yield return ctx.View.TumbleEnemy(shown);

                ctx.View.ShowEnemyRoll(fake, fk);
            }
        }

        // Show the result when the hero chose Defend.
        if (isDefendClash && mode == EnemyDiceMode.Real)
        {
            yield return ctx.View.ClashOutcome(
                false,
                landed
            );
        }

        if (!landed)
        {
            if (tied)
            {
                ctx.Log("Neither side deals damage.");
            }
            else if (ctx.HeroLanded)
            {
                ctx.Log(
                    $"{enemy.DisplayName}'s {enemy.CurrentMoveName} is beaten back."
                );
            }

            ctx.Defending = false;
            ctx.RaiseChanged();

            yield return new WaitForSeconds(0.6f);
            yield break;
        }

        int dmg;

        if (ctx.Scripted)
        {
            dmg = Balance.ScriptedLossDamage(
                hero.MaxHp,
                hero.Hp,
                ctx.Game.Config.scriptedLossRounds,
                ctx.Round,
                ctx.Defending
            );

            if (ctx.Defending)
            {
                dmg = Mathf.Max(
                    0,
                    dmg - ctx.CardDefendReduction
                );
            }
        }
        else
        {
            dmg = enemy.RollDamage();

            if (ctx.Defending)
            {
                dmg = (dmg + 1) / 2;

                dmg = Mathf.Max(
                    0,
                    dmg - ctx.CardDefendReduction
                );
            }
        }

        ctx.Defending = false;

        ctx.RecordEnemyHit(hero);          // so Flashback can put the hit back
        // Preserve statuses and shields.
        if (audioManager != null)
            audioManager.PlaySFX(audioManager.Damage);
        dmg = hero.ReceiveHit(dmg);

        ctx.Log(
            $"{enemy.DisplayName} uses {enemy.CurrentMoveName}: {dmg} damage."
        );

        if (!hero.IsDead)
            EnemyMoveRunner.OnLand(ctx);

        if (hero.IsDead)
            fate.AddFate(fate.HeroKODelta);

        ScriptedLoss.SweepOthers(ctx, hero);     // the scripted fight takes the whole party down

        ctx.RaiseChanged();

        yield return new WaitForSeconds(0.6f);
    }
}
