using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : Singleton<GameManager> {
    public static readonly string[] FirstUnlocks = { "loaded_dice", "bargain_fate", "sleight_of_hand" };
    public static readonly string[] ActTwoUnlocks = { "read_your_fate", "gaslight", "flashback", "reset_encounter", "bribery" };

    public GameConfig Config { get; private set; }
    public CampaignConfig Campaign { get; private set; }
    public FateState Fate;
    public ProgressState Progress;
    public PartyState Party;
    // The party leader (first hero). Campaign code that predates parties still reads this.
    public HeroUnit Hero {
        get { return Party != null ? Party.Leader : null; }
        set { Party = new PartyState(); if (value != null) Party.Heroes.Add(value); }
    }
    public RunState Run;
    public bool SoloMode = true;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Bootstrap() {
        if (Instance != null) return;
        new GameObject("GameManager").AddComponent<GameManager>();
    }

    protected override void OnSingletonAwake() {
        Config = Resources.Load<GameConfig>("GameConfig");
        if (Config == null) Debug.LogError("GameConfig not found. Run Paperboard God > Create Default Assets.");
        else Campaign = Config.campaign != null ? Config.campaign : ScriptableObject.CreateInstance<CampaignConfig>();
    }

    public void NewRun(int seed = 0, bool solo = true, bool prologue = true, System.Collections.Generic.IList<ClassData> partyClasses = null) {
        if (seed == 0) seed = System.Environment.TickCount;
        Rng.Seed(seed);
        SoloMode = solo;
        Progress = new ProgressState();
        Fate = new FateState { SoloMode = solo };
        if (prologue) Fate.SetPhase(Progress.Phase);
        else {
            Progress.Phase = GamePhase.Normal;
            foreach (var id in FirstUnlocks) Progress.Unlock(id);
            Fate.SetPhase(GamePhase.Normal);
            Fate.Fate = Config.run.startingFate;
        }
        if (partyClasses == null || partyClasses.Count == 0)
            partyClasses = Config.startingParty != null && Config.startingParty.Count > 0
                ? (System.Collections.Generic.IList<ClassData>)Config.startingParty
                : new[] { Config.classes.Default };
        Party = new PartyState(partyClasses);
        if (Party.IsParty) { SoloMode = false; Fate.SoloMode = false; }       // Morale only matters with a party
        Fate.ConfigureRollRamp(Config.run.partyFateRamp, Party.Count);
        Fate.FortuneAudacityCost = Mathf.Max(0, Config.run.fortuneAudacityCost);
        Fate.Audacity = Hero.Class.startingAudacity;
        Run = new RunState(seed, MapGenerator.Generate(Config.run), Config.run.savestatesPerRun);
        Run.Deck.AddRange(Config.combatDeck);
    }

    public void BeginCampaignAfterPrologue() {
        Progress.Phase = GamePhase.Normal;
        foreach (var id in FirstUnlocks) Progress.Unlock(id);
        Fate.SetPhase(GamePhase.Normal);
        Fate.Fate = Config.run.startingFate;
        Fate.Notify();
    }

    public void EnterAct(int act) {
        // Each cheat asset says which Act unlocks it (CheatData.unlockAtAct, 1-based). Without a registry, fall back to the Act 2 list.
        var registry = Config != null ? Config.cheats : null;
        if (registry != null) {
            foreach (var cheat in registry.cheats)
                if (cheat != null && cheat.unlockAtAct >= 2 && cheat.unlockAtAct <= act + 1) Progress.Unlock(cheat.id);
        } else if (act == 1) foreach (var id in ActTwoUnlocks) Progress.Unlock(id);
        Fate.Suspicion = 0;
        Fate.Notify();
    }

    public void LoadScene(string sceneName) => SceneManager.LoadScene(sceneName);
}
