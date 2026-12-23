using System;
using System.Collections.Generic;
using UnityEngine;

/// Scarves and cheeses. A look is one picture on the same model: nothing about the ride can change with it.
public static class Cosmetics
{
    public enum Slot { Scarf, Cheese }
    public class Item { public string id, name, picture; public Slot slot; public bool Free => picture == null; }
    /// The first of each kind belongs to everybody. The pictures lie in Resources/Looks and are read when worn.
    public static readonly Item[] All =
    {
        new() { id = "scarf_cherry", name = "Cherry scarf", slot = Slot.Scarf }, new() { id = "scarf_sky", name = "Sky scarf", slot = Slot.Scarf, picture = "T_Mouse_Sky" }, new() { id = "scarf_meadow", name = "Meadow scarf", slot = Slot.Scarf, picture = "T_Mouse_Meadow" }, new() { id = "scarf_berry", name = "Berry scarf", slot = Slot.Scarf, picture = "T_Mouse_Berry" },
        new() { id = "cheese_golden", name = "Golden cheese", slot = Slot.Cheese }, new() { id = "cheese_blue", name = "Blue cheese", slot = Slot.Cheese, picture = "T_Wheel_Blue" }, new() { id = "cheese_wax", name = "Red wax cheese", slot = Slot.Cheese, picture = "T_Wheel_Wax" }
    };

    public static bool Owned(Item i) => i.Free || PlayerPrefs.GetInt("own." + i.id, 0) == 1;
    /// False if it was the player's already.
    public static bool Grant(Item i) { if (Owned(i)) return false; PlayerPrefs.SetInt("own." + i.id, 1); PlayerPrefs.Save(); return true; }
    public static Item Worn(Slot s) { string id = PlayerPrefs.GetString("wear." + s, ""); return Array.Find(All, i => i.slot == s && i.id == id && Owned(i)) ?? Array.Find(All, i => i.slot == s); }
    public static void Wear(Item i) { if (!Owned(i) || Worn(i.slot) == i) return; PlayerPrefs.SetString("wear." + i.slot, i.id); PlayerPrefs.Save(); AnalyticsService.Log("cosmetic_equipped", ("item", i.id)); }

    static readonly int Map = Shader.PropertyToID("_BaseMap"); static readonly Dictionary<Slot, Texture> plain = new();
    /// Everything as chosen.
    public static void Dress(CheeseRider rider) { Show(rider, Worn(Slot.Scarf)); Show(rider, Worn(Slot.Cheese)); }

    /// One look on the model, owned or not: the wardrobe lets the player try.
    public static void Show(CheeseRider rider, Item i)
    {
        string material = i.slot == Slot.Scarf ? "Mouse" : "Wheel";
        foreach (var r in rider.GetComponentsInChildren<Renderer>(true))
        {
            if (!r.sharedMaterial || !r.sharedMaterial.name.StartsWith(material)) continue; bool own = r.sharedMaterial.name != material; if (!own) plain[i.slot] = r.sharedMaterial.GetTexture(Map); if (i.Free && !own) continue;       // the standard look keeps the shared material
            var t = i.Free ? plain[i.slot] : Resources.Load<Texture2D>("Looks/" + i.picture); if (t) r.material.SetTexture(Map, t);
        }
    }
}
