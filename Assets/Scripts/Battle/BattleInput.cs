using System;
using UnityEngine;

// Turns button presses into state the turn handlers can wait on.
public class BattleInput {
    readonly BattleContext ctx;

    public PlayerAction ChosenAction;
    public CombatCardInstance ChosenCombatCard;
    public SkillData ChosenSkill;
    public Reaction ChosenReaction;
    public bool AcceptingReaction;
    public bool ContinuePressed;

    public event Action<CheatData> CheatRequested;
    public event Action ActionChosen;

    public BattleInput(BattleContext ctx) { this.ctx = ctx; }

    public void PressAttack() => Choose(PlayerAction.Attack);
    public void PressDefend() => Choose(PlayerAction.Defend);

    public void PressSkill(SkillData skill) {
        if (skill == null || !ctx.CanAct || ChosenAction != PlayerAction.None || !ctx.Cooldowns.IsReady(skill))
            return;

        ChosenSkill = skill;

        // Support skills that target another hero 
        if (NeedsAllyTarget(skill)) {
            ctx.ActiveSkill = skill;
            ctx.AllyTarget = null;
            ctx.RaiseChanged();
            return;
        }

        Choose(PlayerAction.Skill);
    }

    public void PressCombatCard(CombatCardData card) {
        if (card != null)
            PressCombatCard(new CombatCardInstance(card));
    }

    public void PressCombatCard(CombatCardInstance card) {
        if (card == null || !ctx.CanAct || ChosenAction != PlayerAction.None)
            return;

        ChosenCombatCard = card;
        Choose(card.Data.action == CombatCardAction.Attack
            ? PlayerAction.Attack
            : PlayerAction.Defend);
    }

    void Choose(PlayerAction a) {
        if (!ctx.CanAct || ChosenAction != PlayerAction.None)
            return;

        ChosenAction = a;
        ctx.CanAct = false;
        ActionChosen?.Invoke();
    }

    public void PressCheat(CheatData cheat) {
        if (!ctx.CanAct || ChosenAction != PlayerAction.None)
            return;

        CheatRequested?.Invoke(cheat);
    }

    public void SelectAlly(HeroUnit hero) {
        if (hero == null || hero.IsDead || !ctx.CanAct)
            return;

        if (!NeedsAllyTarget(ctx.ActiveSkill))
            return;

        if (hero == ctx.Hero)
            return;

        ctx.AllyTarget = hero;
        Choose(PlayerAction.Skill);
    }

    static bool NeedsAllyTarget(SkillData skill) {
        if (skill == null || skill.effects == null)
            return false;

        foreach (var effect in skill.effects) {
            if (effect != null && effect.target == SkillEffectTarget.Ally)
                return true;
        }

        return false;
    }

    public void PressAccept() {
        if (AcceptingReaction)
            ChosenReaction = Reaction.Accept;
    }

    public void PressReroll() {
        if (AcceptingReaction)
            ChosenReaction = Reaction.Reroll;
    }

    public void PressContinue() {
        ContinuePressed = true;
    }
}