using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BattleController : MonoBehaviour {
    public BattleHud hud;
    public EnemyDiceMode enemyDice = EnemyDiceMode.Real;
    GameManager gm; BattleContext ctx; BattleInput input; EncounterOutcome outcome;
    readonly Dictionary<Unit, ITurnHandler> handlers = new Dictionary<Unit, ITurnHandler>();
    readonly Dictionary<HeroUnit, CardDeck> decks = new Dictionary<HeroUnit, CardDeck>();                 // one draw pile and hand per hero
    readonly Dictionary<HeroUnit, List<ICard>> skillCards = new Dictionary<HeroUnit, List<ICard>>();
    List<Unit> order; List<HeroUnit> heroOrder;
    readonly RoundFlow round = new RoundFlow();

    void Start() {
        gm = GameManager.Instance;
        if (gm.Fate == null) gm.NewRun();
        if (gm.Progress.Phase == GamePhase.Normal && (gm.Run == null || gm.Run.Current == null || gm.Run.RetryPending || gm.Run.PendingReward != null)) {
            Debug.LogError("No campaign node is selected (or loot/Savestate is pending). Returning to the map.");
            gm.LoadScene(gm.Campaign.mapScene); return;
        }
        var data = EncounterSelector.Pick(gm);
        if (data == null) { hud.Log("No enemy found. Check GameConfig enemy lists."); return; }
        ctx = new BattleContext(gm, hud, data);
        input = new BattleInput(ctx); outcome = new EncounterOutcome(input);
        var registry = gm.Config.cheats;
        foreach (var hero in ctx.Heroes) {
            // the run's deck grows with loot; every hero draws from their own shuffled copy of it
            decks[hero] = new CardDeck(gm.Run != null && gm.Run.Deck.Count > 0 ? gm.Run.Deck : gm.Config.combatDeck, gm.Config.combatHandSize);
            var cards = new List<ICard>();
            foreach (var skill in hero.Class.skills) if (skill != null) cards.Add(skill);
            skillCards[hero] = cards;
        }
        var coreCards = new List<ICard>();
        foreach (var card in gm.Config.hand) if (card is AttackCardData || card is DefendCardData) coreCards.Add(card);
        var cheatCards = new List<ICard>();
        if (registry != null) foreach (var cheat in registry.cheats) if (cheat != null) cheatCards.Add(cheat);
        hud.Initialize(coreCards, cheatCards); WireInput(); BuildHandlers(registry);
        ctx.Changed += RefreshHud; gm.Fate.Changed += RefreshHud; StartCoroutine(BattleLoop());
    }
    void OnDestroy() { if (gm != null && gm.Fate != null) gm.Fate.Changed -= RefreshHud; }
    void WireInput() {
        hud.HeroClicked += input.SelectAlly;
        hud.CardClicked += card => card.Play(ctx, input); hud.AcceptClicked += input.PressAccept;
        hud.RerollClicked += input.PressReroll; hud.ContinueClicked += input.PressContinue;
        input.CheatRequested += cheat => ctx.PlayCheat(cheat); input.ActionChosen += ctx.RaiseChanged;
    }
    void BuildHandlers(CheatRegistry registry) {
        ICheat reroll = registry != null ? registry.Get("loaded_dice") : null;
        foreach (var hero in ctx.Heroes)
            handlers[hero] = new PlayerTurnHandler(input, new HeroAttackResolver(input, reroll, enemyDice), DeckFor(hero), hero);
        handlers[ctx.Enemy] = new EnemyTurnHandler(enemyDice);
    }
    CardDeck DeckFor(HeroUnit hero) { CardDeck d; return hero != null && decks.TryGetValue(hero, out d) ? d : null; }
    List<ICard> SkillCardsFor(HeroUnit hero) { List<ICard> l; return hero != null && skillCards.TryGetValue(hero, out l) ? l : new List<ICard>(); }
    // The hand on screen belongs to whoever is acting right now.
    void RefreshHud() { if (hud != null && ctx != null) { hud.Refresh(ctx); hud.RefreshCombatHand(DeckFor(ctx.Hero), gm.Config.hand, SkillCardsFor(ctx.Hero)); } }

    // Heroes act in initiative order (agility + d20), then the enemy. With one hero no die is rolled.
    List<Unit> BuildOrder() {
        ctx.Log($"{ctx.Enemy.DisplayName} appears.");
        heroOrder = new List<HeroUnit>(ctx.Heroes);
        if (heroOrder.Count > 1) {
            var initiative = new Dictionary<HeroUnit, int>();
            foreach (var h in heroOrder) initiative[h] = h.Agi + DiceService.D20();
            heroOrder.Sort((a, b) => initiative[b].CompareTo(initiative[a]));
        }
        var list = new List<Unit>();
        foreach (var h in heroOrder) list.Add(h);
        list.Add(ctx.Enemy);
        return list;
    }
    // Audacity is one shared pool; start from the highest any hero asks for.
    int StartingAudacity() { int a = 0; foreach (var h in ctx.Heroes) a = Mathf.Max(a, h.Class.startingAudacity); return a; }

    IEnumerator BattleLoop() {
        ctx.State = BattleState.Initiative; gm.Fate.Audacity = StartingAudacity(); RefreshHud();
        order = BuildOrder(); hud.SetTurnOrder(order); yield return new WaitForSeconds(0.8f);
        while (true) {
            ctx.Round++; round.Begin(ctx);
            foreach (var hero in heroOrder) {
                if (hero.IsDead) continue;                                    // downed heroes sit the fight out
                yield return handlers[hero].Run(ctx);
                if (ctx.Enemy.IsDead) { yield return outcome.Victory(ctx); yield break; }
            }
            yield return handlers[ctx.Enemy].Run(ctx);
            ScriptedLoss.ForceWipeIfDue(ctx);
            if (ctx.Party.AllDown) { yield return outcome.Defeat(ctx); yield break; }
            round.End(ctx); RefreshHud();
        }
    }
}
