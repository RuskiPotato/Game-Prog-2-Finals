using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;


public class ExplorationMapController : MonoBehaviour
{
    [Header("Map")]
    public RectTransform mapRoot;
    public Button nodeButtonPrefab;
    [Tooltip("Optional. If empty, simple UI Images are created automatically for connections.")]
    public Image connectionPrefab;

    [Header("Map Layout")]
    [Min(24f)] public float nodeWidth = 112f;
    [Min(24f)] public float nodeHeight = 58f;
    [Min(2f)] public float connectionThickness = 5f;
    [Range(0.15f, 0.45f)] public float laneSpread = 0.29f;
    [Min(8f)] public float verticalPadding = 42f;

    [Header("Node Colours")]
    public Color lockedColor = new Color(0.34f, 0.32f, 0.29f, 0.78f);
    public Color availableColor = new Color(0.83f, 0.72f, 0.49f, 1f);
    public Color selectedColor = new Color(1f, 0.88f, 0.48f, 1f);
    public Color visitedColor = new Color(0.42f, 0.48f, 0.39f, 0.85f);
    public Color connectionColor = new Color(0.60f, 0.48f, 0.32f, 0.9f);
    public Color activeConnectionColor = new Color(0.91f, 0.73f, 0.37f, 1f);

    [Header("Header / Details")]
    public TMP_Text actText;
    public TMP_Text resourceText;
    public TMP_Text nodeTitleText;
    public TMP_Text nodeDescriptionText;
    public Button actionButton;
    public TMP_Text actionButtonText;
    public TMP_Text statusText;

    [Header("Campaign pop-up")]
    public ChoicePanel choicePanel;
    public TMP_Text savestateText, deckText;

    [Header("Node Tokens")]
    public Sprite fightToken;
    public Sprite eliteToken;
    public Sprite shopToken;
    public Sprite snackToken;
    public Sprite eventToken;
    public Sprite bossToken;
    public float tokenSize = 64f;
    public float selectedScale = 1.2f;
    public bool showLabelsWithTokens = false;
    public Color tokenAvailable = new Color(0.88f, 0.88f, 0.82f, 1f);
    public Color tokenSelected = Color.white;
    public Color tokenVisited = new Color(0.45f, 0.5f, 0.45f, 0.7f);
    public Color tokenLocked = new Color(0.30f, 0.30f, 0.30f, 0.75f);
    public Image nodeIcon;

    GameManager gm;
    CampaignConfig cfg;
    MapNode selected;
    readonly List<GameObject> spawned = new List<GameObject>();
    readonly Dictionary<string, Button> nodeButtons = new Dictionary<string, Button>();
    readonly Dictionary<string, Vector2> nodePositions = new Dictionary<string, Vector2>();

    void Start()
    {
        gm = GameManager.Instance;
        if (gm == null || gm.Run == null)
        {
            if (statusText) statusText.text = "No active run. Start a new game.";
            if (actionButton) actionButton.interactable = false;
            return;
        }

        if (mapRoot == null || nodeButtonPrefab == null)
        {
            Debug.LogError("ExplorationMapController requires Map Root and Node Button Prefab references.", this);
            if (statusText) statusText.text = "Campaign map is missing its Map Root or Node Button Prefab.";
            return;
        }

        if (actionButton)
        {
            actionButton.onClick.RemoveListener(ConfirmNode);
            actionButton.onClick.AddListener(ConfirmNode);
            actionButton.interactable = false;
        }

        cfg = gm.Campaign;
        DrawMap();
        RefreshHeader();
        Route();
    }

    // Anything waiting from the last fight comes first: a Savestate decision, then loot.
    void Route()
    {
        if (choicePanel == null) { gm.Run.RetryPending = false; gm.Run.PendingReward = null; return; }
        if (gm.Run.RetryPending) { ShowRetry(); return; }
        if (gm.Run.PendingReward != null && gm.Run.PendingReward.Count > 0) { ShowReward(); return; }
        gm.Run.PendingReward = null;
        choicePanel.Hide();
    }

