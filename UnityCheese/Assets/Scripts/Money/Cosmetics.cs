using System;
using System.Collections.Generic;
using UnityEngine;

/// Scarves, cheeses, hats and trails: pictures and small extras on the same model. Nothing about the ride can change with them.
public static class Cosmetics
{
    public enum Slot { Scarf, Cheese, Hat, Trail }
    public enum Rarity { Common, Rare, Epic }
    public class Item
    {
        public string id, name, picture; public Slot slot; public Rarity rarity;
        /// Can also be had for watching one ad.
        public bool ad;
        /// Belongs to everybody: the first of each kind.
        public bool Free => picture == null;
        public int Price => Free ? 0 : RemoteConfigService.Now.Price(rarity);
    }
    /// The place in this list is what other players' games are told, so new ones go to the end. Scarf and cheese: a picture in Resources/Looks. Hat: a prefab there. Trail: a kind of particles.
    public static readonly Item[] All =
    {
        I("scarf_cherry", "Cherry scarf", Slot.Scarf, null), I("scarf_sky", "Sky scarf", Slot.Scarf, "T_Mouse_Sky", ad: true), I("scarf_meadow", "Meadow scarf", Slot.Scarf, "T_Mouse_Meadow", ad: true), I("scarf_berry", "Berry scarf", Slot.Scarf, "T_Mouse_Berry", ad: true),
        I("cheese_golden", "Golden cheese", Slot.Cheese, null), I("cheese_blue", "Blue cheese", Slot.Cheese, "T_Wheel_Blue", ad: true), I("cheese_wax", "Red wax cheese", Slot.Cheese, "T_Wheel_Wax", ad: true),
        I("scarf_stripe", "Candy stripe scarf", Slot.Scarf, "T_Mouse_Stripe", ad: true), I("scarf_dots", "Polka dot scarf", Slot.Scarf, "T_Mouse_Dots"), I("scarf_sunset", "Sunset scarf", Slot.Scarf, "T_Mouse_Sunset"),
        I("scarf_plaid", "Picnic plaid scarf", Slot.Scarf, "T_Mouse_Plaid", Rarity.Rare), I("scarf_nordic", "Winter knit scarf", Slot.Scarf, "T_Mouse_Nordic", Rarity.Rare), I("scarf_starry", "Starry night scarf", Slot.Scarf, "T_Mouse_Starry", Rarity.Epic),
        I("cheese_smoked", "Smoked cheese", Slot.Cheese, "T_Wheel_Smoked", ad: true), I("cheese_herb", "Garden herb cheese", Slot.Cheese, "T_Wheel_Herb"), I("cheese_strawberry", "Strawberry cheese", Slot.Cheese, "T_Wheel_Strawberry", Rarity.Rare),
        I("cheese_checker", "Checkerboard cheese", Slot.Cheese, "T_Wheel_Checker", Rarity.Rare), I("cheese_caramel", "Caramel swirl cheese", Slot.Cheese, "T_Wheel_Caramel", Rarity.Rare), I("cheese_royal", "Royal cheese", Slot.Cheese, "T_Wheel_Royal", Rarity.Epic),
        I("hat_none", "No hat", Slot.Hat, null), I("hat_straw", "Straw hat", Slot.Hat, "Hat_Straw", ad: true), I("hat_party", "Party hat", Slot.Hat, "Hat_Party", Rarity.Rare), I("hat_pilot", "Pilot cap", Slot.Hat, "Hat_Pilot", Rarity.Rare), I("hat_crown", "Golden crown", Slot.Hat, "Hat_Crown", Rarity.Epic),
        I("trail_none", "No trail", Slot.Trail, null), I("trail_petals", "Blossom trail", Slot.Trail, "Petals", ad: true), I("trail_bubbles", "Bubble trail", Slot.Trail, "Bubbles", Rarity.Rare), I("trail_stars", "Stardust trail", Slot.Trail, "Stars", Rarity.Rare), I("trail_rainbow", "Rainbow trail", Slot.Trail, "Rainbow", Rarity.Epic)
    };
    static Item I(string id, string name, Slot slot, string picture, Rarity rarity = Rarity.Common, bool ad = false) => new() { id = id, name = name, slot = slot, picture = picture, rarity = rarity, ad = ad };

