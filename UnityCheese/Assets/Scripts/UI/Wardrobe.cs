using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// Wardrobe and shop: scarves, cheeses, hats and trails, tried on at once by the mouse beside the page. Every look says what it is and what it costs before anything happens.
/// With the coins or the shop switched off it is the wardrobe of Phase 11: looks for an ad, nothing to pay.
public class Wardrobe : MonoBehaviour
{
    [Tooltip("In the order of Cosmetics.All")] public UiButton[] cards; public Image[] locks, ticks, feet, signs; public TMP_Text[] states;
    public UiButton[] tabs; public Sprite tabOn, tabOff, plain, chosen, ready, waiting, coin, check, play, hanger; public Sprite[] chips;
    public TMP_Text title, words, rarity, left, note; public Image plate, burst; public UiButton act, watch, gift; public CoinCount purse; public GameObject noteBox;
    [Tooltip("Where the cards go: from the top left of the panel")] public Rect grid; public float gap = 6;
    static readonly Color Ink = new(.306f, .165f, .071f), Cream = new(1, .953f, .839f), Leaf = new(.2f, .45f, .16f);
    const int CoinBit = 1 << 30;
    UiScreen page; MenuStage stage; Cosmetics.Item item; Cosmetics.Slot tab; (AdPlacementManager.Stock, int, int, bool) was; string said; bool open; int offered; float shine = 1, noteFor;
    static Cosmetics.Item[] All => Cosmetics.All;
    static MonetizationConfig C => RemoteConfigService.Now;
    static bool Shop => C.economy && C.shop;
    static AdPlacementManager.Stock Now => AdPlacementManager.It ? AdPlacementManager.It.Gift : AdPlacementManager.Stock.Off;
    static (AdPlacementManager.Stock, int, int, bool) State => (Now, Wallet.Coins, Wallet.AdsLeft, Shop);
    static bool Nothing(Cosmetics.Item i) => i.Free && i.slot >= Cosmetics.Slot.Hat;
    static bool Offered(Cosmetics.Item i) => Shop || i.ad || Cosmetics.Owned(i);                             // without the shop, only what can be had at all

    void Start()
    {
        page = GetComponent<UiScreen>(); page.Opening += Enter; for (int i = 0; i < cards.Length; i++) { var it = All[i]; cards[i].onClick.AddListener(() => Pick(it)); } for (int i = 0; i < tabs.Length; i++) { var s = (Cosmetics.Slot)i; tabs[i].onClick.AddListener(() => { if (!RewardService.Busy) Turn(s); }); }
        act.onClick.AddListener(Act); watch.onClick.AddListener(Watch); gift.onClick.AddListener(Gift); if (page.Shown) Enter();
    }

    void Enter() { RemoteConfigService.Apply(); open = true; offered = 0; stage = FindAnyObjectByType<MenuStage>(); noteBox.SetActive(false); burst.gameObject.SetActive(false); shine = 1; Turn(Cosmetics.Slot.Scarf); }

    /// Opens one of the four tabs, with what is worn there.
    public void Turn(Cosmetics.Slot s) { tab = s; item = Cosmetics.Worn(s); said = null; if (stage) stage.focus = s; Try(); Draw(); }

    void Update()
    {
        if (!open) return;
        if (!page.Shown) { open = false; burst.gameObject.SetActive(false); if (AdPlacementManager.It) AdPlacementManager.It.wantsGift = false; if (stage) { stage.focus = default; Cosmetics.Dress(stage.rider); } return; }       // tried on is not taken home
        if (State != was) Draw();
        if (noteFor > 0 && (noteFor -= Time.deltaTime) <= 0) noteBox.SetActive(false);
        if (shine >= 1) return; shine += Time.deltaTime / .9f; if (shine >= 1 || !stage) { shine = 1; burst.gameObject.SetActive(false); return; }
        burst.color = new Color(1, .84f, .36f, .5f * Mathf.Sin(shine * Mathf.PI)); burst.transform.position = stage.Spot; if (Controls.calm) return;
        burst.transform.localScale = Vector3.one * Mathf.Lerp(.45f, 1.25f, 1 - (1 - shine) * (1 - shine)); burst.transform.localRotation = Quaternion.Euler(0, 0, shine * 35);
    }

    void Pick(Cosmetics.Item it)
    {
        if (RewardService.Busy) return; item = it; said = null; if (!Shop && Cosmetics.Owned(it)) Cosmetics.Wear(it);
        Try(); Draw();
    }

    void Try() { if (stage) Cosmetics.Try(stage.rider, item); }

