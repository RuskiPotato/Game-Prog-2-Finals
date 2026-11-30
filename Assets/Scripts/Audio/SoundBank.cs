using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class SoundEntry
{
    public SoundCue cue;
    public AudioClip[] clips;                              // one is picked at random each time
    [Range(0f, 1f)] public float volume = 1f;
    public Vector2 pitch = new Vector2(0.95f, 1.05f);      // random pitch between x and y (1,1 = none)
    [Min(0f)] public float cooldown = 0.05f;               // seconds before this cue may play again (stops rapid repeats stacking)
}

[Serializable]
public class MusicEntry
{
    public MusicCue cue;
    public AudioClip clip;
    [Range(0f, 1f)] public float volume = 0.8f;
    public bool loop = true;
}

// The single asset that maps cues to clips. Put it at Assets/Resources/SoundBank.asset (the editor menu does this).
[CreateAssetMenu(menuName = "Paperboard God/Sound Bank", fileName = "SoundBank")]
public class SoundBank : ScriptableObject
{
    public List<SoundEntry> sounds = new List<SoundEntry>();
    public List<MusicEntry> music = new List<MusicEntry>();

    Dictionary<SoundCue, SoundEntry> soundLookup;
    Dictionary<MusicCue, MusicEntry> musicLookup;

    int soundCount = -1, musicCount = -1;
    void OnEnable() { soundLookup = null; musicLookup = null; }

    public bool TryGet(SoundCue cue, out SoundEntry entry)
    {
        if (soundLookup == null || soundCount != sounds.Count)
        {
            soundCount = sounds.Count;
            soundLookup = new Dictionary<SoundCue, SoundEntry>();
            foreach (var s in sounds) if (s != null) soundLookup[s.cue] = s;
        }
        return soundLookup.TryGetValue(cue, out entry);
    }

    public bool TryGet(MusicCue cue, out MusicEntry entry)
    {
        if (musicLookup == null || musicCount != music.Count)
        {
            musicCount = music.Count;
            musicLookup = new Dictionary<MusicCue, MusicEntry>();
            foreach (var m in music) if (m != null) musicLookup[m.cue] = m;
        }
        return musicLookup.TryGetValue(cue, out entry);
    }
}
