using System;
using System.Collections.Generic;

// Shared state for one fight, and the ICheatHost that cheats act on.
public class BattleContext : ICheatHost
{
    public GameManager Game { get; }
    public IBattleView View { get; }
    public PartyState Party { get; }
    public List<HeroUnit> Heroes => Party.Heroes;
    HeroUnit activeHero;
    // The hero whose turn it is (and, during the enemy's phase, the hero being attacked). Everything that used to read the lone hero reads this.
    public HeroUnit Hero => activeHero;
    // The hero the enemy has picked for this round. Null means "whoever is active" (solo play).
    public HeroUnit Target { get; private set; }
    public EnemyUnit Enemy { get; }

    public BattleState State;
    public int Round;
    public bool CanAct;
    public bool Defending;

    public int CardRollModifier { get; private set; }
    public int CardBonusDice { get; private set; }
    public int CardDamageBonus { get; private set; }
    public int CardDefendReduction { get; private set; }

    bool usePlayerAttackRollForDamage;
    bool useEnemyAttackRollForDefense;

    public bool CheatedThisFight, FailedThisFight;

    // Existing skill system — preserved.
    public SkillData ActiveSkill;
    readonly Dictionary<HeroUnit, SkillCooldowns> cooldowns = new Dictionary<HeroUnit, SkillCooldowns>();
    public SkillCooldowns Cooldowns => CooldownsFor(Hero);
    public SkillCooldowns CooldownsFor(HeroUnit hero) {
        SkillCooldowns c;
        if (!cooldowns.TryGetValue(hero, out c)) { c = new SkillCooldowns(); cooldowns[hero] = c; }
        return c;
    }
    public void TickAllCooldowns() { foreach (var c in cooldowns.Values) c.Tick(); }

    // Ally-targeting skills: the hero the player picked (null = auto-pick, see AllyTargetOrDefault).
    public HeroUnit AllyTarget;

    // Current action.
    public PlayerAction ChosenAction;
    public string ChosenCardTitle;
    public UnityEngine.Sprite ChosenCardArt;     // art of the card/skill the hero committed this turn

    // Opposed clash state.
    public bool HeroLanded;
    public bool ClashTie;
    public int HeroClashTotal;
    public int EnemyClashTotal;

    // Enemy's real roll, prepared before the clash reveal.
    public int[] EnemyClashDice;
    public int EnemyClashKeptIndex = -1;
    public int EnemyClashBest;
    public bool EnemyClashRollPrepared;

    public int RemovedMaliceDice { get; private set; }
    public bool SleightArmed { get; private set; }

    public event Action Changed;

    public FateState Fate => Game.Fate;
    public ProgressState Progress => Game.Progress;

    public bool Scripted => Progress.Phase == GamePhase.FirstEncounter;

    // Hero.AttackModifier already includes attack/accuracy statuses.
    public int RollMod =>
        Hero.AttackModifier + Fate.MoraleModifier + CardRollModifier;

    // Preserve the original die calculation from your project.
    public int CurrentDice =>
        Math.Max(1, Fate.TotalDice - RemovedMaliceDice);

    // Fortune is a free counter-roll while Destiny has at least one Malice die.
    // It is disabled during the deliberately scripted first encounter.
    public bool HasFortuneDie => Fate.MaliceDice > 0 && !Scripted;
    // Separate fair d20s rolled beside the Malice pool: the Fortune Die plus Focused Roll dice.
    public int BonusDiceCount => (HasFortuneDie ? 1 : 0) + (Scripted ? 0 : CardBonusDice);

    public bool ActionRollsToHit =>
        ChosenAction == PlayerAction.Attack ||
        (ChosenAction == PlayerAction.Skill &&
         ActiveSkill != null &&
         ActiveSkill.kind == SkillKind.Attack);

    public BattleContext(GameManager game, IBattleView view, EnemyData enemy)
    {
        Game = game;
        View = view;
        Party = game.Party;
        activeHero = Party.Leader;
        Enemy = new EnemyUnit(enemy, PartyBalance.EnemyHpScale(game, Party.Count));

        // Preserve the original battle-state cleanup.
        Party.ClearBattleState();
    }

    public void RaiseChanged() => Changed?.Invoke();

    // ---- Party plumbing ----
    public void SetActiveHero(HeroUnit hero) {
        if (hero == null) return;
        activeHero = hero;
        Party.SetActive(hero);
    }

    public void SetTarget(HeroUnit hero) => Target = hero;
    public bool IsTarget(HeroUnit hero) => Target == null || hero == Target;

    // Support skills that name an ally: the player's pick, else the living ally with the lowest HP share, else the caster.
    public HeroUnit AllyTargetOrDefault() {
        if (AllyTarget != null && !AllyTarget.IsDead) return AllyTarget;
        HeroUnit best = null; float bestShare = 2f;
        foreach (var h in Party.Heroes) {
            if (h == Hero || h.IsDead) continue;
            float share = h.MaxHp > 0 ? (float)h.Hp / h.MaxHp : 1f;
            if (share < bestShare) { bestShare = share; best = h; }
        }
        return best ?? Hero;
    }

