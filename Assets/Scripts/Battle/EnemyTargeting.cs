// Who the enemy goes for this round. Picked at round start so the UI can show it before the heroes act.
// With one living hero no random number is drawn, so solo runs replay exactly as before.
public static class EnemyTargeting {
    public static HeroUnit Pick(BattleContext ctx) {
        var living = ctx.Party.LivingHeroes();
        if (living.Count == 0) return null;
        if (living.Count == 1) return living[0];
        return living[Rng.Get(RngStream.Combat).Next(living.Count)];
    }
}
