using NUnit.Framework;
using UnityEngine;

public class PartyTests {
    static ClassData MakeClass(int hp) {
        var c = ScriptableObject.CreateInstance<ClassData>();
        c.baseStats = new StatBlock { hp = hp, str = 3, mag = 1, agi = 4, cunning = 5 };
        return c;
    }

    [Test]
    public void Solo_fate_ramp_is_unchanged() {
        var f = new FateState { SoloMode = true, Fate = 0 };
        f.ConfigureRollRamp(0.35f, 1);
        for (int i = 0; i < 4; i++) f.ApplyRollOutcome(RollBand.Standard);
        Assert.AreEqual(4 * f.SuccessDelta, f.Fate);
    }

    [Test]
    public void Party_fate_ramp_is_a_share_of_solo_speed_whatever_the_party_size() {
        foreach (int heroes in new[] { 2, 3, 4 }) {
            var f = new FateState { SoloMode = false, Fate = 0 };
            f.ConfigureRollRamp(0.35f, heroes);
            for (int round = 0; round < 10; round++)
                for (int h = 0; h < heroes; h++) f.ApplyRollOutcome(RollBand.Standard);   // every hero succeeds every round
            float solo = 10 * f.SuccessDelta;
            Assert.AreEqual(solo * 0.35f, f.Fate, 1.5f, $"{heroes} heroes");
        }
    }

    [Test]
    public void Party_fate_ramp_still_moves_on_small_deltas() {
        var f = new FateState { SoloMode = false, Fate = 50 };
        f.ConfigureRollRamp(0.35f, 4);
        for (int i = 0; i < 40; i++) f.ApplyRollOutcome(RollBand.Miss);
        Assert.Less(f.Fate, 50);                      // the carry keeps tiny deltas from rounding to zero forever
    }

    [Test]
    public void Party_tracks_living_downed_and_wipe() {
        var party = new PartyState(new[] { MakeClass(20), MakeClass(30) });
        Assert.IsTrue(party.IsParty);
        Assert.AreEqual(2, party.LivingCount);
        party.Heroes[0].TakeDamage(99);
        Assert.AreEqual(1, party.LivingCount);
        Assert.IsFalse(party.AllDown);
        party.Heroes[1].TakeDamage(99);
        Assert.IsTrue(party.AllDown);
    }

    [Test]
    public void Downed_heroes_get_up_at_a_quarter_hp() {
        var party = new PartyState(new[] { MakeClass(20) });
        party.Heroes[0].TakeDamage(99);
        party.ReviveDowned();
        Assert.AreEqual(5, party.Heroes[0].Hp);
        Assert.IsFalse(party.Heroes[0].IsDead);
    }

    [Test]
    public void Party_size_is_capped() {
        var classes = new[] { MakeClass(10), MakeClass(10), MakeClass(10), MakeClass(10), MakeClass(10) };
        Assert.AreEqual(PartyState.MaxSize, new PartyState(classes).Count);
    }

    [Test]
    public void Enemy_hp_scales_only_when_asked() {
        var data = ScriptableObject.CreateInstance<EnemyData>();
        data.hp = 50;
        Assert.AreEqual(50, new EnemyUnit(data).MaxHp);
        Assert.AreEqual(90, new EnemyUnit(data, 1.8f).MaxHp);
    }
}