    void DrawMap()
    {
        ClearMap();

        if (gm == null || gm.Run == null || mapRoot == null) return;

        // Only display the currently active Act. The next Act appears after its boss is defeated.
        int currentAct = gm.Run.CurrentAct;
        List<MapNode> actNodes = gm.Run.Map
            .Where(n => n.act == currentAct)
            .OrderBy(n => n.index)
            .ThenBy(n => n.lane)
            .ToList();

        if (actNodes.Count == 0)
        {
            if (statusText) statusText.text = "No campaign nodes found for this Act.";
            return;
        }

        float width = mapRoot.rect.width;
        float height = mapRoot.rect.height;
        if (width <= 1f || height <= 1f)
        {
            Debug.LogWarning("MapRoot has no usable size. Give its RectTransform a non-zero width and height.", mapRoot);
            return;
        }

        int maxRow = Mathf.Max(1, actNodes.Max(n => n.index));
        float usableHeight = Mathf.Max(1f, height - verticalPadding * 2f);
        float laneOffset = Mathf.Min(width * laneSpread, width * 0.38f);

        foreach (MapNode node in actNodes)
        {
            float x = (node.lane - 1) * laneOffset;
            // Row 0 (start) is at the bottom; the boss (last row) is at the top.
            float y = -height * 0.5f + verticalPadding + (node.index / (float)maxRow) * usableHeight;
            nodePositions[node.id] = new Vector2(x, y);
        }

        DrawConnections(actNodes);
        DrawNodes(actNodes);
        RefreshNodeVisuals();
    }

    void DrawConnections(List<MapNode> actNodes)
    {
        foreach (MapNode node in actNodes)
        {
            if (!nodePositions.TryGetValue(node.id, out Vector2 from)) continue;

            foreach (string nextId in node.nextNodeIds)
            {
                MapNode next = actNodes.Find(n => n.id == nextId);
                if (next == null || !nodePositions.TryGetValue(next.id, out Vector2 to)) continue;

                Image line = connectionPrefab != null
                    ? Instantiate(connectionPrefab, mapRoot)
                    : CreateConnectionImage();

                line.name = "Connection_" + node.id + "_to_" + next.id;
                line.raycastTarget = false;
                line.color = (node.visited || next.unlocked) ? activeConnectionColor : connectionColor;

                RectTransform rt = line.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                Vector2 delta = to - from;
                rt.anchoredPosition = (from + to) * 0.5f;
                rt.sizeDelta = new Vector2(delta.magnitude, connectionThickness);
                rt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
                line.gameObject.SetActive(true);
                line.transform.SetAsFirstSibling();
                spawned.Add(line.gameObject);
            }
        }
    }

    Image CreateConnectionImage()
    {
        GameObject lineObject = new GameObject("CampaignConnection", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        lineObject.transform.SetParent(mapRoot, false);
        Image image = lineObject.GetComponent<Image>();
        image.sprite = null;
        image.color = connectionColor;
        return image;
    }

    void DrawNodes(List<MapNode> actNodes)
    {
        foreach (MapNode node in actNodes)
        {
            nodeButtonPrefab.gameObject.SetActive(true);
            Button button = Instantiate(nodeButtonPrefab, mapRoot);
            button.name = "Node_" + node.id;
            button.transition = Selectable.Transition.None;

            RectTransform rt = button.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = nodePositions[node.id];
            Sprite token = TokenFor(node.type);
            rt.sizeDelta = token != null ? new Vector2(tokenSize, tokenSize) : new Vector2(nodeWidth, nodeHeight);
            if (token != null)
            {
                Image tokenImage = button.targetGraphic as Image;
                if (tokenImage == null) tokenImage = button.GetComponent<Image>();
                if (tokenImage != null)
                {
                    tokenImage.sprite = token;
                    tokenImage.type = Image.Type.Simple;
                    tokenImage.preserveAspect = true;
                }
            }

            TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
            if (label)
            {
               
                label.text = NodeLabel(node);
                label.alignment = TextAlignmentOptions.Center;
                label.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
                label.fontSize = Mathf.Min(label.fontSize, 22f);
                if (token != null && !showLabelsWithTokens) label.gameObject.SetActive(false);
            }

            MapNode captured = node;
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => SelectNode(captured));
            nodeButtons[node.id] = button;
            spawned.Add(button.gameObject);
        }
    }

