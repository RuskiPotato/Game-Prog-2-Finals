using System.Collections.Generic;

// The heroes taking part in a run. One hero is a legal party (solo play); up to MaxSize are supported.
// Fate, Suspicion, Audacity, Morale and Gold stay shared and live on FateState; HP, statuses and cooldowns are per hero.
public class PartyState {
    public const int MaxSize = 4;
    public const float ReviveHpFraction = 0.25f;     // downed heroes get back up after a won fight with this share of max HP

    public readonly List<HeroUnit> Heroes = new List<HeroUnit>();
    public int ActiveIndex;

    public PartyState() { }
    public PartyState(IEnumerable<ClassData> classes) {
        if (classes == null) return;
        foreach (var c in classes) {
            if (c == null || Heroes.Count >= MaxSize) continue;
            Heroes.Add(new HeroUnit(c));
        }
    }

    public int Count => Heroes.Count;
    public bool IsParty => Heroes.Count > 1;
    public HeroUnit Leader => Heroes.Count > 0 ? Heroes[0] : null;
    public HeroUnit Active => Heroes.Count > 0 ? Heroes[System.Math.Max(0, System.Math.Min(ActiveIndex, Heroes.Count - 1))] : null;

    public void SetActive(HeroUnit hero) {
        int i = Heroes.IndexOf(hero);
        if (i >= 0) ActiveIndex = i;
    }

    public List<HeroUnit> LivingHeroes() {
        var list = new List<HeroUnit>();
        foreach (var h in Heroes) if (!h.IsDead) list.Add(h);
        return list;
    }

    public int LivingCount { get { int n = 0; foreach (var h in Heroes) if (!h.IsDead) n++; return n; } }
    public bool AllDown => Heroes.Count > 0 && LivingCount == 0;

    public void ClearBattleState() { foreach (var h in Heroes) h.ClearBattleState(); }
    public void FullHealAll() { foreach (var h in Heroes) h.FullHeal(); }

    // After a win: anyone who went down gets back up at a fraction of max HP.
    public void ReviveDowned(float fraction = ReviveHpFraction) {
        foreach (var h in Heroes) if (h.IsDead) h.Revive(fraction);
    }
}

// Party-size scaling in one place so it can be tuned (RunConfig) without touching battle code.
public static class PartyBalance {
    public static float EnemyHpScale(GameManager gm, int heroCount) {
        if (heroCount <= 1 || gm == null || gm.Progress == null || gm.Progress.Phase != GamePhase.Normal) return 1f;
        float perExtra = gm.Config != null && gm.Config.run != null ? gm.Config.run.enemyHpPerExtraHero : 0.8f;
        return 1f + System.Math.Max(0f, perExtra) * (heroCount - 1);
    }
}
