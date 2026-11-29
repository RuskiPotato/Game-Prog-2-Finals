#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

// Paperboard God > Assign Campaign Config
// Puts Assets/Data/CampaignConfig.asset into GameConfig > Campaign so the loot pool and shop stock are used.
public static class AssignCampaignConfig
{
    const string GameConfigPath = "Assets/Resources/GameConfig.asset";
    const string CampaignPath = "Assets/Data/CampaignConfig.asset";

    [MenuItem("Paperboard God/Assign Campaign Config")]
    static void Run()
    {
        var game = AssetDatabase.LoadAssetAtPath<GameConfig>(GameConfigPath);
        var campaign = AssetDatabase.LoadAssetAtPath<CampaignConfig>(CampaignPath);
        if (game == null) { Debug.LogError("GameConfig not found at " + GameConfigPath); return; }
        if (campaign == null) { Debug.LogError("CampaignConfig not found at " + CampaignPath); return; }

        game.campaign = campaign;
        EditorUtility.SetDirty(game);
        AssetDatabase.SaveAssets();
        Debug.Log("GameConfig.campaign now points at " + CampaignPath + " (" + campaign.lootPool.Count + " loot cards, " + campaign.shopStock.Count + " shop entries).");
    }
}
#endif
