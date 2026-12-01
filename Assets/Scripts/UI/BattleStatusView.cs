using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;


public class BattleStatusView : MonoBehaviour
{ 
    [Header("Fate")]
    public GameObject fatePanel;
    public DiamondMeter fateMeter;
    public TMP_Text fateValueText;
    public TMP_Text tierText;
    public TMP_Text maliceText;
    public TMP_Text goldText;

    [Header("Suspicion")]
    public GameObject suspicionPanel;
    public Slider suspicionBar;
    public TMP_Text suspicionTierText;
    public TMP_Text suspicionDetailText;

    [Header("Morale")]
    public GameObject moralePanel;
    public Slider moraleBar;
    public TMP_Text moraleTierText;
    public TMP_Text moraleDetailText;

    [Header("Animation Settings")]
    public float barAnimDuration = 0.35f; 

    [Header("Under-unit HP")]
    public UnitHpTag heroHpTag, enemyHpTag;

    [Header("HeroPanel")]
    public GameObject heroProfilePanel;
    public TMP_Text heroText;
    public Slider heroHpBar;
    public AudacityPips audacityPips;
    public TMP_Text audacityText;
    public bool heroProfileAlwaysVisible = false;

    public TMP_Text enemyText;
    public Slider enemyHpBar;

    [Header("Status lines (optional)")]
    public TMP_Text heroStatusText;
    public TMP_Text enemyStatusText;

    [Header("Odds / turn order")]
    public TMP_Text oddsText;
    public TMP_Text turnOrderText;
    public TurnOrderView turnOrderView;      // optional: a row of portraits. When set, the text above is hidden.
    public string activeColorHex = "FFD35A";
    public string turnOrderSeparator = "  vs  ";
    public bool showEnemyLandChance = false;

    [Header("Clash cards")]
    public GameObject heroActionPanel;
    public TMP_Text heroActionNameText;
    public TMP_Text heroActionDescriptionText;
    public Image heroActionArt;

    public GameObject enemyActionPanel;
    public TMP_Text enemyActionNameText;
    public TMP_Text enemyActionDescriptionText;
    public Image enemyActionArt;

    [Header("Passives")]
    public UnitSelectable heroSelectable, enemySelectable;

    [Header("Sprites (optional, auto-created next to the Selectables)")]
    public UnitSpriteView heroSprite, enemySprite;
    public PassivesPanel heroPassives, enemyPassives;

    enum Selected { None, Hero, Enemy }

    Selected selected = Selected.None;
    HeroUnit inspectedHero;                  // party: the hero whose passives are showing (null = the acting hero)
    BattleContext lastCtx;
    List<Unit> turnOrder = new List<Unit>();

    public bool HasSelection => selected != Selected.None;

    static void SetText(TMP_Text t, string s)
    {
        if (t != null) t.text = s;
    }

    static void SetActive(GameObject g, bool on)
    {
        if (g != null && g.activeSelf != on)
            g.SetActive(on);
    }

    void SetSlider(Slider s, float targetValue)
    {
        if (s == null) return;
        s.DOKill(); 

        if (!s.gameObject.activeInHierarchy)
        {
            s.value = targetValue;
            return;
        }

        s.DOValue(targetValue, barAnimDuration).SetEase(Ease.OutCubic);
    }

    void Awake()
    {
        if (heroSprite == null)
            heroSprite = FindSpriteView(heroSelectable);

        if (enemySprite == null)
            enemySprite = FindSpriteView(enemySelectable);

        if (heroSelectable != null)
            heroSelectable.Clicked += _ => { inspectedHero = null; Select(Selected.Hero); };

        if (enemySelectable != null)
            enemySelectable.Clicked += _ => Select(Selected.Enemy);

        if (heroPassives != null)
            heroPassives.Hide();

        if (enemyPassives != null)
            enemyPassives.Hide();

        SetActive(heroProfilePanel, heroProfileAlwaysVisible);
    }

    public void SetTurnOrder(List<Unit> order)
    {
        turnOrder = order ?? new List<Unit>();

        if (lastCtx != null)
            RefreshTurnOrder(lastCtx);
    }

    // Clicking the selected unit again, or pressing Esc, clears the selection.
    void Select(Selected which)
    {
        selected = selected == which ? Selected.None : which;
        if (selected != Selected.Hero) inspectedHero = null;

        if (lastCtx != null)
            RefreshSelection(lastCtx);
    }

    public void ClearSelection() => Select(selected);

