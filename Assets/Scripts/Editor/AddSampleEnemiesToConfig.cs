#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

// Paperboard God > Add Sample Enemies To GameConfig
// Adds the Enemy_* assets under Assets/Data/Enemies to GameConfig's fights / elites / bosses lists.
// Safe to run more than once: enemies already in a list are skipped. Bosses are added in act order.
public static class AddSampleEnemiesToConfig
{
    const string ConfigPath = "Assets/Resources/GameConfig.asset";
    const string Dir = "Assets/Data/Enemies/";

    static readonly string[] Fights =
        { "PaperRat", "CardboardKnight", "InkBlot", "ScissorSprite", "LoadedDieGoblin", "FoldedCrane" };
    static readonly string[] Elites = { "StaplerGolem", "CardSharp", "WaxSealWarden" };
    static readonly string[] Bosses = { "TableKeeper", "PaperDragon", "PaperboardGod" };   // act 1, 2, 3

    [MenuItem("Paperboard God/Add Sample Enemies To GameConfig")]
    static void Run()
    {
        var cfg = AssetDatabase.LoadAssetAtPath<GameConfig>(ConfigPath);
        if (cfg == null)
        {
            Debug.LogError("GameConfig not found at " + ConfigPath);
            return;
        }

        int added = AddAll(cfg.fights, Fights) + AddAll(cfg.elites, Elites) + AddAll(cfg.bosses, Bosses);
        EditorUtility.SetDirty(cfg);
        AssetDatabase.SaveAssets();
        Debug.Log("Added " + added + " enemies to GameConfig.");
    }

    static int AddAll(System.Collections.Generic.List<EnemyData> list, string[] names)
    {
        int added = 0;
        foreach (var n in names)
        {
            var e = AssetDatabase.LoadAssetAtPath<EnemyData>(Dir + "Enemy_" + n + ".asset");
            if (e == null)
            {
                Debug.LogWarning("Missing enemy asset: Enemy_" + n);
                continue;
            }

            if (list.Contains(e))
                continue;

            list.Add(e);
            added++;
        }
        return added;
    }
}
#endif
