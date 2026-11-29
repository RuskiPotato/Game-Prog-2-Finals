using UnityEngine;

public static class EncounterSelector {
    // Reset Encounter: a fight or elite from the same list as the current node, never the enemy already on screen.
    public static EnemyData PickDifferent(GameManager gm, EnemyData current) {
        var cfg = gm.Config;
        if (gm.Run == null || gm.Run.Current == null) return null;
        var node = gm.Run.Current;
        var list = node.type == NodeType.Elite && cfg.elites.Count > 0 ? cfg.elites : cfg.fights;
        var options = new System.Collections.Generic.List<EnemyData>();
        foreach (var e in list) if (e != null && e != current) options.Add(e);
        if (options.Count == 0) return null;
        return options[Rng.Get(RngStream.Events).Next(options.Count)];
    }

    public static EnemyData Pick(GameManager gm) {
        var cfg = gm.Config;
        if (gm.Progress.Phase == GamePhase.Tutorial) return cfg.dummy;
        if (gm.Progress.Phase == GamePhase.FirstEncounter) return cfg.scriptedBrute;
        if (gm.Run == null || gm.Run.Current == null) return null;
        var node = gm.Run.Current;
        if (node.type == NodeType.Boss && cfg.bosses.Count > 0)
            return cfg.bosses[Mathf.Min(node.act, cfg.bosses.Count - 1)];
        var list = node.type == NodeType.Elite && cfg.elites.Count > 0 ? cfg.elites : cfg.fights;
        if (list.Count == 0) return null;
        return list[Rng.Get(RngStream.Events).Next(list.Count)];
    }
}