    void SelectNode(MapNode node)
    {
        if (node == null || !node.unlocked || node.visited) return;

        selected = node;
        if (nodeTitleText) nodeTitleText.text = $"ACT {node.act + 1}  /  {NodeLabel(node)}";
        if (nodeIcon) { nodeIcon.sprite = TokenFor(node.type); nodeIcon.enabled = nodeIcon.sprite != null; }
        if (nodeDescriptionText) nodeDescriptionText.text = Description(node);
        if (actionButtonText) actionButtonText.text = ActionLabel(node);
        if (actionButton) actionButton.interactable = true;
        if (statusText) statusText.text = "Destination selected. Confirm to continue.";
        RefreshNodeVisuals();
    }

    void RefreshNodeVisuals()
    {
        foreach (MapNode node in gm.Run.Map.Where(n => n.act == gm.Run.CurrentAct))
        {
            if (!nodeButtons.TryGetValue(node.id, out Button button) || button == null) continue;

            button.interactable = node.unlocked && !node.visited;
            bool hasToken = TokenFor(node.type) != null;
            bool isSelected = selected != null && selected.id == node.id;
            button.transform.localScale = Vector3.one * (hasToken && isSelected ? selectedScale : 1f);
            Image image = button.targetGraphic as Image;
            if (image == null) image = button.GetComponent<Image>();
            if (image != null)
            {
                if (node.visited) image.color = hasToken ? tokenVisited : visitedColor;
                else if (selected != null && selected.id == node.id) image.color = hasToken ? tokenSelected : selectedColor;
                else if (node.unlocked) image.color = hasToken ? tokenAvailable : availableColor;
                else image.color = hasToken ? tokenLocked : lockedColor;
            }

            TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
            if (label) label.color = node.unlocked || node.visited ? new Color(0.16f, 0.13f, 0.10f, 1f) : new Color(0.78f, 0.75f, 0.70f, 1f);
        }
    }

    void ConfirmNode()
    {
        if (selected == null || gm == null || gm.Run == null) return;

        if (gm.Run.RetryPending ||
            (gm.Run.PendingReward != null && gm.Run.PendingReward.Count > 0))
        {
            Route();
            return;
        }

        if (!gm.Run.SelectNode(selected.id)) return;

        if (selected.IsCombat)
        {
            gm.LoadScene("Battle");
            return;
        }

        ResolveNonCombatNode(selected);
    }

    void ResolveNonCombatNode(MapNode node)
    {
        if (choicePanel == null) { ResolveSimple(node); return; }
        switch (node.type)
        {
            case NodeType.Shop: ShowShop(); break;
            case NodeType.SnackBreak: ShowSnack(); break;
            default: ShowDispute(); break;
        }
    }

    // Finishes the selected node and redraws the map.
    void FinishNode(string title, string message) {
        gm.Run.CompleteCurrent();
        selected = null;
        if (statusText) statusText.text = message;
        RefreshHeader(); DrawMap();
        choicePanel.Show(title, message, new List<ChoiceOption> { new ChoiceOption("Continue", "", Route) });
    }

    // ---- Savestate ----
    void ShowRetry() {
        var run = gm.Run;
        choicePanel.Show("Table Wipe", "Destiny wins this round. Rewind?", new List<ChoiceOption> {
            new ChoiceOption($"Use a Savestate ({run.Savestates} left)",
                gm.SoloMode ? "Retry this node at full HP" : $"Retry at full HP, -{cfg.retryMoraleLoss} Morale",
                () => { RetryLogic.Retry(cfg, run, gm.Fate, gm.Party); gm.LoadScene("Battle"); }),
            new ChoiceOption("Give up the run", "", () => gm.LoadScene("MainMenu"))
        });
    }

    // ---- Loot ----
    void ShowReward() {
        var run = gm.Run;
        var options = new List<ChoiceOption>();
        foreach (var card in run.PendingReward) {
            var c = card;
            options.Add(new ChoiceOption(c.Title, c.description, () => { RewardLogic.Claim(c, run); RefreshHeader(); Route(); }));
        }
        options.Add(new ChoiceOption("Skip", $"+{cfg.skipRewardGold} gold", () => { RewardLogic.Skip(cfg, gm.Fate, run); RefreshHeader(); Route(); }));
        choicePanel.Show("Loot", "Pick a card for your deck.", options);
    }

