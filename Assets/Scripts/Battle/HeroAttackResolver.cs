using System.Collections;
using UnityEngine;

// Resolves a hero attack and, in Real mode, the opposed clash.
public class HeroAttackResolver
{
    readonly BattleInput input;
    readonly ICheat rerollCheat;
    readonly EnemyDiceMode enemyDiceMode;

    public HeroAttackResolver(
        BattleInput input,
        ICheat rerollCheat,
        EnemyDiceMode enemyDiceMode = EnemyDiceMode.Real)
    {
        this.input = input;
        this.rerollCheat = rerollCheat;
        this.enemyDiceMode = enemyDiceMode;
    }

    static RollResult Roll(
        BattleContext ctx,
        int diceCount,
        int minNeeded)
    {
        if (ctx.Scripted)
            return DiceService.RollForcedMiss(diceCount, minNeeded);

        return ctx.BonusDiceCount > 0
            ? DiceService.RollMaliceWithBonus(diceCount, ctx.BonusDiceCount)
            : DiceService.RollMalice(diceCount);
    }

    bool CanReroll(BattleContext ctx)
    {
        return rerollCheat != null
            && ctx.Progress.IsUnlocked(rerollCheat.Id)
            && rerollCheat.CanUse(ctx)
            && ctx.Fate.Audacity >= CheatRunner.AudacityCost(rerollCheat, ctx);
    }

