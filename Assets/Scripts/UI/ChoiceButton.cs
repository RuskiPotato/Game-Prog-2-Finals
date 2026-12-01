using TMPro;
using UnityEngine;
using UnityEngine.UI;

// One row/button in the ChoicePanel: a title, an optional detail line, and a click.
public class ChoiceButton : MonoBehaviour {
    public Button button;
    public TMP_Text label;
    public TMP_Text detail;      // optional

    public void Set(ChoiceOption option) {
        if (label != null) label.text = option.label;
        if (detail != null) detail.text = option.detail ?? "";
        if (button != null) {
            button.interactable = option.enabled;
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => option.onPick?.Invoke());
        }
    }
}