    // ---- Shop ----
    void ShowShop() {
        var run = gm.Run; var fate = gm.Fate;
        if (run.Shop == null) run.Shop = ShopLogic.Generate(cfg, Rng.Get(RngStream.Events));
        var options = new List<ChoiceOption>();
        foreach (var offer in run.Shop.cards) {
            var o = offer;
            options.Add(new ChoiceOption(o.entry.card.Title,
                o.sold ? "Sold" : $"{o.entry.price} gold  -  {o.entry.card.description}",
                () => { Sfx.Play(ShopLogic.BuyCard(o, fate, run) ? SoundCue.ShopBuy : SoundCue.ShopDenied); RefreshHeader(); ShowShop(); },
                !o.sold && fate.Gold >= o.entry.price));
        }
        if (run.Shop.offersHeal) {
            // A party heals whoever is hurt the most (lowest share of max HP).
            HeroUnit patient = gm.Hero;
            foreach (var h in gm.Party.Heroes)
                if (!h.IsDead && (patient == null || patient.IsDead || (float)h.Hp / h.MaxHp < (float)patient.Hp / patient.MaxHp)) patient = h;
            var p = patient;
            options.Add(new ChoiceOption($"Heal {p.DisplayName} {cfg.healAmount}", $"{cfg.healPrice} gold",
                () => { ShopLogic.BuyHeal(cfg, fate, p); RefreshHeader(); ShowShop(); },
                fate.Gold >= cfg.healPrice && p.Hp < p.MaxHp));
        }
        if (run.Shop.offersLayLow)
            options.Add(new ChoiceOption($"Lay low (-{cfg.layLowSuspicion} Suspicion)", $"{cfg.layLowPrice} gold",
                () => { ShopLogic.BuyLayLow(cfg, fate); RefreshHeader(); ShowShop(); },
                fate.Gold >= cfg.layLowPrice && fate.Suspicion > 0));
        options.Add(new ChoiceOption("Leave the shop", "", () => FinishNode("Shop", "You leave the shop.")));
        choicePanel.Show("Shop", $"Gold: {fate.Gold}", options);
    }

    // ---- Snack Break ----
    void ShowSnack() {
        choicePanel.Show("Snack Break", "The table takes a break. Choose one.", new List<ChoiceOption> {
            new ChoiceOption($"Eat (+{gm.Config.snackHeal} HP{(gm.SoloMode ? "" : $", +{cfg.snackMorale} Morale")})", "",
                () => { NodeEventLogic.SnackEat(cfg, gm.Config.snackHeal, gm.Party, gm.Fate); FinishNode("Snack Break", gm.SoloMode ? "You feel better." : "You feel better, and the table is in higher spirits."); }),
            new ChoiceOption($"Lay low (-{cfg.snackSuspicion} Suspicion)", "",
                () => { NodeEventLogic.SnackLayLow(cfg, gm.Fate); FinishNode("Snack Break", "Nobody is watching you now."); })
        });
    }

    // ---- Rules Dispute ----
    void ShowDispute() {
        choicePanel.Show("Rules Dispute", "Destiny's referee questions your last move.", new List<ChoiceOption> {
            new ChoiceOption("Bluff the referee", $"Suspicion check. Win: +{cfg.bluffGold} gold. Lose: Fate +{cfg.bluffFailFate}",
                () => {
                    bool pass = NodeEventLogic.DisputeBluff(cfg, gm.Fate, gm.Hero);
                    FinishNode("Rules Dispute", pass ? $"The bluff works. +{cfg.bluffGold} gold." : "The referee isn't fooled.");
                }),
            new ChoiceOption("Concede", $"-{cfg.concedeGold} gold, Fate -{cfg.concedeFateDrop}",
                () => { NodeEventLogic.DisputeConcede(cfg, gm.Fate); FinishNode("Rules Dispute", "You let it go."); },
                gm.Fate.Gold >= cfg.concedeGold)
        });
    }

