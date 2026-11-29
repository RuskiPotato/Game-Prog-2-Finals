DOTween hand (fade in place)
1) Install DOTween (Package Manager / Asset Store), then Tools > Demigiant > DOTween Utility Panel > Setup DOTween.
2) Copy Assets/Scripts/UI/CardView.cs and HandView.cs over yours.
3) CardView prefab: Canvas Group must be assigned (it already is). New fields: Move Time, Move Ease, Fade In Time, Play Fade Out/In.
4) HandView: the old 'Smooth' field is gone; new 'Deal Stagger'. Re-saved prefabs keep every other value.
Behaviour: cards fade in where they sit (staggered), hover/fan changes tween, clicking a card fades it out and back in place.