    // Party: clicking a hero's slot opens that hero's passives (click again to close). Works for any hero, not just the acting one.
    public void InspectHero(HeroUnit hero)
    {
        if (hero == null) return;

        if (selected == Selected.Hero && inspectedHero == hero)
        {
            inspectedHero = null;
            selected = Selected.None;
        }
        else
        {
            inspectedHero = hero;
            selected = Selected.Hero;
        }

        if (lastCtx != null)
            RefreshSelection(lastCtx);
    }

    public HeroUnit InspectedHero => inspectedHero;

    // Finds the UnitSpriteView on a unit's Selectable object, adding one if the object has an Image or SpriteRenderer.
    static UnitSpriteView FindSpriteView(UnitSelectable selectable)
    {
        if (selectable == null)
            return null;

        var view = selectable.GetComponent<UnitSpriteView>();

        if (view == null &&
            (selectable.GetComponent<Image>() != null ||
             selectable.GetComponent<SpriteRenderer>() != null))
        {
            view = selectable.gameObject.AddComponent<UnitSpriteView>();
        }

        return view;
    }

    // Hero sprite comes from the hero's class; enemy sprite from the enemy asset.
    void ApplySprites(BattleContext ctx)
    {
        if (heroSprite != null && ctx.Hero != null && ctx.Hero.Class != null)
            heroSprite.Set(ctx.Hero.Class.portrait);

        if (enemySprite != null && ctx.Enemy != null && ctx.Enemy.Data != null)
            enemySprite.Set(ctx.Enemy.Data.portrait);
    }

    public void Refresh(BattleContext ctx)
    {
        lastCtx = ctx;
        ApplySprites(ctx);

        var fate = ctx.Fate;
        bool revealed = ctx.Progress.FateBarRevealed;

        SetActive(fatePanel, revealed);

        if (fateMeter != null)
            fateMeter.SetValue(fate.Fate / 100f);

        SetText(fateValueText, fate.Fate.ToString());
        SetText(tierText, fate.TierName);
        SetText(maliceText,
            $"Malice dice: {fate.MaliceDice}  (rolling {ctx.CurrentDice})" +
            (ctx.HasFortuneDie ? " + Fortune Die" : "") +
            (ctx.CardBonusDice > 0 ? $" + Focused d20 x{ctx.CardBonusDice}" : ""));
        SetText(goldText, $"Gold: {fate.Gold}");

        SetActive(suspicionPanel, revealed);
        SetSlider(suspicionBar, fate.Suspicion / 100f);

        SetText(suspicionTierText, SuspicionInfo.TierOf(fate.Suspicion).ToString());
        SetText(suspicionDetailText,
            $"{fate.Suspicion}/100  -  check DC {SuspicionInfo.CheckDc(fate.Suspicion)}");

        SetActive(moralePanel, revealed && !fate.SoloMode);
        SetSlider(moraleBar, fate.Morale / 100f);

        SetText(moraleTierText, MoraleName(fate.Morale));
        SetText(moraleDetailText,
            $"{fate.Morale}/100  -  rolls {fate.MoraleModifier:+0;-0;+0}");

        if (oddsText != null)
        {
            oddsText.gameObject.SetActive(!ctx.Scripted);

            float p = Odds.HitChance(
                ctx.Enemy.DefenseDc,
                ctx.RollMod,
                ctx.CurrentDice,
                ctx.BonusDiceCount) * 100f;

            oddsText.text =
                $"Hit chance: {p:0.0}%  (need {ctx.Enemy.DefenseDc - ctx.RollMod}+ on die)";
        }

        SetText(heroText,
            $"{ctx.Hero.DisplayName}  HP {ctx.Hero.Hp}/{ctx.Hero.MaxHp}");

        SetSlider(heroHpBar, ctx.Hero.MaxHp > 0
            ? (float)ctx.Hero.Hp / ctx.Hero.MaxHp : 0f); 

        SetText(audacityText, $"Audacity: {fate.Audacity}");

        if (audacityPips != null)
            audacityPips.Set(fate.Audacity);

        SetText(enemyText,
            ctx.Scripted
                ? ctx.Enemy.DisplayName
                : $"{ctx.Enemy.DisplayName}  HP {ctx.Enemy.Hp}/{ctx.Enemy.MaxHp}");

        if (enemyHpBar != null)
        {
            enemyHpBar.gameObject.SetActive(!ctx.Scripted);

            SetSlider(enemyHpBar, ctx.Enemy.MaxHp > 0
                ? (float)ctx.Enemy.Hp / ctx.Enemy.MaxHp
                : 0f); 
        }

        if (heroHpTag != null)
            heroHpTag.Set(ctx.Hero.DisplayName, ctx.Hero.Hp, ctx.Hero.MaxHp, true);

        if (enemyHpTag != null)
            enemyHpTag.Set(ctx.Enemy.DisplayName, ctx.Enemy.Hp, ctx.Enemy.MaxHp, !ctx.Scripted);

        SetText(heroStatusText, StatusLine(ctx.Hero));
        SetText(enemyStatusText, StatusLine(ctx.Enemy));

        RefreshClashCards(ctx);
        RefreshSelection(ctx);
        RefreshTurnOrder(ctx);
    }

