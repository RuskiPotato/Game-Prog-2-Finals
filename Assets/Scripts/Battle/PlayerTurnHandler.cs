using System.Collections;
using UnityEngine;

public class PlayerTurnHandler : ITurnHandler {
    readonly BattleInput input;
    readonly HeroAttackResolver attack;
    readonly CardDeck deck;
    readonly HeroUnit hero;          // whose turn this handler runs
    readonly EnemyTurnHandler enemyTurn;

    public PlayerTurnHandler(BattleInput input, HeroAttackResolver attack, CardDeck deck, HeroUnit hero = null, EnemyTurnHandler enemyTurn = null) {
        this.input = input;
        this.attack = attack;
        this.deck = deck;
        this.hero = hero;
        this.enemyTurn = enemyTurn;
    }

    // Art of the permanent Attack / Defend card (the ones listed in GameConfig.hand).
    static Sprite CoreCardArt(BattleContext ctx, PlayerAction action) {
        var hand = ctx.Game != null && ctx.Game.Config != null ? ctx.Game.Config.hand : null;
        if (hand == null) return null;
        foreach (var card in hand) {
            if (card == null) continue;
            if (action == PlayerAction.Attack && card is AttackCardData) return card.Art;
            if (action == PlayerAction.Defend && card is DefendCardData) return card.Art;
        }
        return null;
    }

    public IEnumerator Run(BattleContext ctx) {
        ctx.State = BattleState.HeroTurn;
        if (hero != null) ctx.SetActiveHero(hero);
        ctx.ResetTurnModifiers();
        input.ChosenAction = PlayerAction.None;
        input.ChosenCombatCard = null;
        input.ChosenSkill = null;
        if (deck != null) deck.DrawToHand();
        ctx.ChosenAction = PlayerAction.None;
        ctx.ChosenCardTitle = null;
        ctx.ChosenCardArt = null;
        ctx.HeroLanded = false;
        ctx.CanAct = true;
        ctx.Log(ctx.Party.IsParty ? $"{ctx.Hero.DisplayName}'s turn." : "Your turn.");
        ctx.RaiseChanged();

        // Tutorial dummy fight, first turn: a practice popup that waits until the player plays a card.
        var practice = TutorialContent.PracticePagesFor(ctx.Game, ctx, () => input.ChosenAction != PlayerAction.None);
        if (practice.Count > 0)
            yield return TutorialPopups.Show(practice);

        yield return new WaitUntil(() => input.ChosenAction != PlayerAction.None);

        ctx.ChosenAction = input.ChosenAction;
        var skill = input.ChosenSkill;
        ctx.ActiveSkill = skill;
        ctx.ChosenCardTitle = skill != null ? skill.Title
            : input.ChosenCombatCard != null ? input.ChosenCombatCard.Title : input.ChosenAction.ToString();
        ctx.ChosenCardArt = skill != null ? skill.Art
            : input.ChosenCombatCard != null ? input.ChosenCombatCard.Art : CoreCardArt(ctx, input.ChosenAction);
        if (input.ChosenCombatCard != null) input.ChosenCombatCard.Data.Apply(ctx);
        if (skill != null) {
            ctx.Cooldowns.Start(skill);
            if (skill.kind == SkillKind.Attack) ctx.AddCardRollModifier(skill.attackRollModifier);
            if (skill.spendsAllAudacity) {
                int spent = ctx.Fate.SpendAllAudacity();
                ctx.Log(spent > 0 ? $"{skill.Title}: you spend all {spent} Audacity." : $"{skill.Title}: no Audacity left to spend.");
            }
        }
        ctx.RaiseChanged();

        if (ctx.ActionRollsToHit) {
            yield return attack.Run(ctx);
        } else if (skill != null) {
            ctx.Log($"You use {skill.Title}.");
            SkillEffectRunner.Apply(ctx, skill);        // Support skill: no roll, the enemy's attack still comes
            yield return new WaitForSeconds(0.5f);
        } else {
            ctx.Defending = true;
            ctx.Fate.Audacity = Mathf.Min(5, ctx.Fate.Audacity + 1);
            ctx.Log("You brace. +1 Audacity. The enemy's attack will land for half.");
            ctx.RaiseChanged();
            yield return new WaitForSeconds(0.5f);
        }

        if (input.ChosenCombatCard != null && deck != null) {
            if (input.ChosenCombatCard.Data.exhaustOnPlay) deck.Exhaust(input.ChosenCombatCard);
            else deck.Play(input.ChosenCombatCard);
        }

        // Enemy attacks are resolved immediately against the hero whose turn just ended.
        // This keeps the clash local to the active hero and removes the need to save
        // and restore a target's turn state later in a separate enemy phase.
        if (enemyTurn != null && !ctx.Enemy.IsDead && ctx.Enemy.AttacksThisTurn && !ctx.Hero.IsDead)
            yield return enemyTurn.Run(ctx);

        ctx.RaiseChanged();
    }
}