    void Draw()
    {
        was = State; bool shop = Shop; if (!Offered(item)) { item = Cosmetics.Worn(tab); Try(); }
        bool own = Cosmetics.Owned(item), worn = own && Cosmetics.Worn(item.slot) == item, busy = RewardService.Busy; int need = item.Price - Wallet.Coins; var stock = C.lookAds ? was.Item1 : AdPlacementManager.Stock.Off;
        bool coins = shop && C.coinAds && C.adsADay > 0; if (AdPlacementManager.It) AdPlacementManager.It.wantsGift = true;
        for (int i = 0; i < tabs.Length; i++) tabs[i].image.sprite = i == (int)tab ? tabOn : tabOff;
        Cards(shop);

        title.text = item.name; rarity.text = item.Free ? "Basic" : item.rarity.ToString(); plate.sprite = chips[(int)item.rarity];
        bool byAd = !own && item.ad && (stock != AdPlacementManager.Stock.Off || !shop), byCoins = shop || own && !worn; act.gameObject.SetActive(byCoins); watch.gameObject.SetActive(byAd);
        Place(act, byAd ? -126 : 0, byAd ? 244 : 400); Place(watch, byCoins ? 126 : 0, byCoins ? 244 : 400);
        act.interactable = !worn && !busy; act.image.sprite = worn || !own && need > 0 ? waiting : ready; act.sound = !own && need > 0 ? Cue.NoCoins : Cue.Click;
        act.Say(!own ? $"Unlock {item.Price}" : Nothing(item) ? worn ? "Chosen" : "Choose" : worn ? "Worn" : "Wear"); Sign(act, own ? worn ? check : hanger : coin, !own);
        bool can = byAd && stock == AdPlacementManager.Stock.Ready && !busy; watch.interactable = can; watch.image.sprite = can ? ready : waiting;
        watch.Say(can ? byCoins ? "Watch ad" : "Watch ad to unlock" : busy || stock == AdPlacementManager.Stock.Loading ? "Finding an ad..." : "No ad right now");
        words.text = said ?? (Nothing(item) ? "Nothing extra. Simple and light." : About(own, worn, shop, byAd, need, stock));

        purse.gameObject.SetActive(shop); bool give = coins && was.Item1 != AdPlacementManager.Stock.Off; gift.gameObject.SetActive(give); int more = Wallet.AdsLeft; bool may = give && more > 0 && was.Item1 == AdPlacementManager.Stock.Ready && !busy;
        gift.interactable = may; gift.image.sprite = may ? ready : waiting; gift.Say(more <= 0 ? "No more today" : may ? $"+{C.coinsAd} for an ad" : busy || was.Item1 == AdPlacementManager.Stock.Loading ? "Finding an ad..." : "No ad right now"); left.text = more > 0 ? $"{more} left today" : "Back tomorrow";

        int bit = 1 << Array.IndexOf(All, item); if (can && (offered & bit) == 0) { offered |= bit; AnalyticsService.Log("rewarded_ad_offered", ("item", item.id), ("for", "look")); }
        if (may && (offered & CoinBit) == 0) { offered |= CoinBit; AnalyticsService.Log("rewarded_ad_offered", ("item", "coins"), ("for", "coins")); }
    }

    static string About(bool own, bool worn, bool shop, bool ad, int need, AdPlacementManager.Stock stock)
    {
        if (own) return worn ? "Yours to keep, and worn now." : "Yours to keep. Put it on!";
        if (!shop) return stock switch
        {
            AdPlacementManager.Stock.Off => "New looks can't be unlocked at the moment. The game goes on as usual.", AdPlacementManager.Stock.Empty => "No ad could be found. Try again later, the game goes on as usual.",
            _ => "One short video ad, and this look is yours for good. It changes nothing about the ride."
        };
        if (need > 0)
        {
            string missing = need == 1 ? "1 more coin" : $"{need} more coins"; if (ad && stock == AdPlacementManager.Stock.Empty) return $"No ad could be found. {missing} to go, or try again later.";
            return ad ? $"{missing} to go. Or watch one short ad, and this look is yours for good." : $"{missing} to go. Finish levels{(C.daily ? " and daily tasks" : "")} to earn them.";
        }
        if (ad) return stock == AdPlacementManager.Stock.Empty ? "No ad could be found just now, but you have enough coins." : "Pay with coins or watch one short ad, and this look is yours for good.";
        return "You have enough coins. It is yours for good, and changes nothing about the ride.";
    }

