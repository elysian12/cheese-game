using System;
using System.Collections.Generic;
using System.Linq;

/// The nine switches the owner turns in the Firebase console. Every value is checked here; what cannot be read never leads to more advertising.
public class MonetizationConfig
{
    public bool ads = true, rewarded = true, interstitials, multiplayer;
    public int interval = 3, cooldown = 180, minLevel = 4, perSession = 3, rollout;
    /// What was wrong with the values, empty when all was well.
    public string problem = "";

    /// get: the text of a value, null when there is none.
    public static MonetizationConfig Read(Func<string, string> get)
    {
        var c = new MonetizationConfig(); var wrong = new List<string>(); bool whole = true;
        bool Flag(string key, bool usual) { string v = get(key)?.Trim().ToLowerInvariant(); if (v is "true" or "false") return v == "true"; if (v == null) return usual; wrong.Add($"{key}=\"{v}\""); return false; }      // an unreadable switch is off
        int Number(string key, int usual, int least, int most) { string v = get(key)?.Trim(); if (int.TryParse(v, out int n) && n >= least && n <= most) return n; whole = false; if (v != null) wrong.Add($"{key}=\"{v}\""); return usual; }
        c.ads = Flag("ads_enabled", c.ads); c.rewarded = Flag("rewarded_ads_enabled", c.rewarded); c.interstitials = Flag("interstitial_ads_enabled", c.interstitials); c.multiplayer = Flag("multiplayer_ads_enabled", c.multiplayer);
        c.interval = Number("interstitial_level_interval", c.interval, 1, 50); c.cooldown = Number("interstitial_cooldown_seconds", c.cooldown, 30, 86400); c.minLevel = Number("interstitial_min_level", c.minLevel, 1, 100);
        c.perSession = Number("interstitial_max_per_session", c.perSession, 0, 20); c.rollout = Number("interstitial_rollout_percentage", c.rollout, 0, 100);
        if (!whole) c.interstitials = false;                                                               // one limit missing or unreadable: no forced ads at all
        c.problem = string.Join(", ", wrong); return c;
    }

    Dictionary<string, string> Values => new()
    {
        ["ads_enabled"] = Say(ads), ["rewarded_ads_enabled"] = Say(rewarded), ["interstitial_ads_enabled"] = Say(interstitials), ["multiplayer_ads_enabled"] = Say(multiplayer), ["interstitial_level_interval"] = $"{interval}",
        ["interstitial_cooldown_seconds"] = $"{cooldown}", ["interstitial_min_level"] = $"{minLevel}", ["interstitial_max_per_session"] = $"{perSession}", ["interstitial_rollout_percentage"] = $"{rollout}"
    };
    static string Say(bool b) => b ? "true" : "false";
    public override string ToString() => string.Join(";", Values.Select(v => $"{v.Key}={v.Value}"));
    public static MonetizationConfig Parse(string text) { var d = new Dictionary<string, string>(); foreach (string p in text.Split(';')) { int i = p.IndexOf('='); if (i > 0) d[p[..i]] = p[(i + 1)..]; } return Read(k => d.TryGetValue(k, out string v) ? v : null); }
}
