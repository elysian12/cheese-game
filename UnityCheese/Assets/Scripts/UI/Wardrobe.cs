using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// Scarves and cheeses, tried on at once by the mouse beside the page. What is owned is worn with one tap; the rest says what it costs before anything happens.
public class Wardrobe : MonoBehaviour
{
    public UiButton[] cards; public Image[] locks, ticks; public Sprite plain, chosen, ready, waiting; public TMP_Text title, words; public UiButton watch;
    UiScreen page; MenuStage stage; Cosmetics.Item item; AdPlacementManager.Stock was; string said; bool open; int offered;
    static Cosmetics.Item[] All => Cosmetics.All;

    void Start()
    {
        page = GetComponent<UiScreen>(); page.Opening += Enter; for (int i = 0; i < cards.Length; i++) { var it = All[i]; cards[i].onClick.AddListener(() => Pick(it)); } watch.onClick.AddListener(Watch);
        if (page.Shown) Enter();
    }

    void Enter() { RemoteConfigService.Apply(); open = true; offered = 0; stage = FindAnyObjectByType<MenuStage>(); item = Cosmetics.Worn(Cosmetics.Slot.Scarf); said = null; Draw(); }

    void Update()
    {
        if (!open) return; if (!page.Shown) { open = false; if (AdPlacementManager.It) AdPlacementManager.It.wantsGift = false; if (stage) Cosmetics.Dress(stage.rider); return; }       // tried on is not taken home
        if (Now != was) Draw();
    }
    static AdPlacementManager.Stock Now => AdPlacementManager.It ? AdPlacementManager.It.Gift : AdPlacementManager.Stock.Off;

    void Pick(Cosmetics.Item it)
    {
        if (RewardService.Busy) return; item = it; said = null; if (Cosmetics.Owned(it)) Cosmetics.Wear(it);
        Try(); Draw();
    }

    void Try() { if (!stage) return; Cosmetics.Dress(stage.rider); Cosmetics.Show(stage.rider, item); }

    void Draw()
    {
        was = Now; bool locked = !Cosmetics.Owned(item), any = Array.Exists(All, i => !Cosmetics.Owned(i)); if (AdPlacementManager.It) AdPlacementManager.It.wantsGift = any;
        for (int i = 0; i < cards.Length; i++) { var it = All[i]; bool own = Cosmetics.Owned(it); cards[i].image.sprite = it == item ? chosen : plain; locks[i].gameObject.SetActive(!own); ticks[i].gameObject.SetActive(own && Cosmetics.Worn(it.slot) == it); }
        title.text = item.name; watch.gameObject.SetActive(locked); bool can = was == AdPlacementManager.Stock.Ready && !RewardService.Busy; watch.interactable = can; watch.image.sprite = can ? ready : waiting;
        watch.Say(can ? "Watch ad to unlock" : RewardService.Busy || was == AdPlacementManager.Stock.Loading ? "Finding an ad..." : "No ad right now");
        words.text = said ?? (!locked ? "Yours to keep, and worn now." : was switch
        {
            AdPlacementManager.Stock.Off => "New looks can't be unlocked at the moment. The game goes on as usual.", AdPlacementManager.Stock.Empty => "No ad could be found. Try again later, the game goes on as usual.",
            _ => "One short video ad, and this look is yours for good. It changes nothing about the ride."
        });
        int bit = 1 << Array.IndexOf(All, item); if (locked && can && (offered & bit) == 0) { offered |= bit; AnalyticsService.Log("rewarded_ad_offered", ("item", item.id)); }
    }

    void Watch()
    {
        var it = item; RewardService.Earn(it, how =>
        {
            if (how == RewardService.Outcome.Granted) { Cosmetics.Wear(it); said = "It's yours! Thank you for watching."; Sound.Play(Cue.Unlock); if (stage) stage.Cheer(); }
            else said = how == RewardService.Outcome.ClosedEarly ? "The ad was closed early, so nothing was unlocked. You can try again." : "The ad could not be shown. Nothing was lost, try again later.";
            if (!page.Shown) { if (stage) Cosmetics.Dress(stage.rider); return; } if (item == it) Try(); Draw();
        });
        Draw();
    }
}
