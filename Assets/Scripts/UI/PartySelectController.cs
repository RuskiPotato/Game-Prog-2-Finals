using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Pick 1-4 classes, then start the run. Put this on an object in the MainMenu (or its own PartySelect scene).
// Every class in GameConfig > Classes gets a button; click to add or remove it. One class = solo play.
public class PartySelectController : MonoBehaviour {
    [Header("Class list")]
    public RectTransform classListRoot;      // Vertical or Grid Layout Group
    public Button classButtonPrefab;         // Button with a TMP_Text child
    public Color pickedColor = new Color(1f, 0.83f, 0.35f, 1f);
    public Color normalColor = Color.white;

    [Header("Party slots (optional): up to 4 Images that show the picked heroes; click a filled slot to remove it")]
    public Image[] slotImages;
    public Sprite emptySlotSprite;
    public Color emptySlotColor = new Color(1f, 1f, 1f, 0.35f);

    [Header("Readout")]
    public TMP_Text partyText;               // "Party (2/4): Rogue, Mage"
    public TMP_Text descriptionText;         // description of the last class you hovered/clicked
    public Button startButton;
    public Button clearButton;               // optional

    [Header("Flow")]
    public string nextScene = "Battle";      // the prologue fight, like the New Game button did before
    [Range(1, PartyState.MaxSize)] public int maxSize = PartyState.MaxSize;

    readonly List<ClassData> picked = new List<ClassData>();
    readonly Dictionary<ClassData, Image> buttonImages = new Dictionary<ClassData, Image>();
    GameManager gm;

    void Start() {
        gm = GameManager.Instance;
        if (gm == null || gm.Config == null || gm.Config.classes == null) {
            Debug.LogError("PartySelect: GameManager or GameConfig > Classes is missing.", this);
            enabled = false;
            return;
        }
        if (classListRoot == null || classButtonPrefab == null) {
            Debug.LogError("PartySelect: assign Class List Root and Class Button Prefab.", this);
            enabled = false;
            return;
        }

        foreach (var c in gm.Config.classes.classes) {
            if (c == null) continue;
            var cls = c;
            var b = Instantiate(classButtonPrefab, classListRoot);
            var label = b.GetComponentInChildren<TMP_Text>(true);
            if (label != null) label.text = cls.displayName;
            var img = b.GetComponent<Image>();
            if (img != null) buttonImages[cls] = img;
            // Optional: a child named "Portrait" with an Image shows the class art on its button.
            var art = b.transform.Find("Portrait");
            var artImage = art != null ? art.GetComponent<Image>() : null;
            if (artImage != null && cls.portrait != null) { artImage.sprite = cls.portrait; artImage.enabled = true; }
            b.onClick.AddListener(() => Toggle(cls));
        }

        if (slotImages != null)
            for (int i = 0; i < slotImages.Length; i++) {
                int slot = i;
                var slotButton = slotImages[i] != null ? slotImages[i].GetComponent<Button>() : null;
                if (slotButton != null) slotButton.onClick.AddListener(() => { if (slot < picked.Count) { picked.RemoveAt(slot); Refresh(); } });
            }

        if (startButton != null) startButton.onClick.AddListener(StartRun);
        if (clearButton != null) clearButton.onClick.AddListener(() => { picked.Clear(); Refresh(); });

        // Start from the config's default party, so the screen is never empty.
        if (gm.Config.startingParty != null)
            foreach (var c in gm.Config.startingParty) if (c != null && picked.Count < maxSize && !picked.Contains(c)) picked.Add(c);
        if (picked.Count == 0 && gm.Config.classes.Default != null) picked.Add(gm.Config.classes.Default);
        Refresh();
    }

    void Toggle(ClassData cls) {
        if (descriptionText != null) descriptionText.text = cls.description;
        if (picked.Contains(cls)) picked.Remove(cls);
        else if (picked.Count < maxSize) picked.Add(cls);
        Refresh();
    }

    void Refresh() {
        foreach (var pair in buttonImages)
            if (pair.Value != null) pair.Value.color = picked.Contains(pair.Key) ? pickedColor : normalColor;

        if (partyText != null) {
            var names = new List<string>();
            foreach (var c in picked) names.Add(c.displayName);
            partyText.text = $"Party ({picked.Count}/{maxSize}): " + (picked.Count > 0 ? string.Join(", ", names) : "none");
        }
        if (startButton != null) startButton.interactable = picked.Count > 0;

        if (slotImages != null)
            for (int i = 0; i < slotImages.Length; i++) {
                var slotImage = slotImages[i];
                if (slotImage == null) continue;
                bool filled = i < picked.Count && picked[i].portrait != null;
                slotImage.gameObject.SetActive(i < maxSize);
                slotImage.sprite = filled ? picked[i].portrait : emptySlotSprite;
                slotImage.color = filled ? Color.white : emptySlotColor;
            }
    }

    void StartRun() {
        if (picked.Count == 0) return;
        // One hero is solo play (Morale off); two or more is a party.
        gm.NewRun(0, picked.Count == 1, true, new List<ClassData>(picked));
        gm.LoadScene(nextScene);
    }
}