    static string StatusLine(Unit u)
    {
        string s = u.Statuses.Describe();

        if (u.Shield > 0)
            s = s.Length > 0
                ? $"Shield {u.Shield}  |  {s}"
                : $"Shield {u.Shield}";

        return s;
    }

    static string MoraleName(int morale) =>
        morale >= 61 ? "Confident" :
        morale >= 50 ? "Steady" :
        morale >= 30 ? "Wavering" : "Breaking";

    // ---- Clash cards ----

    void RefreshClashCards(BattleContext ctx)
    {
        SetActive(enemyActionPanel, ctx.Enemy.Attacks);

        if (enemyActionNameText != null)
            enemyActionNameText.text = EnemyCardName(ctx);

        if (enemyActionDescriptionText != null)
            enemyActionDescriptionText.text = EnemyCardAction(ctx);

        SetCardArt(enemyActionArt, ctx.Enemy.CurrentMove != null ? ctx.Enemy.CurrentMove.art : null);

        bool committed = ctx.ChosenAction != PlayerAction.None;

        SetActive(heroActionPanel, committed);

        if (heroActionNameText != null)
            heroActionNameText.text = HeroCardName(ctx);

        if (heroActionDescriptionText != null)
            heroActionDescriptionText.text = HeroCardAction(ctx);

        SetCardArt(heroActionArt, committed ? ctx.ChosenCardArt : null);
    }

    // Shows the card art in its Image, or hides the Image when there is none.
    static void SetCardArt(Image target, Sprite art)
    {
        if (target == null)
            return;

        target.sprite = art;
        target.preserveAspect = true;
        SetActive(target.gameObject, art != null);
    }

    string EnemyCardName(BattleContext ctx)
    {
        return ctx.Enemy.CurrentMoveName;
    }

    string EnemyCardAction(BattleContext ctx)
    {
        var enemy = ctx.Enemy;
        var move = enemy.CurrentMove;

        if (ctx.Scripted)
            return "";

        if (move != null && move.moveType == EnemyMoveType.Defend)
        {
            string g = move.guardAmount > 0
                ? $"Guard {move.guardAmount}"
                : "Guarding";

            if (move.damageReductionPercent > 0)
                g += $"  -{move.damageReductionPercent}% damage";

            return g + "\nNo attack this round";
        }

        if (move != null && move.moveType == EnemyMoveType.Skill)
            return "No attack this round" + EffectLines(move);

        var d = enemy.Data;

        int die = move != null ? move.damageDie : d.damageDie;
        int bonus = move != null ? move.damageBonus : d.damageBonus;

        string text =
            $"d{die}{bonus:+0;-0;+0} damage\n" +
            $"{1 + ctx.Fate.MaliceDice} dice, keep highest";

        if (showEnemyLandChance)
        {
            text +=
                $"\n{Odds.EnemyHitChance(ctx.Hero.DefenseDc, enemy.AttackModifier, 1 + ctx.Fate.MaliceDice) * 100f:0.0}% to land if you miss";
        }

        return text + EffectLines(move);
    }

    static string EffectLines(EnemyMoveData move)
    {
        if (move == null || move.effects == null || move.effects.Count == 0)
            return "";

        var sb = new StringBuilder();

        foreach (var e in move.effects)
        {
            if (e == null) continue;

            sb.Append('\n');

            switch (e.effectType)
            {
                case EnemyMoveEffectType.ApplyStatus:
                    sb.Append($"{StatusTracker.NameOf(e.statusEffect)} {e.amount} ({e.durationTurns}t)");
                    break;

                case EnemyMoveEffectType.DealDamage:
                    sb.Append($"+{e.amount} damage");
                    break;

                case EnemyMoveEffectType.Heal:
                    sb.Append($"Heal {e.amount}");
                    break;

                case EnemyMoveEffectType.GainGuard:
                    sb.Append($"Guard {e.amount}");
                    break;

                case EnemyMoveEffectType.RemoveStatus:
                    sb.Append($"Cleanse {StatusTracker.NameOf(e.statusEffect)}");
                    break;

                default:
                    sb.Append($"Audacity {e.amount:+0;-0}");
                    break;
            }

            if (e.chancePercent < 100)
                sb.Append($" ({e.chancePercent}%)");
        }

        return sb.ToString();
    }

