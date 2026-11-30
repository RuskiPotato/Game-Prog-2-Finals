#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEngine;

// Paperboard God > Audio > Create / Update Sound Bank
// Creates Assets/Resources/SoundBank.asset with an empty entry for every SoundCue and MusicCue. Safe to run again after adding new cues.
public static class CreateSoundBank
{
    const string Path_ = "Assets/Resources/SoundBank.asset";

    [MenuItem("Paperboard God/Audio/Create or Update Sound Bank")]
    public static void Run()
    {
        if (!Directory.Exists("Assets/Resources")) AssetDatabase.CreateFolder("Assets", "Resources");

        var bank = AssetDatabase.LoadAssetAtPath<SoundBank>(Path_);
        if (bank == null)
        {
            bank = ScriptableObject.CreateInstance<SoundBank>();
            AssetDatabase.CreateAsset(bank, Path_);
        }

        int added = 0;
        foreach (SoundCue cue in Enum.GetValues(typeof(SoundCue)))
            if (!bank.sounds.Exists(s => s != null && s.cue == cue))
            {
                var e = new SoundEntry { cue = cue };
                if (cue == SoundCue.UiHover || cue == SoundCue.DiceTumble) e.volume = 0.6f;
                if (cue == SoundCue.DiceTumble || cue == SoundCue.CardDraw || cue == SoundCue.UiHover) e.cooldown = 0.12f;
                bank.sounds.Add(e); added++;
            }

        foreach (MusicCue cue in Enum.GetValues(typeof(MusicCue)))
            if (cue != MusicCue.None && !bank.music.Exists(m => m != null && m.cue == cue))
            { bank.music.Add(new MusicEntry { cue = cue }); added++; }

        EditorUtility.SetDirty(bank);
        AssetDatabase.SaveAssets();
        Selection.activeObject = bank;
        EditorGUIUtility.PingObject(bank);
        Debug.Log($"Sound Bank ready at {Path_} ({added} new entries). Drag clips onto the entries.");
    }
}
#endif
