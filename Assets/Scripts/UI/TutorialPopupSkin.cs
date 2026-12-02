using TMPro;
using UnityEngine;
using UnityEngine.UI;


public class TutorialPopupSkin : MonoBehaviour
{
    [Tooltip("The card's RectTransform. Empty = this object.")]
    public RectTransform card;

    [Header("Required")]
    public TMP_Text title;
    public TMP_Text body;
    public Button next;

    [Header("Optional")]
    public TMP_Text nextLabel;      
    public TMP_Text counter;        
    public Button skip;
}
