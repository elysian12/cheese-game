using System;
using System.Linq;
using UnityEngine;

/// Six characters that can be read out over the phone. The first one says in which part of the world the room is, so a friend on another continent finds it too.
public static class RoomCode
{
    public const int Length = 6;
    public const string Letters = "ABCDEFGHJKMNPQRSTUVWXYZ23456789";                     // nothing that looks like something else: no I, L, O, 0, 1
    // The order is part of the code: only ever add at the end.
    static readonly string[] regions = { "eu", "us", "asia", "in", "jp", "kr", "sa", "au", "za", "tr", "uae", "usw", "ussc", "cae", "hk" };

    public static bool Knows(string region) => Array.IndexOf(regions, region) >= 0;
    public static string Make(string region) => Letters[Array.IndexOf(regions, region)] + new string(Enumerable.Range(1, Length - 1).Select(_ => Letters[UnityEngine.Random.Range(0, Letters.Length)]).ToArray());
    /// Null: there is no such code.
    public static string Region(string code) { if (code == null || code.Length != Length || code.Any(c => Letters.IndexOf(c) < 0)) return null; int i = Letters.IndexOf(code[0]); return i < regions.Length ? regions[i] : null; }
    /// What can be used of something typed or pasted: "Join me: b7k-2mq" is no code, "b7k 2mq" is.
    public static string Clean(string typed) => new((typed ?? "").ToUpperInvariant().Where(c => Letters.IndexOf(c) >= 0).Take(Length).ToArray());
    /// The code in a pasted message, or null.
    public static string Find(string text)
    {
        string whole = new((text ?? "").Where(c => c != '-' && !char.IsWhiteSpace(c)).ToArray()); if (Region(whole.ToUpperInvariant()) != null) return whole.ToUpperInvariant();
        return (text ?? "").Split(' ', '\n', '\t', '.', ',', ':', '!').LastOrDefault(w => Region(w) != null);
    }
}

/// What was copied. Test runs without a window keep their own, so that they never touch what somebody has copied on the same computer.
public static class Clipboard
{
    static string own = ""; static readonly bool Private = Application.isBatchMode || System.Environment.GetEnvironmentVariable("QA_HIDE") == "1";
    public static string Text { get => Private ? own : GUIUtility.systemCopyBuffer; set { if (Private) own = value; else GUIUtility.systemCopyBuffer = value; } }
}

/// The name others see. It comes over the network from somebody else's game, so it is cleaned on arrival as well as when typed.
public static class RiderName
{
    public const int Longest = 12; const string Key = "net.name";
    public static string Clean(string s) { var t = new string((s ?? "").Where(c => c == ' ' || c is >= '0' and <= '9' || c is >= 'A' and <= 'Z' || c is >= 'a' and <= 'z' || c is >= 'À' and <= 'ÿ' and not ('×' or '÷')).ToArray()); while (t.Contains("  ")) t = t.Replace("  ", " "); t = t.TrimStart(); return (t.Length > Longest ? t[..Longest] : t).TrimEnd(); }
    public static string Mine
    {
        get { string s = Clean(PlayerPrefs.GetString(Key, "")); if (s == "") PlayerPrefs.SetString(Key, s = $"Rider {UnityEngine.Random.Range(100, 1000)}"); return s; }
        set { string s = Clean(value); if (s != "") PlayerPrefs.SetString(Key, s); else PlayerPrefs.DeleteKey(Key); PlayerPrefs.Save(); }
    }
}
