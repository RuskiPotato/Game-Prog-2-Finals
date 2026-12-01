using UnityEngine;

// Put one in each scene (any object). It starts that scene's music with a crossfade.
// In the Battle scene tick Use Boss Cue: it switches to the Boss track on boss nodes.
public class SceneMusic : MonoBehaviour
{
    public MusicCue cue = MusicCue.Battle;
    public bool useBossCue;
    public MusicCue bossCue = MusicCue.Boss;
    public float fade = 0.8f;

    // Waits one frame so the Battle scene has chosen its enemy (see EnemyMusic).
    System.Collections.IEnumerator Start()
    {
        if (AudioManager.Instance == null)
        {
            Debug.LogWarning("SceneMusic: no AudioManager yet, so no music.", this);
            yield break;
        }

        yield return null;

        var chosen = cue;
        var gm = GameManager.Instance;
        if (useBossCue && gm != null && gm.Run != null && gm.Run.Current != null && gm.Run.Current.type == NodeType.Boss)
            chosen = bossCue;

        if (useBossCue && EnemyMusic.Override != MusicCue.None)          // Battle scene only (Use Boss Cue ticked): an enemy's own theme wins
            chosen = EnemyMusic.Override;

        AudioManager.Instance.PlayMusic(chosen, fade);
    }
}
