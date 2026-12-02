using System;
using System.Collections.Generic;

public struct TutorialPage
{
    public string Title, Body;

    public string[] Targets;

    public Func<bool> Until;

    public TutorialPage(string title, string body, params string[] targets)
    {
        Title = title; Body = body; Targets = targets; Until = null;
    }
}

public static class TutorialContent
{
    static BattleContext practiceShownFor;

    public static List<TutorialPage> PagesFor(GameManager gm)
    {
        if (gm == null || gm.Progress == null) return new List<TutorialPage>();

        switch (gm.Progress.Phase)
        {
            case GamePhase.Tutorial:
                var pages = CorePages();
                pages.Add(DummyGoalPage());
                return pages;

            case GamePhase.Normal:
                if (gm.Run != null && !gm.Run.FirstFightTipsShown)
                {
                    gm.Run.FirstFightTipsShown = true;
                    return RiggedDicePages(gm);
                }
                break;
        }

        return new List<TutorialPage>();
    }

    // Interactive step: the first hero turn of the dummy fight. `chosen` becomes true once the player has picked a card.
    public static List<TutorialPage> PracticePagesFor(GameManager gm, BattleContext ctx, Func<bool> chosen)
    {
        var list = new List<TutorialPage>();
        if (gm == null || gm.Progress == null || gm.Progress.Phase != GamePhase.Tutorial) return list;
        if (ctx == null || practiceShownFor == ctx) return list;
        practiceShownFor = ctx;

        var page = new TutorialPage("Your turn!",
            "Now you try. Click a card in your hand to play it. Attack is a good place to start.",
            "hand");
        page.Until = chosen;
        list.Add(page);
        return list;
    }

    public static List<TutorialPage> ReplayPages(GameManager gm)
    {
        var pages = CorePages();
        pages.AddRange(RiggedDicePages(gm));
        return pages;
    }

    // ---- pages ----

    static List<TutorialPage> CorePages() => new List<TutorialPage>
    {
        new TutorialPage("Destiny's table",
            "Destiny runs a rigged tabletop game, and you are sitting at it. Win every encounter on the map, " +
            "beat each act's boss and reach the end of the campaign. Destiny cheats, so you will have to cheat back."),
        new TutorialPage("Your turn",
            "On your turn, click one card in your hand to play it. Click a hero or an enemy to read their passives. " +
            "After a roll, press Accept or Continue to move on. Press Esc to pause.",
            "hand"),
        new TutorialPage("Attack",
            "Choose an Attack card to roll a d20 and add your attack modifier. " +
            "If the total reaches the enemy's Defense DC, you hit. The line in the middle of the screen shows what you need on the die.",
            "odds", "hand"),
        new TutorialPage("Hits and misses",
            "Higher rolls hit harder: Glancing, Standard, then Crushing. A natural 1 on the die you keep is a fumble."),
        new TutorialPage("Defend and Skills",
            "Defend cuts the damage you take this round. Skills are stronger but go on cooldown (CD), " +
            "so they come back after a few turns.",
            "hand")
    };

    static TutorialPage DummyGoalPage() => new TutorialPage("Training",
        "The Training Dummy never hits back. Bring its HP to 0 to finish your training. Good luck!",
        "enemyhp");

    static List<TutorialPage> RiggedDicePages(GameManager gm)
    {
        var pages = new List<TutorialPage>
        {
            new TutorialPage("Destiny is rigging the dice",
                "The Fate bar at the top is now live. The higher Fate climbs (Ire, Irritated, Furious, Wrathful), " +
                "the more Malice dice Destiny adds. You roll them all and keep the LOWEST. Enemies keep the highest.",
                "fate"),
            new TutorialPage("Clashing",
                "When an enemy attacks, you clash. Your total (die + modifier) goes up against theirs. " +
                "Higher wins. A tie does nothing. If you lose the clash, their attack lands."),
            new TutorialPage("Cheat back",
                "The Cheats button lets you bend the rules by spending Audacity. Audacity grows each round. " +
                "Cheating raises Suspicion, so don't overdo it.",
                "cheats", "audacity")
        };

        int cost = gm != null && gm.Fate != null ? gm.Fate.FortuneAudacityCost : 1;
        pages.Add(new TutorialPage("The Fortune Die",
            "Once Destiny adds Malice dice, you can arm the Fortune Die before acting. It adds one fair d20 and you keep the higher result. " +
            (cost > 0 ? $"It costs {cost} Audacity when you roll." : "It is free, but you have to turn it on."),
            "fortune", "cheats"));

        if (gm == null || !gm.SoloMode)
            pages.Add(new TutorialPage("Morale",
                "With a party, Morale changes every roll. Winning fights and resting raise it. " +
                "Burning Savestates and some cheats lower it.",
                "morale"));

        return pages;
    }
}