    // Each hero acts before the enemy does, and the enemy resolves its attack on the target afterwards.
    // So what the target did in its own turn is saved here and put back when the enemy's turn starts.
    sealed class HeroTurnRecord {
        public bool Landed, Tie, Defending, EnemyRollPrepared, NeedsEnemyRollForDefense;
        public PlayerAction Action;
        public int HeroTotal, EnemyTotal, EnemyBest, EnemyKeptIndex, DefendReduction;
        public int[] EnemyDice;
    }
    readonly Dictionary<HeroUnit, HeroTurnRecord> records = new Dictionary<HeroUnit, HeroTurnRecord>();

    public void ClearRecords() => records.Clear();

    public void CommitHeroTurn(HeroUnit hero) {
        if (hero == null) return;
        records[hero] = new HeroTurnRecord {
            Landed = HeroLanded, Tie = ClashTie, Defending = Defending, Action = ChosenAction,
            EnemyRollPrepared = EnemyClashRollPrepared, NeedsEnemyRollForDefense = useEnemyAttackRollForDefense,
            HeroTotal = HeroClashTotal, EnemyTotal = EnemyClashTotal, EnemyBest = EnemyClashBest,
            EnemyKeptIndex = EnemyClashKeptIndex, DefendReduction = CardDefendReduction, EnemyDice = EnemyClashDice,
        };
    }

    // Start of the enemy's phase: make the target the active hero and restore what it did this round.
    public void BeginEnemyResolution(HeroUnit target) {
        if (target == null) target = Hero;
        SetActiveHero(target);
        HeroTurnRecord r;
        if (!records.TryGetValue(target, out r)) r = new HeroTurnRecord { Action = PlayerAction.None };
        HeroLanded = r.Landed; ClashTie = r.Tie; Defending = r.Defending; ChosenAction = r.Action;
        EnemyClashRollPrepared = r.EnemyRollPrepared; useEnemyAttackRollForDefense = r.NeedsEnemyRollForDefense;
        HeroClashTotal = r.HeroTotal; EnemyClashTotal = r.EnemyTotal; EnemyClashBest = r.EnemyBest;
        EnemyClashKeptIndex = r.EnemyKeptIndex; CardDefendReduction = r.DefendReduction; EnemyClashDice = r.EnemyDice;
    }

    public void ResetTurnModifiers()
    {
        RemovedMaliceDice = 0;

        CardRollModifier = 0;
        CardBonusDice = 0;
        CardDamageBonus = 0;
        CardDefendReduction = 0;

        ActiveSkill = null;
        AllyTarget = null;
        Defending = false;

        usePlayerAttackRollForDamage = false;
        useEnemyAttackRollForDefense = false;

        SleightArmed = false;

        HeroLanded = false;
        ClashTie = false;
        HeroClashTotal = 0;
        EnemyClashTotal = 0;

        EnemyClashDice = null;
        EnemyClashKeptIndex = -1;
        EnemyClashBest = 0;
        EnemyClashRollPrepared = false;
    }

    public void AddCardRollModifier(int value)
    {
        CardRollModifier += value;
        Changed?.Invoke();
    }

    // Bonus card dice are rolled separately from the Malice pool.
    // The Malice pool keeps its lowest die; the bonus pool can replace it
    // only when a bonus die rolls higher.
    public void AddCardBonusDice(int value)
    {
        CardBonusDice = Math.Max(0, CardBonusDice + value);
        Changed?.Invoke();
    }

    public void AddCardDamageBonus(int value)
    {
        CardDamageBonus += value;
        Changed?.Invoke();
    }

    public void AddCardDefendReduction(int value)
    {
        CardDefendReduction += value;
        Changed?.Invoke();
    }

    public void UsePlayerAttackRollForDamage()
    {
        usePlayerAttackRollForDamage = true;
    }

    public void UseEnemyAttackRollForDefense()
    {
        useEnemyAttackRollForDefense = true;
    }

    public void ResolvePlayerAttackRollDamage(int finalAttackTotal)
    {
        if (!usePlayerAttackRollForDamage) return;

        CardDamageBonus += Math.Max(0, finalAttackTotal);
        usePlayerAttackRollForDamage = false;

        Changed?.Invoke();
    }

    public bool NeedsEnemyAttackRollForDefense =>
        useEnemyAttackRollForDefense;

    public void ResolveEnemyAttackRollDefense(int finalEnemyAttackTotal)
    {
        if (!useEnemyAttackRollForDefense) return;

        CardDefendReduction += Math.Max(0, finalEnemyAttackTotal);
        useEnemyAttackRollForDefense = false;

        Changed?.Invoke();
    }

    public void AddCardAudacity(int value)
    {
        Fate.Audacity = Math.Min(
            5,
            Fate.Audacity + Math.Max(0, value)
        );

        Changed?.Invoke();
    }

    // ICheatHost
    public void RemoveMaliceDice(int count)
    {
        RemovedMaliceDice = count;
        Changed?.Invoke();
    }

    public void ArmSleightOfHand()
    {
        SleightArmed = true;
        Changed?.Invoke();
    }

    public void Log(string message) => View.Log(message);

    public bool PlayCheat(ICheat cheat)
    {
        var result = CheatRunner.TryPlay(cheat, this);
        Track(result);
        Changed?.Invoke();

        return result.Played;
    }

    public bool PayCheat(ICheat cheat)
    {
        var result = CheatRunner.TryPay(cheat, this);
        Track(result);
        Changed?.Invoke();

        return result.Played;
    }

    void Track(CheatResult result)
    {
        if (result.SuspicionChecked)
            CheatedThisFight = true;

        if (result.Noticed)
            FailedThisFight = true;
    }
}