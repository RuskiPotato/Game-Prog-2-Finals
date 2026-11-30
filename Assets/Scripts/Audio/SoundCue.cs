// Every sound the game can ask for. Game code only ever says Sfx.Play(SoundCue.X); the SoundBank asset decides which clips that means.
// To add a sound: add a name here, run Paperboard God > Audio > Create / Update Sound Bank, then drop clips on its entry.
public enum SoundCue
{
    // UI
    UiClick, UiHover, UiBack, PanelOpen, PanelClose, PauseOpen, PauseClose,
    // Dice and clash
    DiceTumble, DiceSettle, ClashApproach, ClashImpact, ClashWon, ClashLost, ClashTied,
    PowerTick, PowerMod, PowerLand,
    // Combat results
    HitStandard, HitGlancing, HitCrushing, Miss, Fumble, HeroHit, HeroDown, EnemyDown,
    // Fate and cheats
    FateTierUp, FateTierDown, DefiantCrush, CheatUse, AudacitySpend,
    // Cards
    CardDraw, CardPlay,
    // Campaign
    NodeClick, ShopBuy, ShopDenied, LootReveal, LootPick,
    // Outcomes
    Victory, Defeat
}

public enum MusicCue { None, Menu, Map, Battle, Boss, Victory, Defeat }
