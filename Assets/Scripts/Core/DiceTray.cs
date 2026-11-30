using System.Collections;
using UnityEngine;

// A row of dice. The first die is the hero's base die, later dice are Malice dice,
// and the optional Fortune Die is displayed separately with its own style.
public class DiceTray : MonoBehaviour {
    public Dice diePrefab;
    public int maxDice = 6;
    public bool extrasAreMalice = true;
    Dice[] dice;
    Vector3[] baseScales;
    int lastKept = -1;

    void Awake() {
        // Fate can produce Malice dice plus the Fortune Die; Focused Roll can add more, and the tray grows on demand.
        maxDice = Mathf.Max(maxDice, 6);
        EnsureCapacity(maxDice);
    }

    void EnsureCapacity(int required) {
        required = Mathf.Max(1, required);
        int current = dice == null ? 0 : dice.Length;
        if (required <= current) return;
        System.Array.Resize(ref dice, required);
        System.Array.Resize(ref baseScales, required);
        for (int i = current; i < required; i++) {
            dice[i] = Instantiate(diePrefab, transform);
            baseScales[i] = dice[i].transform.localScale;
            dice[i].Hide();
        }
    }

    // Everything from fortuneIndex on is a bonus die (Fortune Die, Focused Roll dice).
    static bool IsBonus(int i, int fortuneIndex) => fortuneIndex >= 0 && i >= fortuneIndex;

    bool IsMalice(int i, int fortuneIndex = -1) =>
        extrasAreMalice && i >= 1 && !IsBonus(i, fortuneIndex);

    // Random Stream
    public IEnumerator Tumble(
        int count,
        float seconds = 0.6f,
        float step = 0.06f,
        int fortuneIndex = -1) {
        EnsureCapacity(count);
        Sfx.Play(SoundCue.DiceTumble);
        for (float t = 0; t < seconds; t += step) {
            for (int i = 0; i < dice.Length; i++) {
                if (i < count) {
                    bool isFortune = IsBonus(i, fortuneIndex);
                    dice[i].Show(
                        Random.Range(1, 21),
                        false,
                        IsMalice(i, fortuneIndex),
                        isFortune
                    );
                    float pulse = 1f + Mathf.Sin((t / seconds) * Mathf.PI * 8f + i * 0.7f) * 0.10f;
                    dice[i].transform.localScale = baseScales[i] * pulse;
                } else dice[i].Hide();
            }
            yield return new WaitForSeconds(step);
        }
    }

    public void ShowRoll(RollResult r) {
        Sfx.Play(SoundCue.DiceSettle);
        EnsureCapacity(r.Dice == null ? 0 : r.Dice.Length);
        for (int i = 0; i < dice.Length; i++) {
            if (i < r.Dice.Length) {
                if (i == 0) lastKept = r.KeptIndex;
                bool kept = i == r.KeptIndex;
                bool isFortune = IsBonus(i, r.FortuneIndex);
                dice[i].Show(r.Dice[i], kept, IsMalice(i, r.FortuneIndex), isFortune);
                dice[i].transform.localScale = baseScales[i] * (kept ? 1.18f : 0.82f);
            } else dice[i].Hide();
        }
    }

    // Show fixed values (used for the enemy's clash dice). keptIndex gets the highlight colour.
    public void ShowValues(int[] values, int keptIndex) {
        Sfx.Play(SoundCue.DiceSettle);
        EnsureCapacity(values == null ? 0 : values.Length);
        for (int i = 0; i < dice.Length; i++) {
            if (i < values.Length) {
                if (i == 0) lastKept = keptIndex;
                bool kept = i == keptIndex;
                dice[i].Show(values[i], kept, IsMalice(i));
                dice[i].transform.localScale = baseScales[i] * (kept ? 1.18f : 0.82f);
            } else dice[i].Hide();
        }
    }

    // The attack modifier lands on the kept die itself: its face becomes the final power.
    public bool ShowPower(int die, int mod, int total) {
        if (dice == null || lastKept < 0 || lastKept >= dice.Length || !dice[lastKept].gameObject.activeSelf) return false;
        dice[lastKept].ShowPower(die, mod, total);
        return true;
    }

    public void Clear() {
        lastKept = -1;
        if (dice == null) return;
        for (int i = 0; i < dice.Length; i++) {
            dice[i].Hide();
            dice[i].transform.localScale = baseScales[i];
        }
    }
}
