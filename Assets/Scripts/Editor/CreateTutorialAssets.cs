#if UNITY_EDITOR
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

// Paperboard God > Tutorial > ...
//   Create Style Asset        -> Assets/Resources/TutorialStyle.asset (colours, timing, optional frame/arrow sprites)
//   Create Starter Card Prefab -> Assets/Resources/TutorialPopup.prefab (the built-in card as a prefab you can reskin)
// Both are only created if they do not exist yet, so running them again never overwrites your work.
public static class CreateTutorialAssets
{
    const string Folder = "Assets/Resources";

    [MenuItem("Paperboard God/Tutorial/Create Style Asset")]
    static void CreateStyle()
    {
        EnsureFolder();
        string path = Folder + "/TutorialStyle.asset";
        var existing = AssetDatabase.LoadAssetAtPath<TutorialStyle>(path);
        if (existing == null)
        {
            existing = ScriptableObject.CreateInstance<TutorialStyle>();
            AssetDatabase.CreateAsset(existing, path);
            AssetDatabase.SaveAssets();
            Debug.Log("Tutorial: created " + path);
        }
        Selection.activeObject = existing;
        EditorGUIUtility.PingObject(existing);
    }

    [MenuItem("Paperboard God/Tutorial/Create Starter Card Prefab")]
    static void CreateCardPrefab()
    {
        EnsureFolder();
        string path = Folder + "/TutorialPopup.prefab";
        var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (existing != null)
        {
            Selection.activeObject = existing;
            Debug.Log("Tutorial: " + path + " already exists, left as it is.");
            return;
        }

        var font = TMP_Settings.defaultFontAsset;
        var accent = new Color(1f, 0.82f, 0.25f, 1f);

        var root = new GameObject("TutorialPopup", typeof(RectTransform), typeof(Image), typeof(Outline), typeof(TutorialPopupSkin));
        var rt = (RectTransform)root.transform;
        rt.sizeDelta = new Vector2(820, 420);
        root.GetComponent<Image>().color = new Color(0.16f, 0.12f, 0.22f, 0.98f);
        var outline = root.GetComponent<Outline>();
        outline.effectColor = accent;
        outline.effectDistance = new Vector2(3, -3);

        var title = Text("Title", rt, 44, accent, TextAlignmentOptions.Center, font);
        title.fontStyle = FontStyles.Bold;
        Place(title.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -30), new Vector2(-60, 70));

        var body = Text("Body", rt, 30, Color.white, TextAlignmentOptions.TopLeft, font);
        Place(body.rectTransform, new Vector2(0, 0), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -110), new Vector2(-90, -220));

        var counter = Text("Counter", rt, 24, new Color(1f, 1f, 1f, 0.6f), TextAlignmentOptions.BottomLeft, font);
        Place(counter.rectTransform, Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(40, 30), new Vector2(160, 40));

        var next = Btn("Next", rt, new Vector2(1, 0), new Vector2(-40, 30), new Vector2(190, 60), new Color(0.55f, 0.2f, 0.2f, 1f), "Next", 30, font, out TMP_Text nextLabel);
        var skip = Btn("Skip", rt, new Vector2(0.5f, 0), new Vector2(0, 30), new Vector2(150, 50), new Color(0.3f, 0.3f, 0.34f, 1f), "Skip", 24, font, out TMP_Text skipLabel);

        var skin = root.GetComponent<TutorialPopupSkin>();
        skin.card = rt;
        skin.title = title;
        skin.body = body;
        skin.counter = counter;
        skin.next = next;
        skin.nextLabel = nextLabel;
        skin.skip = skip;

        var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        AssetDatabase.SaveAssets();
        Selection.activeObject = prefab;
        EditorGUIUtility.PingObject(prefab);
        Debug.Log("Tutorial: created " + path + ". Open it and restyle it however you like; keep the slots on TutorialPopupSkin assigned.");
    }

    static void EnsureFolder()
    {
        if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets", "Resources");
    }

    static TextMeshProUGUI Text(string name, RectTransform parent, float size, Color color, TextAlignmentOptions align, TMP_FontAsset font)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        var t = go.GetComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        t.raycastTarget = false;
        return t;
    }

    static void Place(RectTransform rt, Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 pos, Vector2 sizeDelta)
    {
        rt.anchorMin = aMin; rt.anchorMax = aMax; rt.pivot = pivot;
        rt.anchoredPosition = pos; rt.sizeDelta = sizeDelta;
    }

    static Button Btn(string name, RectTransform parent, Vector2 anchor, Vector2 pos, Vector2 size, Color color, string label, float fontSize, TMP_FontAsset font, out TMP_Text labelText)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.color = color;
        go.GetComponent<Button>().targetGraphic = img;
        Place((RectTransform)go.transform, anchor, anchor, new Vector2(anchor.x, 0), pos, size);

        var t = Text("Label", (RectTransform)go.transform, fontSize, Color.white, TextAlignmentOptions.Center, font);
        t.text = label;
        t.rectTransform.anchorMin = Vector2.zero; t.rectTransform.anchorMax = Vector2.one;
        t.rectTransform.offsetMin = t.rectTransform.offsetMax = Vector2.zero;
        labelText = t;
        return go.GetComponent<Button>();
    }
}
#endif
