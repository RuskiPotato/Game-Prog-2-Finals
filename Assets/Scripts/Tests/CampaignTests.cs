
using NUnit.Framework;
using UnityEngine;

public class CampaignTests {
    CombatCardData Card(string name) {
        var c = ScriptableObject.CreateInstance<CombatCardData>();
        c.displayName = name;
        return c;
    }

    CampaignConfig Config() {
        var cfg = ScriptableObject.CreateInstance<CampaignConfig>();
        for (int i = 0; i < 5; i++) {
            var c = Card("Card" + i);
            cfg.lootPool.Add(c);
            cfg.shopStock.Add(new ShopEntry { card = c, price = 10 });
        }
        return cfg;
    }

    RunState Run(int savestates = 2) => new RunState(1, new System.Collections.Generic.List<MapNode>(), savestates);

    [Test]
    public void Reward_offers_distinct_cards_up_to_the_choice_count() {
        var cfg = Config(); cfg.rewardChoices = 3;
        var picks = RewardLogic.Roll(cfg, new System.Random(5));
        Assert.AreEqual(3, picks.Count);
        CollectionAssert.AllItemsAreUnique(picks);
    }

    [Test]
    public void Claiming_a_reward_adds_it_to_the_run_deck() {
        var run = Run();
        var card = Card("x");
        run.PendingReward = new System.Collections.Generic.List<CombatCardData> { card };
        RewardLogic.Claim(card, run);
        Assert.IsNull(run.PendingReward);
        CollectionAssert.Contains(run.Deck, card);
    }

    [Test]
    public void Buying_a_card_spends_gold_once() {
        var cfg = Config();
        var fate = new FateState { Gold = 25 };
        var run = Run();
        var stock = ShopLogic.Generate(cfg, new System.Random(2));
        var offer = stock.cards[0];
        Assert.IsTrue(ShopLogic.BuyCard(offer, fate, run));
        Assert.AreEqual(15, fate.Gold);
        Assert.IsFalse(ShopLogic.BuyCard(offer, fate, run));          // already sold
        Assert.AreEqual(1, run.Deck.Count);
    }

    [Test]
    public void Cannot_buy_without_enough_gold() {
        var cfg = Config();
        var fate = new FateState { Gold = 5 };
        var stock = ShopLogic.Generate(cfg, new System.Random(2));
        Assert.IsFalse(ShopLogic.BuyCard(stock.cards[0], fate, Run()));
        Assert.AreEqual(5, fate.Gold);
    }

    [Test]
    public void Retry_spends_a_savestate_and_is_limited() {
        var cfg = Config();
        var cls = ScriptableObject.CreateInstance<ClassData>();
        cls.baseStats.hp = 20;
        var hero = new HeroUnit(cls);
        hero.TakeDamage(20);
        var fate = new FateState();
        var run = Run(1);
        run.RetryPending = true;
        Assert.IsTrue(RetryLogic.CanRetry(run));
        Assert.IsTrue(RetryLogic.Retry(cfg, run, fate, hero));
        Assert.AreEqual(20, hero.Hp);
        Assert.IsFalse(run.RetryPending);
        Assert.IsFalse(RetryLogic.CanRetry(run));
    }

    [Test]
    public void Completing_a_node_closes_the_ones_you_passed_over() {
        var cfg = ScriptableObject.CreateInstance<RunConfig>();
        Rng.Seed(7);
        var run = new RunState(7, MapGenerator.Generate(cfg), 2);
        var start = run.Map.Find(n => n.index == 0 && n.act == 0);
        run.SelectNode(start.id);
        run.CompleteCurrent();
        var row1 = run.Map.FindAll(n => n.act == 0 && n.index == 1);
        Assert.IsTrue(row1.TrueForAll(n => n.unlocked));       // all three lanes open after the start node
        run.SelectNode(row1[0].id);
        run.CompleteCurrent();
        Assert.IsFalse(row1[1].unlocked);                      // the lanes you didn't take are closed
        Assert.IsFalse(row1[2].unlocked);
        Assert.IsTrue(run.Map.Find(n => n.act == 0 && n.index == 2 && n.lane == 0).unlocked);
    }
}
