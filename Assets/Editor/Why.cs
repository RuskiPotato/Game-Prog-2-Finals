using UnityEditor;
using UnityEngine.Rendering.Universal;

public static class URPFix
{
    [MenuItem("Tools/Force Save URP Assets")]
    static void ForceSave()
    {
        foreach (var guid in AssetDatabase.FindAssets("t:UniversalRenderPipelineAsset"))
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path);
            EditorUtility.SetDirty(asset);
            UnityEngine.Debug.Log("Saved " + path);
        }
        AssetDatabase.SaveAssets();
    }
}