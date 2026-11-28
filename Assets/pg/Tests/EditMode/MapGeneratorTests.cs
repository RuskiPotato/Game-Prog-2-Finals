using NUnit.Framework;
using System.Collections.Generic;
using UnityEngine;

public class MapGeneratorTests {
    RunConfig MakeConfig() => ScriptableObject.CreateInstance<RunConfig>();   // defaults: 3 acts, 5 rows

    [Test]
    public void Every_act_follows_the_rules_for_1000_seeds() {
        var cfg = MakeConfig();
        int rows = System.Math.Max(3, cfg.nodesPerAct);
        for (int seed = 1; seed <= 1000; seed++) {
            Rng.Seed(seed);
            var map = MapGenerator.Generate(cfg);
            for (int act = 0; act < cfg.acts; act++) {
                var nodes = map.FindAll(n => n.act == act);
                Assert.AreEqual(2 + 3 * (rows - 2), nodes.Count, $"seed {seed} act {act}");
                var first = nodes.Find(n => n.index == 0);
                var last = nodes.Find(n => n.index == rows - 1);
                Assert.AreEqual(NodeType.Fight, first.type, $"seed {seed} act {act} first");
                Assert.AreEqual(NodeType.Boss, last.type, $"seed {seed} act {act} last");
                Assert.AreEqual(cfg.shopsPerAct, nodes.FindAll(n => n.type == NodeType.Shop).Count, $"seed {seed} act {act} shops");
                Assert.LessOrEqual(nodes.FindAll(n => n.type == NodeType.Elite).Count, cfg.maxElitePerAct);
                Assert.LessOrEqual(nodes.FindAll(n => n.type == NodeType.SnackBreak).Count, cfg.maxSnackPerAct);
            }
        }
    }

    [Test]
    public void Every_node_is_reachable_from_the_first_node() {
        var cfg = MakeConfig();
        for (int seed = 1; seed <= 200; seed++) {
            Rng.Seed(seed);
            var map = MapGenerator.Generate(cfg);
            var seen = new HashSet<string>();
            var stack = new Stack<MapNode>();
            stack.Push(map[0]);
            while (stack.Count > 0) {
                var n = stack.Pop();
                if (!seen.Add(n.id)) continue;
                foreach (var id in n.nextNodeIds) stack.Push(map.Find(x => x.id == id));
            }
            Assert.AreEqual(map.Count, seen.Count, $"seed {seed}");
        }
    }

    [Test]
    public void Same_seed_gives_same_map() {
        var cfg = MakeConfig();
        Rng.Seed(1234); var a = MapGenerator.Generate(cfg);
        Rng.Seed(1234); var b = MapGenerator.Generate(cfg);
        Assert.AreEqual(a.Count, b.Count);
        for (int i = 0; i < a.Count; i++) { Assert.AreEqual(a[i].id, b[i].id); Assert.AreEqual(a[i].type, b[i].type); }
    }
}
