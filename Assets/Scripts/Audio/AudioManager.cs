using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

// Plays every sound and music track. Self-bootstraps (like GameManager) and survives scene loads.
// Volumes are saved in PlayerPrefs, so the pause menu's sliders persist between runs.
public class AudioManager : Singleton<AudioManager>
{
    const string KeyMaster = "audio.master", KeyMusic = "audio.music", KeySfx = "audio.sfx";
    const int SfxVoices = 12;

    public SoundBank Bank { get; private set; }

    AudioSource[] voices;
    int nextVoice;
    AudioSource musicA, musicB, musicLive;
    MusicCue currentMusic = MusicCue.None;
    MusicEntry currentEntry;                                  // the track of the cue that is playing (one pick from the pool)
    readonly System.Collections.Generic.Dictionary<MusicCue, AudioClip> lastClip = new System.Collections.Generic.Dictionary<MusicCue, AudioClip>();
    float duck = 1f;
    readonly Dictionary<SoundCue, float> lastPlayed = new Dictionary<SoundCue, float>();
    bool warnedNoBank;
    readonly HashSet<SoundCue> warned = new HashSet<SoundCue>();

    float master = 1f, musicVol = 0.8f, sfxVol = 1f;
    public float MasterVolume { get { return master; } set { master = Mathf.Clamp01(value); AudioListener.volume = master; Save(KeyMaster, master); } }
    public float MusicVolume { get { return musicVol; } set { musicVol = Mathf.Clamp01(value); Save(KeyMusic, musicVol); ApplyMusicVolume(0f); } }
    public float SfxVolume { get { return sfxVol; } set { sfxVol = Mathf.Clamp01(value); Save(KeySfx, sfxVol); } }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Bootstrap()
    {
        if (Instance != null) return;
        new GameObject("AudioManager").AddComponent<AudioManager>();
    }

    protected override void OnSingletonAwake()
    {
        Bank = Resources.Load<SoundBank>("SoundBank");

        master = PlayerPrefs.GetFloat(KeyMaster, 1f);
        musicVol = PlayerPrefs.GetFloat(KeyMusic, 0.8f);
        sfxVol = PlayerPrefs.GetFloat(KeySfx, 1f);
        AudioListener.volume = master;

        voices = new AudioSource[SfxVoices];
        for (int i = 0; i < SfxVoices; i++) voices[i] = NewSource("Sfx " + i, false);
        musicA = NewSource("Music A", true);
        musicB = NewSource("Music B", true);
        musicLive = musicA;

    }

    // Runs on the first frame, when the scene's objects (and its AudioListener) exist.
    void Start() { Report(); }

    // One summary line in the Console at startup so a silent game can be diagnosed in seconds.
    void Report()
    {
        if (Bank == null)
        {
            Debug.LogWarning("AudioManager: NO SoundBank found. It must be at Assets/Resources/SoundBank.asset (menu: Paperboard God > Audio > Create or Update Sound Bank).");
            return;
        }

        int withClips = 0, silentVolume = 0, music = 0;
        foreach (var e in Bank.sounds)
        {
            if (e == null || e.clips == null) continue;
            bool any = false;
            foreach (var c in e.clips) if (c != null) any = true;
            if (!any) continue;
            withClips++;
            if (e.volume <= 0.001f) silentVolume++;
        }
        foreach (var m in Bank.music) if (m != null && m.clip != null) music++;

        Debug.Log($"AudioManager: bank '{Bank.name}' loaded. {withClips} sound cues have clips ({silentVolume} with Volume 0), {music} music tracks. " +
                  $"Master {master:0.00}, Music {musicVol:0.00}, SFX {sfxVol:0.00}.");
        if (master <= 0.001f || sfxVol <= 0.001f)
            Debug.LogWarning("AudioManager: a saved volume is 0 (PlayerPrefs). Open the pause menu and raise the sliders, or delete the keys audio.master / audio.music / audio.sfx.");
    }

    AudioSource NewSource(string name, bool loop)
    {
        var go = new GameObject(name);
        go.transform.SetParent(transform, false);
        var s = go.AddComponent<AudioSource>();
        s.playOnAwake = false;
        s.loop = loop;
        s.spatialBlend = 0f;
        return s;
    }

    static void Save(string key, float v) { PlayerPrefs.SetFloat(key, v); }

