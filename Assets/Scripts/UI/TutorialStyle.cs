using TMPro;
using UnityEngine;

// Look and timing of the tutorial popups. Create one with  Assets > Create > Paperboard God > Tutorial Style
// (or Paperboard God > Tutorial > Create Style Asset) and keep it at Assets/Resources/TutorialStyle.asset.
// No asset = these defaults, so the tutorial always works.
[CreateAssetMenu(menuName = "Paperboard God/Tutorial Style", fileName = "TutorialStyle")]
public class TutorialStyle : ScriptableObject
{
    [Header("Spotlight")]
    public Color dimColor = new Color(0f, 0f, 0f, 0.62f);
    [Tooltip("Space between the highlighted object and the frame.")]
    public float targetPadding = 14f;

    [Header("Highlight frame")]
    public Color accent = new Color(1f, 0.82f, 0.25f, 1f);          // frame, arrow, and the default card's title/outline
    public float frameThickness = 5f;
    [Tooltip("Optional. A 9-sliced sprite (set its Border in the Sprite Editor) used as the frame instead of four plain bars.")]
    public Sprite frameSprite;
    [Range(0f, 1f)] public float pulseMinAlpha = 0.45f;
    public float pulseTime = 0.55f;

    [Header("Arrow")]
    public bool showArrow = true;
    public float arrowThickness = 6f;
    public float arrowHeadSize = 30f;
    [Tooltip("Optional. Draw it pointing RIGHT; the script rotates it toward the target. Empty = a plain rotated square.")]
    public Sprite arrowHeadSprite;

    [Header("Default card (only used when there is no Resources/TutorialPopup prefab)")]
    public Sprite cardSprite;
    public Color cardColor = new Color(0.16f, 0.12f, 0.22f, 0.98f);
    public Sprite buttonSprite;
    public Color buttonColor = new Color(0.55f, 0.2f, 0.2f, 1f);
    public Color bodyColor = Color.white;
    [Tooltip("Empty = TMP's default font.")]
    public TMP_FontAsset font;

    [Header("Timing")]
    public float fadeTime = 0.25f;
    public float moveTime = 0.32f;

    [Header("Layer")]
    public int sortingOrder = 1000;

    static TutorialStyle cached;

    public static TutorialStyle Load()
    {
        if (cached != null) return cached;
        cached = Resources.Load<TutorialStyle>("TutorialStyle");
        if (cached == null)
        {
            cached = CreateInstance<TutorialStyle>();
            cached.hideFlags = HideFlags.HideAndDontSave;
        }
        return cached;
    }
}