    public static bool Owned(Item i) => i.Free || Save.D.owned.Contains(i.id);
    /// False if it was the player's already.
    public static bool Grant(Item i) { if (Owned(i)) return false; Save.Commit(() => Save.D.owned.Add(i.id)); return true; }
    public static Item Worn(Slot s) => Array.Find(All, i => i.slot == s && Save.D.worn.Contains(i.id) && Owned(i)) ?? Array.Find(All, i => i.slot == s);
    public static void Wear(Item i)
    {
        if (!Owned(i) || Worn(i.slot) == i) return;
        Save.Commit(() => { Save.D.worn.RemoveAll(id => Array.Exists(All, x => x.id == id && x.slot == i.slot)); if (!i.Free) Save.D.worn.Add(i.id); }); AnalyticsService.Log("cosmetic_equipped", ("item", i.id));
    }

    static readonly int Map = Shader.PropertyToID("_BaseMap"); static readonly Dictionary<Slot, Texture> plain = new();
    /// Everything as chosen.
    public static void Dress(CheeseRider rider) { Show(rider, Worn(Slot.Scarf)); Show(rider, Worn(Slot.Cheese)); Show(rider, Worn(Slot.Hat)); Show(rider, Worn(Slot.Trail)); }
    /// Trying on: this look, and the chosen ones in the other places. Loads nothing twice, unlike Dress and then Show.
    public static void Try(CheeseRider rider, Item i) { for (var s = Slot.Scarf; s <= Slot.Trail; s++) Show(rider, s == i.slot ? i : Worn(s)); }

    /// One look on the model, owned or not: the wardrobe lets the player try. Nothing here touches the ride: pictures on two renderers, a hat on the Head bone, a trail below the rider, neither with a collider.
    public static void Show(CheeseRider rider, Item i)
    {
        if (i.slot == Slot.Hat) { Hang(rider, i, Array.Find(rider.GetComponent<MouseAnimator>().mouse.GetComponentsInChildren<Transform>(true), t => t.name == "Head"), "Hat_", i.picture); return; }
        if (i.slot == Slot.Trail) { Hang(rider, i, rider.transform, "Trail_", "Trail_" + i.picture); return; }
        string material = i.slot == Slot.Scarf ? "Mouse" : "Wheel";
        foreach (var r in rider.GetComponentsInChildren<Renderer>(true))
        {
            if (!r.sharedMaterial || !r.sharedMaterial.name.StartsWith(material)) continue; bool own = r.sharedMaterial.name != material; if (!own) plain[i.slot] = r.sharedMaterial.GetTexture(Map); if (i.Free && !own) continue;       // the standard look keeps the shared material
            var old = r.sharedMaterial.GetTexture(Map); if (!i.Free && old && old.name == i.picture) continue; var t = i.Free ? plain[i.slot] : Resources.Load<Texture2D>("Looks/" + i.picture); if (!t || t == old) continue;
            r.material.SetTexture(Map, t); if (old && old != plain[i.slot] && Alone) Resources.UnloadAsset(old);                                  // 28 looks tried on in a row leave one picture each in memory, not all
        }
    }
    /// Nobody else could be wearing the same picture.
    static bool Alone => UnityEngine.Object.FindObjectsByType<CheeseRider>(FindObjectsInactive.Include).Length == 1;

    /// Hats and trails are prefabs in Resources/Looks, placed ready for their parent. The old one is found by its name, so it also goes from riders that are copies of a dressed one.
    static void Hang(CheeseRider rider, Item i, Transform on, string kind, string name)
    {
        if (!on) return; bool there = false;
        for (int k = on.childCount - 1; k >= 0; k--) { var c = on.GetChild(k); if (!c.name.StartsWith(kind)) continue; if (!i.Free && !there && c.name == name) there = true; else UnityEngine.Object.DestroyImmediate(c.gameObject); }      // at once: after Destroy two hats would show for one frame
        if (i.Free || there) return; var p = Resources.Load<GameObject>("Looks/" + name); if (!p) return;
        var o = UnityEngine.Object.Instantiate(p, on, false); o.name = name; var like = rider.wheel.GetComponentInChildren<Renderer>(true); if (like && like.forceRenderingOff) foreach (var r in o.GetComponentsInChildren<Renderer>(true)) r.forceRenderingOff = true;      // hidden because it is right in front of the lens: then so is this
    }
}