    // ---------------- Sound effects ----------------
    public void Play(SoundCue cue)
    {
        if (!HasBank()) return;
        SoundEntry e;
        if (!Bank.TryGet(cue, out e) || e.clips == null || e.clips.Length == 0) return;

        float now = Time.unscaledTime;
        float last;
        if (lastPlayed.TryGetValue(cue, out last) && now - last < e.cooldown) return;
        lastPlayed[cue] = now;

        var clip = e.clips[Random.Range(0, e.clips.Length)];
        if (clip == null) return;
        if (e.volume <= 0.001f && warned.Add(cue)) Debug.LogWarning($"AudioManager: cue {cue} has Volume 0 in the SoundBank.");

        var src = voices[nextVoice];
        nextVoice = (nextVoice + 1) % voices.Length;
        float lo = Mathf.Min(e.pitch.x, e.pitch.y), hi = Mathf.Max(e.pitch.x, e.pitch.y);
        src.pitch = hi <= 0.01f ? 1f : Random.Range(Mathf.Max(0.1f, lo), Mathf.Max(0.1f, hi));   // a 0 pitch would be silent
        src.PlayOneShot(clip, e.volume * sfxVol);
    }

    // Plays a clip directly (volume scaled by the SFX slider). Used for per-button clip overrides.
    public void PlayClip(AudioClip clip, float volume = 1f)
    {
        if (clip == null) return;
        var src = voices[nextVoice];
        nextVoice = (nextVoice + 1) % voices.Length;
        src.pitch = 1f;
        src.PlayOneShot(clip, volume * sfxVol);
    }

    bool HasBank()
    {
        if (Bank != null) return true;
        if (!warnedNoBank)
        {
            warnedNoBank = true;
            Debug.LogWarning("AudioManager: no SoundBank found. Run Paperboard God > Audio > Create / Update Sound Bank (creates Assets/Resources/SoundBank.asset).");
        }
        return false;
    }

    // ---------------- Music ----------------
    public void PlayMusic(MusicCue cue, float fade = 0.8f)
    {
        if (cue == currentMusic && (cue == MusicCue.None || musicLive.isPlaying)) return;
        currentMusic = cue;
        currentEntry = null;

        var outgoing = musicLive;
        musicLive = musicLive == musicA ? musicB : musicA;

        outgoing.DOKill();
        outgoing.DOFade(0f, fade).SetUpdate(true).OnComplete(() => { if (outgoing != musicLive) outgoing.Stop(); });

        if (cue == MusicCue.None) return;
        if (!HasBank()) return;

        MusicEntry e;
        AudioClip last; lastClip.TryGetValue(cue, out last);
        if (!Bank.TryGetRandom(cue, last, out e))
        {
            Debug.LogWarning($"AudioManager: music cue {cue} has no clip in the SoundBank (Music list), so nothing plays.");
            return;
        }
        if (e.volume * musicVol * master <= 0.001f)
            Debug.LogWarning($"AudioManager: music {cue} is inaudible: track Volume {e.volume:0.00} x Music {musicVol:0.00} x Master {master:0.00}.");

        currentEntry = e;
        lastClip[cue] = e.clip;
        Debug.Log($"AudioManager: playing music {cue} ({e.clip.name}).");
        musicLive.DOKill();
        musicLive.clip = e.clip;
        musicLive.loop = e.loop;
        musicLive.volume = 0f;
        musicLive.Play();
        musicLive.DOFade(TargetMusicVolume(e), fade).SetUpdate(true);
    }

    public void StopMusic(float fade = 0.5f) => PlayMusic(MusicCue.None, fade);

    // Lower the music while the pause menu is open.
    public void Duck(bool on, float duration = 0.25f)
    {
        duck = on ? 0.35f : 1f;
        ApplyMusicVolume(duration);
    }

    float TargetMusicVolume(MusicEntry e) => e.volume * musicVol * duck;

    void ApplyMusicVolume(float duration)
    {
        MusicEntry e;
        e = currentEntry;
        if (currentMusic == MusicCue.None || e == null || musicLive == null) return;
        musicLive.DOKill();
        if (duration <= 0f) musicLive.volume = TargetMusicVolume(e);
        else musicLive.DOFade(TargetMusicVolume(e), duration).SetUpdate(true);
    }
}

// One-line, null-safe entry point so game code never needs to check for the manager.
public static class Sfx
{
    public static void Play(SoundCue cue)
    {
        if (AudioManager.Instance != null) AudioManager.Instance.Play(cue);
    }
}
