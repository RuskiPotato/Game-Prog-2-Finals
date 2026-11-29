// GDD: a defeated node can be retried through a Flashback / Savestate (limited per run); Flashback costs 10 Morale.
public static class RetryLogic {
    public static bool CanRetry(RunState run) => run != null && run.Savestates > 0;

    public static bool Retry(CampaignConfig cfg, RunState run, FateState fate, PartyState party) {
        if (!run.TrySpendSavestate()) return false;
        party.FullHealAll();
        fate.AddMorale(-cfg.retryMoraleLoss);     // no-op in solo
        run.RetryPending = false;
        return true;
    }

    public static bool Retry(CampaignConfig cfg, RunState run, FateState fate, HeroUnit hero) {
        if (!run.TrySpendSavestate()) return false;
        hero.FullHeal();
        fate.AddMorale(-cfg.retryMoraleLoss);     // no-op in solo
        run.RetryPending = false;
        return true;
    }
}
