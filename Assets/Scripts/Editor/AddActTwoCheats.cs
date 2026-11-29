#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

// Paperboard God > Add Act 2 Cheats To Registry
// Creates Read Your Fate, Gaslight, Bribery, Flashback and Reset Encounter (with their default numbers)
// and adds them to GameConfig's CheatRegistry. Safe to run again: a cheat that is already in the registry is skipped.
public static class AddActTwoCheats
{
    const string ConfigPath = "Assets/Resources/GameConfig.asset";
    const string Dir = "Assets/Data/Cheats";

    [MenuItem("Paperboard God/Add Act 2 Cheats To Registry")]
    static void Run()
    {
        var cfg = AssetDatabase.LoadAssetAtPath<GameConfig>(ConfigPath);
        if (cfg == null || cfg.cheats == null)
        {
            Debug.LogError("GameConfig (Assets/Resources/GameConfig.asset) or its Cheats registry slot is missing.");
            return;
        }

        if (!AssetDatabase.IsValidFolder("Assets/Data")) AssetDatabase.CreateFolder("Assets", "Data");
        if (!AssetDatabase.IsValidFolder(Dir)) AssetDatabase.CreateFolder("Assets/Data", "Cheats");

        int added = 0;
        added += Add<ReadYourFateCheat>(cfg, "ReadYourFate", c => c.ApplyDefaults());
        added += Add<GaslightCheat>(cfg, "Gaslight", c => c.ApplyDefaults());
        added += Add<BriberyCheat>(cfg, "Bribery", c => c.ApplyDefaults());
        added += Add<FlashbackCheat>(cfg, "Flashback", c => c.ApplyDefaults());
        added += Add<ResetEncounterCheat>(cfg, "ResetEncounter", c => c.ApplyDefaults());

        EditorUtility.SetDirty(cfg.cheats);
        AssetDatabase.SaveAssets();
        Debug.Log($"Act 2 cheats: added {added}. Registry now holds {cfg.cheats.cheats.Count} cheats.");
    }

    static int Add<T>(GameConfig cfg, string fileName, System.Action<T> defaults) where T : CheatData
    {
        foreach (var existing in cfg.cheats.cheats)
            if (existing is T) return 0;

        var asset = ScriptableObject.CreateInstance<T>();
        defaults(asset);
        AssetDatabase.CreateAsset(asset, Path.Combine(Dir, fileName + ".asset").Replace('\\', '/'));
        cfg.cheats.cheats.Add(asset);
        return 1;
    }
}
#endif
