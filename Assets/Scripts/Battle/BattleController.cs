
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BattleController : MonoBehaviour
{
    public BattleHud hud;
    public EnemyDiceMode enemyDice = EnemyDiceMode.Real;

    GameManager gm;
    BattleContext ctx;
    BattleInput input;
    EncounterOutcome outcome;

    readonly Dictionary<Unit, ITurnHandler> handlers = new Dictionary<Unit, ITurnHandler>();
    readonly Dictionary<HeroUnit, CardDeck> decks = new Dictionary<HeroUnit, CardDeck>();
    readonly Dictionary<HeroUnit, List<ICard>> skillCards = new Dictionary<HeroUnit, List<ICard>>();

    List<Unit> order;
    List<HeroUnit> heroOrder;

    readonly RoundFlow round = new RoundFlow();

    void Start()
    {
        gm = GameManager.Instance;

        if (gm.Fate == null)
            gm.NewRun();

        if (gm.Progress.Phase == GamePhase.Normal)
        {
            if (gm.Run == null ||
                gm.Run.Current == null ||
                gm.Run.RetryPending ||
                gm.Run.PendingReward != null)
            {
                Debug.LogError(
                    $"BATTLE ENTRY FAILED:\n" +
                    $"Run exists: {gm.Run != null}\n" +
                    $"Selected Node ID: {(gm.Run != null ? gm.Run.SelectedNodeId : "NULL")}\n" +
                    $"Current Node: {(gm.Run != null && gm.Run.Current != null ? gm.Run.Current.type.ToString() : "NULL")}\n" +
                    $"Retry Pending: {(gm.Run != null && gm.Run.RetryPending)}\n" +
                    $"Pending Reward: {(gm.Run != null && gm.Run.PendingReward != null)}"
                );

                gm.LoadScene(gm.Campaign.mapScene);
                return;
            }
        }

        var data = EncounterSelector.Pick(gm);
        EnemyMusic.Override = data != null ? data.musicCue : MusicCue.None;

        if (data == null)
        {
            hud.Log("No enemy found. Check GameConfig enemy lists.");
            return;
        }

        ctx = new BattleContext(gm, hud, data);

        input = new BattleInput(ctx);
        outcome = new EncounterOutcome(input);

        var registry = gm.Config.cheats;

        foreach (var hero in ctx.Heroes)
        {
            decks[hero] = new CardDeck(
                gm.Run != null && gm.Run.Deck.Count > 0
                    ? gm.Run.Deck
                    : gm.Config.combatDeck,
                gm.Config.combatHandSize
            );

            var cards = new List<ICard>();

            foreach (var skill in hero.Class.skills)
                if (skill != null)
                    cards.Add(skill);

            skillCards[hero] = cards;
        }

        var coreCards = new List<ICard>();

        foreach (var card in gm.Config.hand)
            if (card is AttackCardData || card is DefendCardData)
                coreCards.Add(card);

        var cheatCards = new List<ICard>();

        if (registry != null)
            foreach (var cheat in registry.cheats)
                if (cheat != null)
                    cheatCards.Add(cheat);

        hud.Initialize(coreCards, cheatCards);

        WireInput();
        BuildHandlers(registry);

        ctx.Changed += RefreshHud;
        gm.Fate.Changed += RefreshHud;

        StartCoroutine(BattleLoop());
    }

    void OnDestroy()
    {
        if (gm != null && gm.Fate != null)
            gm.Fate.Changed -= RefreshHud;
    }

    void WireInput()
    {
        hud.HeroClicked += input.SelectAlly;
        hud.CardClicked += card => card.Play(ctx, input);
        hud.AcceptClicked += input.PressAccept;
        hud.RerollClicked += input.PressReroll;
        hud.ContinueClicked += input.PressContinue;
        hud.FortuneClicked += ctx.ToggleFortune;

        input.CheatRequested += cheat => ctx.PlayCheat(cheat);
        input.ActionChosen += ctx.RaiseChanged;
    }

    void BuildHandlers(CheatRegistry registry)
    {
        ICheat reroll = registry != null ? registry.Get("loaded_dice") : null;

        var enemyTurn = new EnemyTurnHandler(enemyDice);

        foreach (var hero in ctx.Heroes)
            handlers[hero] = new PlayerTurnHandler(
                input,
                new HeroAttackResolver(input, reroll, enemyDice),
                DeckFor(hero),
                hero,
                enemyTurn
            );
    }

    CardDeck DeckFor(HeroUnit hero)
    {
        CardDeck d;
        return hero != null && decks.TryGetValue(hero, out d) ? d : null;
    }

    List<ICard> SkillCardsFor(HeroUnit hero)
    {
        List<ICard> l;
        return hero != null && skillCards.TryGetValue(hero, out l) ? l : new List<ICard>();
    }

    void RefreshHud()
    {
        if (hud != null && ctx != null)
        {
            hud.Refresh(ctx);
            hud.RefreshCombatHand(
                DeckFor(ctx.Hero),
                gm.Config.hand,
                SkillCardsFor(ctx.Hero)
            );
        }
    }

    List<Unit> BuildOrder()
    {
        ctx.Log($"{ctx.Enemy.DisplayName} appears.");

        heroOrder = new List<HeroUnit>(ctx.Heroes);

        if (heroOrder.Count > 1)
        {
            var initiative = new Dictionary<HeroUnit, int>();

            foreach (var h in heroOrder)
                initiative[h] = h.Agi + DiceService.D20();

            heroOrder.Sort((a, b) => initiative[b].CompareTo(initiative[a]));
        }

        var list = new List<Unit>();

        foreach (var h in heroOrder)
            list.Add(h);

        list.Add(ctx.Enemy);

        return list;
    }

    int StartingAudacity()
    {
        int a = 0;

        foreach (var h in ctx.Heroes)
            a = Mathf.Max(a, h.Class.startingAudacity);

        return a;
    }

    IEnumerator BattleLoop()
    {
        ctx.State = BattleState.Initiative;
        gm.Fate.Audacity = StartingAudacity();

        RefreshHud();

        order = BuildOrder();

        hud.SetTurnOrder(order);

        yield return new WaitForSeconds(0.8f);

        // Quick tutorial popups (dummy fight, and the first real fight after the scripted loss).
        var tips = TutorialContent.PagesFor(gm);
        if (tips.Count > 0)
            yield return TutorialPopups.Show(tips);

        while (true)
        {
            ctx.Round++;
            round.Begin(ctx);

            foreach (var hero in heroOrder)
            {
                if (hero.IsDead)
                    continue;

                yield return handlers[hero].Run(ctx);

                if (ctx.Enemy.IsDead)
                {
                    yield return outcome.Victory(ctx);
                    yield break;
                }
            }

            // Enemy attacks are resolved immediately after each active hero's action.
            ScriptedLoss.ForceWipeIfDue(ctx);

            if (ctx.Party.AllDown)
            {
                yield return outcome.Defeat(ctx);
                yield break;
            }

            round.End(ctx);
            RefreshHud();
        }
    }
}
