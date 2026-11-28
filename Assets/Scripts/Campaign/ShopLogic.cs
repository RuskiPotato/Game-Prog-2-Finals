using System;
using System.Collections.Generic;

public class ShopOffer {
    public ShopEntry entry;
    public bool sold;
}

public class ShopStock {
    public readonly List<ShopOffer> cards = new List<ShopOffer>();
}

// Plain rules for the shop: no scene, no UI. Everything takes only what it needs so it can be unit tested.
public static class ShopLogic {
    public static ShopStock Generate(CampaignConfig cfg, Random rng) {
        var stock = new ShopStock();
        var pool = new List<ShopEntry>();
        foreach (var e in cfg.shopStock) if (e != null && e.card != null) pool.Add(e);
        for (int i = 0; i < cfg.shopCardSlots && pool.Count > 0; i++) {
            int pick = rng.Next(pool.Count);
            stock.cards.Add(new ShopOffer { entry = pool[pick] });
            pool.RemoveAt(pick);
        }
        return stock;
    }

    public static bool BuyCard(ShopOffer offer, FateState fate, RunState run) {
        if (offer == null || offer.sold || fate.Gold < offer.entry.price) return false;
        fate.Gold -= offer.entry.price;
        run.Deck.Add(offer.entry.card);
        offer.sold = true;
        fate.Notify();
        return true;
    }

    public static bool BuyHeal(CampaignConfig cfg, FateState fate, HeroUnit hero) {
        if (fate.Gold < cfg.healPrice || hero.Hp >= hero.MaxHp) return false;
        fate.Gold -= cfg.healPrice;
        hero.Heal(cfg.healAmount);
        fate.Notify();
        return true;
    }

    public static bool BuyLayLow(CampaignConfig cfg, FateState fate) {
        if (fate.Gold < cfg.layLowPrice || fate.Suspicion <= 0) return false;
        fate.Gold -= cfg.layLowPrice;
        fate.AddSuspicion(-cfg.layLowSuspicion);
        return true;
    }
}