    /// The cards of this tab: five in a row, or three broad ones when there are few. A look is worn (green tick and plate), owned (plain words) or locked (padlock and price).
    void Cards(bool shop)
    {
        int n = 0, k = 0; for (int i = 0; i < All.Length; i++) if (All[i].slot == tab && Offered(All[i])) n++; int across = n > 6 ? 5 : 3; float w = (grid.width - gap * (across - 1)) / across, h = (grid.height - gap) / 2;
        for (int i = 0; i < All.Length; i++)
        {
            var it = All[i]; bool here = it.slot == tab && Offered(it); cards[i].gameObject.SetActive(here); if (!here) continue; bool own = Cosmetics.Owned(it), worn = own && Cosmetics.Worn(tab) == it;
            var t = (RectTransform)cards[i].transform; t.sizeDelta = new Vector2(w, h); t.anchoredPosition = new Vector2(grid.x + w / 2 + k % across * (w + gap), grid.y - h / 2 - k / across * (h + gap)); k++;
            cards[i].image.sprite = it == item ? chosen : plain; locks[i].gameObject.SetActive(!own); ticks[i].gameObject.SetActive(worn); feet[i].color = worn ? Leaf : own ? Color.clear : new Color(Ink.r, Ink.g, Ink.b, .88f);
            states[i].text = worn ? Nothing(it) ? "Chosen" : "Worn" : own ? "Owned" : shop ? $"{it.Price}" : "1 ad"; states[i].color = own && !worn ? Ink : Cream; signs[i].sprite = own ? check : shop ? coin : play; signs[i].color = own ? worn ? Cream : Ink : shop ? Color.white : Cream;
        }
    }

    static void Place(UiButton b, float x, float w) { var t = (RectTransform)b.transform; t.sizeDelta = new Vector2(w, t.sizeDelta.y); t.anchoredPosition = new Vector2(x, t.anchoredPosition.y); }

    /// The picture on a button: in front of the words, or right behind them (the coin after its price).
    static void Sign(UiButton b, Sprite s, bool behind)
    {
        var i = b.icon.rectTransform; var l = b.label.rectTransform; float d = i.sizeDelta.x, x = 20 + d / 2; b.icon.sprite = s; b.icon.color = behind ? Color.white : b.label.color;
        l.offsetMin = new Vector2(behind ? 18 : 24 + d, l.offsetMin.y); l.offsetMax = new Vector2(behind ? -24 - d : -18, l.offsetMax.y);
        if (behind) { b.label.ForceMeshUpdate(true); x = (((RectTransform)b.transform).sizeDelta.x - d - 6) / 2 + b.label.textBounds.size.x / 2 + 8 + d / 2; }
        i.anchoredPosition = new Vector2(x, i.anchoredPosition.y);
    }

    void Act()
    {
        if (RewardService.Busy || Ui.Top != page) return; var it = item; said = null; if (Cosmetics.Owned(it)) { Cosmetics.Wear(it); Try(); Draw(); return; }
        int price = it.Price; if (!Shop || Wallet.Coins < price) { Draw(); return; }                       // the words say how many are missing
        Ui.Ask($"Unlock {it.name}?", $"{price} coins. You will have {Wallet.Coins - price} left.", "Unlock", "Not now", () =>
        {
            if (it.Price == price && Wallet.Buy(it)) { Sound.Play(Cue.Buy); Reveal(it, "It's yours! Have a good ride."); } else if (!Cosmetics.Owned(it)) said = "That did not work. No coins were taken.";
            if (item == it) Try(); Draw();
        }, gain: true);
    }

    /// Something new: worn at once, the mouse cheers in a burst of rays. Nothing waits for it.
    void Reveal(Cosmetics.Item it, string thanks)
    {
        Cosmetics.Wear(it); said = thanks; Sound.Play(Cue.Reveal); if (!stage) return; stage.Cheer(); if (Controls.plain || !page.Shown) return;
        shine = 0; burst.color = Color.clear; burst.transform.localScale = Vector3.one; burst.transform.localRotation = Quaternion.identity; burst.gameObject.SetActive(true);
    }

    void Watch()
    {
        var it = item; RewardService.Earn(it, how =>
        {
            if (how == RewardService.Outcome.Granted) Reveal(it, "It's yours! Thank you for watching.");
            else said = how == RewardService.Outcome.ClosedEarly ? "The ad was closed early, so nothing was unlocked. You can try again." : "The ad could not be shown. Nothing was lost, try again later.";
            if (!page.Shown) { if (stage) Cosmetics.Dress(stage.rider); return; } if (item == it) Try(); Draw();
        });
        Draw();
    }

    void Gift()
    {
        if (RewardService.Busy) return; int before = Wallet.Coins;
        RewardService.EarnCoins(how =>
        {
            if (!page.Shown) return; int got = Wallet.Coins - before; if (got > 0) CoinRain.Fly(gift.transform.position, purse, got);
            note.text = got > 0 ? $"+{got} coins. Thank you for watching!" : how switch { RewardService.Outcome.Granted => "No more coins for ads today. Come back tomorrow!", RewardService.Outcome.ClosedEarly => "The ad was closed early, so there are no coins. You can try again.", _ => "The ad could not be shown. Try again later." };
            noteBox.SetActive(true); noteFor = 5; Draw();
        });
        Draw();
    }
}
