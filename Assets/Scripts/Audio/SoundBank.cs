using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class SoundEntry
{
    public SoundCue cue;
    public AudioClip[] clips;                              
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

    // Several entries tagged with the same cue are a pool: each call picks one at random, avoiding an immediate repeat
    // of `avoid` (the clip that played last) when there is another choice. Entries without a clip are ignored.
    public bool TryGetRandom(MusicCue cue, AudioClip avoid, out MusicEntry entry)
    {
        entry = null;
        int count = 0;
        foreach (var m in music) if (m != null && m.cue == cue && m.clip != null && m.clip != avoid) count++;
        if (count == 0)
            foreach (var m in music) if (m != null && m.cue == cue && m.clip != null) count++;      // only the one we just played
        if (count == 0) return false;

        int pick = UnityEngine.Random.Range(0, count);
        bool skipAvoid = false;
        foreach (var m in music) if (m != null && m.cue == cue && m.clip != null && m.clip != avoid) { skipAvoid = true; break; }

        foreach (var m in music)
        {
            if (m == null || m.cue != cue || m.clip == null) continue;
            if (skipAvoid && m.clip == avoid) continue;
            if (pick-- == 0) { entry = m; return true; }
        }
        return false;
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