    string HeroCardName(BattleContext ctx)
    {
        return ctx.ChosenCardTitle ?? ctx.ChosenAction.ToString();
    }

    string HeroCardAction(BattleContext ctx)
    {
        if (ctx.ChosenAction == PlayerAction.Defend)
            return "Halve the hit";

        if (ctx.ActionRollsToHit)
        {
            if (ctx.Scripted)
                return "";

            string text =
                $"{Odds.HitChance(ctx.Enemy.DefenseDc, ctx.RollMod, ctx.CurrentDice, ctx.BonusDiceCount) * 100f:0.0}% to hit";

            if (ctx.ActiveSkill != null)
                text += "\n" + ctx.ActiveSkill.Summary();

            return text;
        }

        return ctx.ActiveSkill != null
            ? ctx.ActiveSkill.Summary()
            : "";
    }

    // ---- Selection / passives ----

    void RefreshSelection(BattleContext ctx)
    {
        SetActive(
            heroProfilePanel,
            heroProfileAlwaysVisible || selected == Selected.Hero);

        if (heroSelectable != null)
            heroSelectable.SetSelected(selected == Selected.Hero);

        if (enemySelectable != null)
            enemySelectable.SetSelected(selected == Selected.Enemy);

        if (selected == Selected.Hero && heroPassives != null)
        {
            var shownHero = inspectedHero != null ? inspectedHero : ctx.Hero;
            var lines = new List<string>(shownHero.Class.passives);

            if (ctx.Progress.FateBarRevealed && ctx.Fate.MaliceDice > 0)
                lines.Insert(0,
                    $"Jinxed: Destiny adds {ctx.Fate.MaliceDice} Malice dice (keep lowest)");

            heroPassives.Show(shownHero.DisplayName, lines);
        }
        else if (heroPassives != null)
        {
            heroPassives.Hide();
        }

        if (selected == Selected.Enemy && enemyPassives != null)
            enemyPassives.Show(ctx.Enemy.DisplayName, ctx.Enemy.Data.passives);
        else if (enemyPassives != null)
            enemyPassives.Hide();
    }

    // ---- Turn order ----

    // A party plays with the PartyHudView stage slots, so the single hero image and its tag step aside.
    public void SetSoloHeroVisible(bool visible)
    {
        if (heroSelectable != null) SetActive(heroSelectable.gameObject, visible);
        if (heroHpTag != null) SetActive(heroHpTag.gameObject, visible);
    }

    void RefreshTurnOrder(BattleContext ctx)
    {
        if (turnOrderView != null)
        {
            turnOrderView.Refresh(ctx, turnOrder);
            if (turnOrderText != null) SetActive(turnOrderText.gameObject, false);
            return;
        }

        if (turnOrderText == null) return;

        if (turnOrder.Count == 0)
        {
            turnOrderText.text = "";
            return;
        }

        Unit active = null;

        switch (ctx.State)
        {
            case BattleState.HeroTurn:
            case BattleState.Roll:
            case BattleState.Resolve:
                active = ctx.Hero;
                break;

            case BattleState.EnemyTurn:
                active = ctx.Enemy;
                break;
        }

        var sb = new StringBuilder();

        if (ctx.Round > 0)
            sb.Append("Round ").Append(ctx.Round).Append("   ");

        for (int i = 0; i < turnOrder.Count; i++)
        {
            if (i > 0)
                sb.Append(turnOrderSeparator);

            var u = turnOrder[i];

            string name = u.IsDead
                ? $"<s>{u.DisplayName}</s>"
                : u.DisplayName;

            if (u == active)
            {
                sb.Append("<b><color=#")
                    .Append(activeColorHex)
                    .Append('>')
                    .Append(name)
                    .Append("</color></b>");
            }
            else
            {
                sb.Append(name);
            }
        }

        turnOrderText.text = sb.ToString();
    }

    void OnDestroy()
    {
        if (suspicionBar != null) suspicionBar.DOKill();
        if (moraleBar != null) moraleBar.DOKill();
        if (heroHpBar != null) heroHpBar.DOKill();
        if (enemyHpBar != null) enemyHpBar.DOKill();
    }
}