using NUnit.Framework;
using UnityEngine;

public class AllInTests {
    [Test]
    public void Spending_all_audacity_empties_the_pool_and_reports_the_amount() {
        var f = new FateState { Audacity = 4 };
        int changed = 0;
        f.Changed += () => changed++;
        Assert.AreEqual(4, f.SpendAllAudacity());
        Assert.AreEqual(0, f.Audacity);
        Assert.AreEqual(1, changed);
    }

    [Test]
    public void Spending_with_an_empty_pool_is_a_harmless_no_op() {
        var f = new FateState { Audacity = 0 };
        int changed = 0;
        f.Changed += () => changed++;
        Assert.AreEqual(0, f.SpendAllAudacity());
        Assert.AreEqual(0, f.Audacity);
        Assert.AreEqual(0, changed);
    }

    [Test]
    public void Summary_mentions_the_audacity_cost() {
        var s = ScriptableObject.CreateInstance<SkillData>();
        s.kind = SkillKind.Attack;
        s.damageMultiplier = 2f;
        s.spendsAllAudacity = true;
        Assert.AreEqual("1 hit x2 dmg, spends all Audacity", s.Summary());
        Object.DestroyImmediate(s);
    }
}