    // Old behaviour, used when no ChoicePanel is assigned.
    void ResolveSimple(MapNode node)
    {
        FateState fate = gm.Fate;
        switch (node.type)
        {
            case NodeType.Shop:
                const int healCost = 30;
                if (fate.Gold >= healCost)
                {
                    fate.Gold -= healCost;
                    gm.Hero.Heal(12);
                    if (statusText) statusText.text = "Purchased a field treatment. Restored 12 HP.";
                }
                else if (statusText) statusText.text = "Not enough Gold for treatment. The shop visit costs no Gold.";
                break;

            case NodeType.SnackBreak:
                gm.Hero.Heal(gm.Config.snackHeal);
                fate.AddSuspicion(-10);
                fate.AddMorale(10);
                if (statusText) statusText.text = $"Rested. Restored up to {gm.Config.snackHeal} HP and reduced Suspicion.";
                break;

            case NodeType.RulesDispute:
                fate.AddFate(-5);
                fate.Gold += 15;
                fate.AddSuspicion(5);
                if (statusText) statusText.text = "You found a loophole in the rules. +15 Gold, -5 Fate, +5 Suspicion.";
                break;
        }

        gm.Run.CompleteCurrent();
        selected = null;
        if (actionButton) actionButton.interactable = false;
        RefreshHeader();
        DrawMap();
    }

    void RefreshHeader()
    {
        if (gm == null || gm.Run == null) return;
        if (savestateText) savestateText.text = $"Savestates: {gm.Run.Savestates}";
        if (deckText) deckText.text = $"Deck: {gm.Run.Deck.Count} cards";
        if (actText) actText.text = $"ACT {gm.Run.CurrentAct + 1}";
        if (resourceText)
            resourceText.text = $"HP {gm.Hero.Hp}/{gm.Hero.MaxHp}    GOLD {gm.Fate.Gold}    FATE {gm.Fate.Fate}    SUSPICION {gm.Fate.Suspicion}";

        if (actionButton) actionButton.interactable = selected != null && selected.unlocked && !selected.visited;
        if (nodeTitleText) nodeTitleText.text = "SELECT A DESTINATION";
        if (nodeIcon) nodeIcon.enabled = false;
        if (nodeDescriptionText) nodeDescriptionText.text = "Choose one of the highlighted connected nodes to continue your journey.";
    }

    Sprite TokenFor(NodeType type)
    {
        switch (type)
        {
            case NodeType.Fight: return fightToken;
            case NodeType.Elite: return eliteToken;
            case NodeType.Shop: return shopToken;
            case NodeType.SnackBreak: return snackToken;
            case NodeType.RulesDispute: return eventToken;
            case NodeType.Boss: return bossToken;
            default: return null;
        }
    }

    void ClearMap()
    {
        foreach (GameObject go in spawned) if (go != null) Destroy(go);
        spawned.Clear();
        nodeButtons.Clear();
        nodePositions.Clear();
    }

    static string NodeLabel(MapNode node)
    {
        switch (node.type)
        {
            case NodeType.Fight: return "FIGHT";
            case NodeType.Elite: return "ELITE";
            case NodeType.Shop: return "SHOP";
            case NodeType.SnackBreak: return "REST";
            case NodeType.RulesDispute: return "EVENT";
            case NodeType.Boss: return "ACT BOSS";
            default: return node.type.ToString().ToUpperInvariant();
        }
    }

    string Description(MapNode node)
    {
        bool popup = choicePanel != null;
        switch (node.type)
        {
            case NodeType.Fight: return "A standard encounter. Victory grants Gold and unlocks the next connected destinations.";
            case NodeType.Elite: return "A dangerous opponent with better rewards. Prepare before entering.";
            case NodeType.Shop: return popup ? "Buy cards, heal, or lay low. Stock is fixed for this visit." : "Purchase a field treatment to restore 12 HP for 30 Gold.";
            case NodeType.SnackBreak: return popup ? "Eat to heal, or lay low to cut Suspicion." : "Recover HP, reduce Suspicion, and restore Morale.";
            case NodeType.RulesDispute: return popup ? "Bluff the referee for Gold, or concede and lower Fate." : "Challenge Destiny's rules for Gold at the cost of attracting attention.";
            case NodeType.Boss: return "Defeat this Act's boss to unlock the next Act.";
            default: return "Select this destination to continue.";
        }
    }

    string ActionLabel(MapNode node)
    {
        if (node.type == NodeType.Shop && choicePanel != null) return "ENTER SHOP";
        if (node.type == NodeType.Shop) return "BUY TREATMENT — 30 GOLD";
        if (node.type == NodeType.Boss) return "CHALLENGE THE BOSS";
        if (node.IsCombat) return "ENTER ENCOUNTER";
        return "RESOLVE NODE";
    }
}