    public IEnumerator Run(BattleContext ctx)
    {
        ctx.State = BattleState.Roll;

        var fate = ctx.Fate;
        var enemy = ctx.Enemy;

        int mod = ctx.RollMod;
        int dc = enemy.DefenseDc;
        int heroDiceCount = ctx.CurrentDice;

        bool boosted =
            ctx.RemovedMaliceDice > 0 ||
            ctx.SleightArmed;

        // An opposed clash only happens against an enemy
        // whose currently selected move is an attack.
        bool hasEnemyAttack = enemy.AttacksThisTurn;

        // With a party, only the hero the enemy is attacking this round clashes with it.
        // Everyone else just rolls against the enemy's DC.
        bool heroIsTarget = ctx.IsTarget(ctx.Hero);

        // Every hero's attack clashes with the enemy's attack roll, not only the targeted hero's.
        // The enemy rolls once per round (RoundEnemyRoll); only the targeted hero's result can cancel the enemy's attack.
        bool opposed =
            hasEnemyAttack &&
            enemyDiceMode == EnemyDiceMode.Real;

        int enemyDiceCount = 0;
        int enemyTotal = 0;
        int fortuneIndex = ctx.BonusDiceCount > 0 ? heroDiceCount : -1;
        int shownHeroDiceCount = heroDiceCount + ctx.BonusDiceCount;

        if (opposed)
        {
            enemyDiceCount = 1 + fate.MaliceDice;

            if (RoundEnemyRoll.TryGet(ctx, out int sharedBest, out int[] sharedDice, out int sharedKept))
            {
                ctx.EnemyClashBest = sharedBest;
                ctx.EnemyClashDice = sharedDice;
                ctx.EnemyClashKeptIndex = sharedKept;
                enemyDiceCount = sharedDice.Length;
            }
            else
            {
                ctx.EnemyClashBest = DiceService.RollHighestDice(
                    enemyDiceCount,
                    out ctx.EnemyClashDice,
                    out ctx.EnemyClashKeptIndex
                );

                RoundEnemyRoll.Set(ctx, ctx.EnemyClashBest, ctx.EnemyClashDice, ctx.EnemyClashKeptIndex);
            }

            ctx.EnemyClashRollPrepared = true;

            enemyTotal =
                ctx.EnemyClashBest + enemy.AttackModifier;

            ctx.EnemyClashTotal = enemyTotal;
        }

        // In a scripted encounter, ensure the hero cannot win.
        int scriptedCap;

        if (opposed)
        {
            scriptedCap = Mathf.Max(
                2,
                enemyTotal - mod + 1
            );
        }
        else
        {
            scriptedCap = Mathf.Max(2, dc - mod);
        }

        var roll = Roll(
            ctx,
            heroDiceCount,
            scriptedCap
        );

        if (ctx.SleightArmed)
        {
            var secondRoll = Roll(
                ctx,
                heroDiceCount,
                scriptedCap
            );

            if (secondRoll.KeptValue > roll.KeptValue)
                roll = secondRoll;
        }

        // Reveal the dice.
        yield return ctx.View.ClashApproach();

        if (opposed)
        {
            yield return ctx.View.TumbleClash(
                shownHeroDiceCount,
                enemyDiceCount,
                fortuneIndex
            );

            ctx.View.ShowRoll(roll);

            ctx.View.ShowEnemyRoll(
                ctx.EnemyClashDice,
                ctx.EnemyClashKeptIndex
            );

            yield return ctx.View.ShowFinalPower(
                roll.KeptValue, mod, roll.KeptValue + mod,
                ctx.EnemyClashBest, enemy.AttackModifier, enemyTotal);
        }
        else
        {
            yield return ctx.View.Tumble(shownHeroDiceCount, fortuneIndex);
            ctx.View.ShowRoll(roll);

            yield return ctx.View.ShowFinalPower(
                roll.KeptValue, mod, roll.KeptValue + mod, 0, 0, -1);
        }

        ctx.State = BattleState.Resolve;

        int total = roll.KeptValue + mod;

        ctx.HeroClashTotal = total;

        bool wonClash;
        bool tiedClash = false;

        if (opposed)
        {
            wonClash = !ctx.Scripted &&
                Balance.WinsClash(
                    total,
                    enemyTotal,
                    true,
                    dc
                );

            tiedClash =
                !ctx.Scripted &&
                total == enemyTotal;
        }
        else
        {
            wonClash =
                !ctx.Scripted &&
                total >= dc;
        }

        // Loaded Dice can reroll a lost clash.
        // The enemy's already-revealed roll remains fixed.
        if (!wonClash && CanReroll(ctx))
        {
            input.ChosenReaction = Reaction.None;
            input.AcceptingReaction = true;

            ctx.View.ShowReactionPanel(true);

            string targetLabel = opposed
                ? $"vs Enemy {enemyTotal}"
                : $"vs DC {dc}";

            ctx.Log(
                $"Clash lost ({total} {targetLabel}). " +
                "Accept it, or reroll with Loaded Dice?"
            );

            yield return new WaitUntil(
                () => input.ChosenReaction != Reaction.None
            );

            input.AcceptingReaction = false;
            ctx.View.ShowReactionPanel(false);

            if (
                input.ChosenReaction == Reaction.Reroll &&
                ctx.PayCheat(rerollCheat)
            )
            {
                boosted = true;

                // Loaded Dice removes Malice dice before its reroll.
                heroDiceCount = ctx.CurrentDice;
                fortuneIndex = ctx.BonusDiceCount > 0 ? heroDiceCount : -1;
                shownHeroDiceCount = heroDiceCount + ctx.BonusDiceCount;

                roll = Roll(
                    ctx,
                    heroDiceCount,
                    scriptedCap
                );

                yield return ctx.View.Tumble(shownHeroDiceCount, fortuneIndex);
                ctx.View.ShowRoll(roll);

                yield return ctx.View.ShowFinalPower(
                    roll.KeptValue, mod, roll.KeptValue + mod,
                    opposed ? ctx.EnemyClashBest : 0,
                    opposed ? enemy.AttackModifier : 0,
                    opposed ? enemyTotal : -1);

                total = roll.KeptValue + mod;

                ctx.HeroClashTotal = total;

                if (opposed)
                {
                    wonClash =
                        !ctx.Scripted &&
                        Balance.WinsClash(
                            total,
                            enemyTotal,
                            true,
                            dc
                        );

                    tiedClash =
                        !ctx.Scripted &&
                        total == enemyTotal;
                }
                else
                {
                    wonClash =
                        !ctx.Scripted &&
                        total >= dc;

                    tiedClash = false;
                }
            }
        }

        // Determine the damage band using the enemy's Defense DC.
        RollBand band = Balance.EvaluateBand(
            total,
            dc,
            wonClash,
            roll.Fumble
        );

        ctx.ResolvePlayerAttackRollDamage(total);

        if (wonClash)
            Sfx.Play(band == RollBand.Crushing ? SoundCue.HitCrushing : band == RollBand.Glancing ? SoundCue.HitGlancing : SoundCue.HitStandard);
        else if (roll.Fumble)
            Sfx.Play(SoundCue.Fumble);
        else if (!tiedClash)
            Sfx.Play(SoundCue.Miss);

        ctx.HeroLanded = wonClash;
        ctx.ClashTie = tiedClash;

        bool defiant =
            band == RollBand.Crushing &&
            boosted;

        if (defiant && wonClash)
            Sfx.Play(SoundCue.DefiantCrush);

        if (defiant)
            fate.AddFate(fate.DefiantCritDelta);
        else
            fate.ApplyRollOutcome(band);

        // Resolve a successful attack.
        if (wonClash)
        {
            var skill = ctx.ActiveSkill;

            int rawDamage = skill != null
                ? skill.RollDamage(ctx.Hero, ctx.CardDamageBonus)
                : ctx.Hero.RollDamage() + ctx.CardDamageBonus;

            int damage = Balance.ApplyBandDamage(
                rawDamage,
                band,
                boosted
            );

            // Preserve the existing damage/status/shield pipeline.
            damage = enemy.ReceiveHit(damage);

            string comparison = opposed
                ? $"{total} vs {enemyTotal} (DC {dc})"
                : $"{total} vs DC {dc}";

            string hitCount =
                skill != null && skill.hits > 1
                    ? $" ({skill.hits} hits)"
                    : "";

            switch (band)
            {
                case RollBand.Glancing:
                    ctx.Log(
                        $"Glancing Hit! {comparison} — " +
                        $"half damage ({damage}){hitCount}."
                    );
                    break;

                case RollBand.Crushing:
                    ctx.Log(
                        defiant
                            ? $"DEFIANT CRUSH! {comparison} — {damage} damage{hitCount}!"
                            : $"Crushing Hit! {comparison} — {damage} damage{hitCount}!"
                    );
                    break;

                default:
                    ctx.Log(
                        $"Hit! {comparison} — {damage} damage{hitCount}."
                    );
                    break;
            }

            // Preserve attack-skill effects.
            if (skill != null && !enemy.IsDead)
                SkillEffectRunner.Apply(ctx, skill);

            if (enemy.IsDead)
            {
                Sfx.Play(SoundCue.EnemyDown);
                fate.AddFate(fate.EnemyDefeatedDelta);
            }
        }
        else if (tiedClash)
        {
            ctx.Log(
                $"CLASH TIE! ({total} vs {enemyTotal}) — " +
                "Neither side lands a hit."
            );
        }
        else
        {
            string comparison = opposed
                ? $"{total} vs {enemyTotal}"
                : $"{total} vs DC {dc}";

            ctx.Log(
                roll.Fumble
                    ? $"FUMBLE! ({comparison})"
                    : (hasEnemyAttack && !heroIsTarget ? $"Miss. ({comparison})" : $"Clash Lost. ({comparison})")
            );

            var taunts = ctx.Game.Config.taunts;

            if (
                ctx.Progress.Phase != GamePhase.Tutorial &&
                taunts != null &&
                taunts.Length > 0
            )
            {
                ctx.View.SetGm(
                    taunts[Random.Range(0, taunts.Length)]
                );
            }
        }

        bool enemyWinsClash =
            opposed &&
            !wonClash &&
            !tiedClash;

        // In Visual mode, a missed hero attack still lets the enemy land.
        if (enemyDiceMode == EnemyDiceMode.Visual && hasEnemyAttack && heroIsTarget)
            enemyWinsClash = !wonClash;

        yield return ctx.View.ClashOutcome(
            wonClash,
            enemyWinsClash,
            tiedClash
        );

        ctx.RaiseChanged();

        yield return new WaitForSeconds(0.35f);
    }
}