// Snack Break and Rules Dispute. Both are "pick one" events.
public static class NodeEventLogic {
    public static void SnackEat(int snackHeal, HeroUnit hero) => hero.Heal(snackHeal);

    // Resting heals the whole party and restores Morale (Morale is a no-op in solo play).
    public static void SnackEat(CampaignConfig cfg, int snackHeal, PartyState party, FateState fate) {
        foreach (var h in party.Heroes) if (!h.IsDead) h.Heal(snackHeal);
        fate.AddMorale(cfg.snackMorale);
        fate.Notify();
    }
    public static void SnackLayLow(CampaignConfig cfg, FateState fate) => fate.AddSuspicion(-cfg.snackSuspicion);

    // Bluff the referee: a Suspicion check (fair d20 + Cunning/divisor vs 8 + Suspicion/10).
    public static bool DisputeBluff(CampaignConfig cfg, FateState fate, HeroUnit hero) {
        bool pass = fate.SuspicionCheck(hero.Cunning);
        if (pass) { fate.Gold += cfg.bluffGold; fate.Notify(); }
        else fate.AddFate(cfg.bluffFailFate);
        return pass;
    }

    public static bool DisputeConcede(CampaignConfig cfg, FateState fate) {
        if (fate.Gold < cfg.concedeGold) return false;
        fate.Gold -= cfg.concedeGold;
        fate.AddFate(-cfg.concedeFateDrop);
        fate.Notify();
        return true;
    }
}
