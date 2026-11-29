using System;
using System.Collections.Generic;
using UnityEngine;


public class HandView : MonoBehaviour {
    public RectTransform handRoot;       
    public CardView cardPrefab;

    [Header("Fan")]
    public float spacing = 170f;
    public float fanStepDegrees = 6f;
    public float archDrop = 8f;
    public float restY = -110f;           
    public float hoverY = 40f;
    public float hoverScale = 1.25f;
    public float pushApart = 60f;

    [Header("Deal-in (fade in place)")]
    public float dealStagger = 0.05f;

    public event Action<ICard> CardClicked;

    readonly List<ICard> order = new List<ICard>();
    readonly Dictionary<ICard, CardView> views = new Dictionary<ICard, CardView>();
    readonly List<CardView> visible = new List<CardView>();
    readonly HashSet<CardView> dealt = new HashSet<CardView>();    
    CardView hovered;

    public void Clear() {
        foreach (var view in views.Values) if (view != null) Destroy(view.gameObject);
        order.Clear(); views.Clear(); visible.Clear(); dealt.Clear(); hovered = null;
    }

    public void Build(IEnumerable<ICard> cards) {
        Clear();
        foreach (var card in cards) {
            if (card == null) continue;
            var view = Instantiate(cardPrefab, handRoot);
            var captured = card;
            view.Clicked += () => { view.PlayFade(); CardClicked?.Invoke(captured); };
            view.HoverChanged += isOver => {
                if (isOver) hovered = view;
                else if (hovered == view) hovered = null;
                Layout();
            };
            order.Add(card);
            views[card] = view;
        }
    }

    public void Refresh(BattleContext ctx) {
        visible.Clear();
        int newCards = 0;
        foreach (var card in order) {
            var view = views[card];
            bool shown = card.IsAvailable(ctx);
            view.gameObject.SetActive(shown);
            if (!shown) {
                if (hovered == view) hovered = null;
                dealt.Remove(view);            
                continue;
            }
            view.Set(card.Title, card.CostText(ctx), card.DetailText(ctx), card.Art, card.Kind, card.CanPlay(ctx));
            visible.Add(view);
            if (dealt.Add(view)) view.FadeIn(newCards++ * dealStagger);
        }
        Layout();
    }

    void Layout() {
        int n = visible.Count;
        if (n == 0) return;

        for (int i = 0; i < n; i++) visible[i].transform.SetSiblingIndex(i);     
        int hoveredIndex = hovered != null ? visible.IndexOf(hovered) : -1;
        if (hoveredIndex >= 0) hovered.transform.SetAsLastSibling();              

        for (int i = 0; i < n; i++) {
            float offset = i - (n - 1) * 0.5f;
            bool isHover = i == hoveredIndex;

            float x = offset * spacing;
            float y = restY - archDrop * offset * offset;
            float rot = -offset * fanStepDegrees;
            float scale = 1f;

            if (hoveredIndex >= 0) {
                if (isHover) { y = hoverY; rot = 0f; scale = hoverScale; }
                else x += (i < hoveredIndex ? -1f : 1f) * pushApart;
            }
            visible[i].MoveTo(new Vector2(x, y), rot, scale);
        }
    }
}
