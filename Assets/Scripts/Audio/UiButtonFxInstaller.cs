using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// Gives every Button in every scene its click/hover sound, including buttons spawned later (choices, class buttons, shop items).
// It rescans once a second; buttons that already have a UiButtonFx (or are cards) are left alone.
public class UiButtonFxInstaller : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        if (FindFirstObjectByType<UiButtonFxInstaller>() != null) return;
        var go = new GameObject("UiButtonFxInstaller");
        DontDestroyOnLoad(go);
        go.AddComponent<UiButtonFxInstaller>();
    }

    IEnumerator Start()
    {
        var wait = new WaitForSecondsRealtime(1f);
        while (true)
        {
            Scan();
            yield return wait;
        }
    }

    static void Scan()
    {
        foreach (var b in FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (b.GetComponent<UiButtonFx>() != null) continue;
            if (b.GetComponent<CardView>() != null) continue;      // cards have their own tweens and sounds
            var fx = b.gameObject.AddComponent<UiButtonFx>();
            fx.hoverScale = 1f;
        }
    }
}
