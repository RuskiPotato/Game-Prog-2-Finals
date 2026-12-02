// Applies a SkillData's effect list. Heal / Shield / Status / Audacity all go through Unit.
public static class SkillEffectRunner {
    public static void Apply(BattleContext ctx, SkillData skill) {
        if (skill == null || skill.effects == null) return;
        foreach (var e in skill.effects) {
            if (e == null || !EffectOps.Passes(e.chancePercent)) continue;
            if (e.effectType == SkillEffectType.ModifyAudacity) { EffectOps.ChangeAudacity(ctx, e.amount); continue; }   // shared pool, applied once
            foreach (var target in Targets(ctx, e.target)) ApplyTo(ctx, e, target);
        }
        ctx.RaiseChanged();
    }

    static System.Collections.Generic.List<Unit> Targets(BattleContext ctx, SkillEffectTarget which) {
        var list = new System.Collections.Generic.List<Unit>();
        switch (which) {
            case SkillEffectTarget.Self: list.Add(ctx.Hero); break;
            case SkillEffectTarget.Enemy: list.Add(ctx.Enemy); break;
            case SkillEffectTarget.Ally: list.Add(ctx.AllyTargetOrDefault()); break;
            case SkillEffectTarget.Party: foreach (var h in ctx.Party.LivingHeroes()) list.Add(h); break;
        }
        return list;
    }

    static void ApplyTo(BattleContext ctx, SkillEffect e, Unit target) {
        {
            if (target.IsDead) return;                      // a downed hero can't be healed, shielded or buffed mid-fight
            switch (e.effectType) {
                case SkillEffectType.Heal:
                    target.Heal(e.amount);
                    ctx.Log($"{target.DisplayName} heals {e.amount}.");
                    break;
                case SkillEffectType.Shield:
                    target.AddShield(e.amount);
                    ctx.Log($"{target.DisplayName} gains {e.amount} shield.");
                    break;
                case SkillEffectType.ApplyStatus:
                    target.Statuses.Add(e.statusEffect, e.amount, e.durationTurns);   // hero turn: duration 1 = this round
                    ctx.Log($"{target.DisplayName}: {StatusTracker.NameOf(e.statusEffect)} {e.amount} ({e.durationTurns}t).");
                    break;
                case SkillEffectType.RemoveStatus:
                    target.Statuses.Remove(e.statusEffect);
                    break;
            }
        }
    }
}
