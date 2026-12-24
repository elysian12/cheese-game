using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

/// The switches the owner turns in the Firebase console: nine for ads, six for playing together, then races with powers and Cheese Coins. Every value is checked here; what cannot be read never leads to more advertising, and never opens anything.
public class MonetizationConfig
{
    public bool ads = true, rewarded = true, interstitials, multiplayer;
    public int interval = 3, cooldown = 180, minLevel = 4, perSession = 3, rollout;
    /// Playing together: the whole of it, rooms for friends, matches with strangers, races; seats in a room, seconds the others may ride on after the first has finished.
    public bool online, rooms = true, quick, racing; public int seats = 4, finishWindow = 30;
    /// Races with powers: shown at all, and in quick match; then the powers themselves (see PowerRules).
    public bool chaos, chaosQuick, powers = true, slippery = true, wind = true, shield = true, turbo = true;
    public float powerFirst = 10, powerRecharge = 15, powerImmunity = 3, powerGuard = 3, shieldTime = 5, turboTime = 3, turboSpeed = 1.25f, trapLife = 8, slipTime = 2, slipGrip = .55f, windRange = 10, windPush = 1.8f, windWarn = .7f;
    public float weightSlippery = 1, weightWind = 1, weightShield = 1, weightTurbo = 1, weightBehind = 1.5f;
    /// Cheese Coins: the whole of it, the shop, the daily challenges, coins for an ad, looks for an ad.
    public bool economy = true, shop = true, daily = true, coinAds = true, lookAds = true;
    public int coinsFirst = 50, coinsRepeat = 10, coinsStar = 15, coinsDaily = 75, coinsAd = 50, repeatsADay = 10, adsADay = 5, priceCommon = 150, priceRare = 400, priceEpic = 800;
    public int Price(Cosmetics.Rarity r) => r switch { Cosmetics.Rarity.Common => priceCommon, Cosmetics.Rarity.Rare => priceRare, _ => priceEpic };
    /// What was wrong with the values, empty when all was well.
    public string problem = "";

    /// get: the text of a value, null when there is none.
    public static MonetizationConfig Read(Func<string, string> get)
    {
        var c = new MonetizationConfig(); var wrong = new List<string>(); bool whole = true;
        bool Flag(string key, bool usual) { string v = get(key)?.Trim().ToLowerInvariant(); if (v is "true" or "false") return v == "true"; if (v == null) return usual; wrong.Add($"{key}=\"{v}\""); return false; }      // an unreadable switch is off
        int Number(string key, int usual, int least, int most) { string v = get(key)?.Trim(); if (int.TryParse(v, out int n) && n >= least && n <= most) return n; whole = false; if (v != null) wrong.Add($"{key}=\"{v}\""); return usual; }
        // the powers: apart from "whole", a slip here must not touch the ads
        float Decimal(string key, float usual, float least, float most) { string v = get(key)?.Trim(); if (v == null) return usual; if (float.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out float n) && float.IsFinite(n)) { if (n < least || n > most) wrong.Add($"{key}=\"{v}\""); return Math.Clamp(n, least, most); } wrong.Add($"{key}=\"{v}\""); return usual; }
        c.ads = Flag("ads_enabled", c.ads); c.rewarded = Flag("rewarded_ads_enabled", c.rewarded); c.interstitials = Flag("interstitial_ads_enabled", c.interstitials); c.multiplayer = Flag("multiplayer_ads_enabled", c.multiplayer);
        c.interval = Number("interstitial_level_interval", c.interval, 1, 50); c.cooldown = Number("interstitial_cooldown_seconds", c.cooldown, 30, 86400); c.minLevel = Number("interstitial_min_level", c.minLevel, 1, 100);
        c.perSession = Number("interstitial_max_per_session", c.perSession, 0, 20); c.rollout = Number("interstitial_rollout_percentage", c.rollout, 0, 100);
        if (!whole) c.interstitials = false;                                                               // one limit missing or unreadable: no forced ads at all
        c.online = Flag("multiplayer_enabled", c.online); c.rooms = Flag("private_rooms_enabled", c.rooms); c.quick = Flag("quick_match_enabled", c.quick); c.racing = Flag("competitive_racing_enabled", c.racing); c.seats = Number("multiplayer_max_players", c.seats, 2, 4); c.finishWindow = Number("race_finish_timeout_seconds", c.finishWindow, 10, 120);
        c.chaos = Flag("chaos_mode_enabled", c.chaos); c.chaosQuick = Flag("chaos_quick_match_enabled", c.chaosQuick); c.powers = Flag("cheese_powers_enabled", c.powers);
        c.slippery = Flag("slippery_cheese_enabled", c.slippery); c.wind = Flag("wind_blast_enabled", c.wind); c.shield = Flag("cheese_shield_enabled", c.shield);
        c.turbo = Flag("turbo_roll_enabled", c.turbo);
        c.powerFirst = Decimal("power_initial_delay_seconds", c.powerFirst, 3, 60); c.powerRecharge = Decimal("power_recharge_seconds", c.powerRecharge, 5, 60); c.powerImmunity = Decimal("power_hit_immunity_seconds", c.powerImmunity, 1, 10);
        c.powerGuard = Decimal("power_respawn_guard_seconds", c.powerGuard, 1, 10); c.shieldTime = Decimal("shield_duration_seconds", c.shieldTime, 1, 10); c.turboTime = Decimal("turbo_duration_seconds", c.turboTime, 1, 6);
        c.turboSpeed = Decimal("turbo_speed_multiplier", c.turboSpeed, 1, 1.4f); c.trapLife = Decimal("slippery_trap_lifetime_seconds", c.trapLife, 2, 20); c.slipTime = Decimal("slippery_effect_seconds", c.slipTime, .5f, 4);
        c.slipGrip = Decimal("slippery_grip_multiplier", c.slipGrip, .4f, 1); c.windRange = Decimal("wind_blast_range_metres", c.windRange, 3, 20); c.windPush = Decimal("wind_blast_push", c.windPush, .2f, 2.5f);
        c.windWarn = Decimal("wind_blast_warning_seconds", c.windWarn, .4f, 2); c.weightSlippery = Decimal("power_weight_slippery", c.weightSlippery, 0, 10); c.weightWind = Decimal("power_weight_wind", c.weightWind, 0, 10);
        c.weightShield = Decimal("power_weight_shield", c.weightShield, 0, 10); c.weightTurbo = Decimal("power_weight_turbo", c.weightTurbo, 0, 10); c.weightBehind = Decimal("power_weight_trailing_multiplier", c.weightBehind, 1, 3);
        // coins: a slip here must not touch the ads either. Below the least (a price of 0) is a mistake and means the usual number
        int Amount(string key, int usual, int least, int most) { string v = get(key)?.Trim(); if (v == null) return usual; bool ok = int.TryParse(v, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out int n) && n >= least; if (!ok || n > most) wrong.Add($"{key}=\"{v}\""); return ok ? Math.Min(n, most) : usual; }
        c.economy = Flag("economy_enabled", c.economy); c.shop = Flag("coin_shop_enabled", c.shop); c.daily = Flag("daily_challenges_enabled", c.daily); c.coinAds = Flag("rewarded_coins_enabled", c.coinAds); c.lookAds = Flag("rewarded_cosmetics_enabled", c.lookAds);
        c.coinsFirst = Amount("coins_first_completion", c.coinsFirst, 0, 1000); c.coinsRepeat = Amount("coins_repeat_completion", c.coinsRepeat, 0, 1000); c.coinsStar = Amount("coins_new_star", c.coinsStar, 0, 1000); c.coinsDaily = Amount("coins_daily_challenge", c.coinsDaily, 0, 1000); c.coinsAd = Amount("coins_rewarded_ad", c.coinsAd, 0, 1000);
        c.repeatsADay = Amount("coin_repeat_daily_limit", c.repeatsADay, 0, 100); c.adsADay = Amount("coin_ad_daily_limit", c.adsADay, 0, 20); c.priceCommon = Amount("price_common", c.priceCommon, 1, 100000); c.priceRare = Amount("price_rare", c.priceRare, 1, 100000); c.priceEpic = Amount("price_epic", c.priceEpic, 1, 100000);
        c.problem = string.Join(", ", wrong); return c;
    }

    Dictionary<string, string> Values => new()
    {
        ["ads_enabled"] = Say(ads), ["rewarded_ads_enabled"] = Say(rewarded), ["interstitial_ads_enabled"] = Say(interstitials), ["multiplayer_ads_enabled"] = Say(multiplayer), ["interstitial_level_interval"] = $"{interval}",
        ["interstitial_cooldown_seconds"] = $"{cooldown}", ["interstitial_min_level"] = $"{minLevel}", ["interstitial_max_per_session"] = $"{perSession}", ["interstitial_rollout_percentage"] = $"{rollout}",
        ["multiplayer_enabled"] = Say(online), ["private_rooms_enabled"] = Say(rooms), ["quick_match_enabled"] = Say(quick), ["competitive_racing_enabled"] = Say(racing), ["multiplayer_max_players"] = $"{seats}", ["race_finish_timeout_seconds"] = $"{finishWindow}",
        ["chaos_mode_enabled"] = Say(chaos), ["chaos_quick_match_enabled"] = Say(chaosQuick), ["cheese_powers_enabled"] = Say(powers), ["slippery_cheese_enabled"] = Say(slippery),
        ["wind_blast_enabled"] = Say(wind), ["cheese_shield_enabled"] = Say(shield), ["turbo_roll_enabled"] = Say(turbo), ["power_initial_delay_seconds"] = Say(powerFirst),
        ["power_recharge_seconds"] = Say(powerRecharge), ["power_hit_immunity_seconds"] = Say(powerImmunity), ["power_respawn_guard_seconds"] = Say(powerGuard), ["shield_duration_seconds"] = Say(shieldTime),
        ["turbo_duration_seconds"] = Say(turboTime), ["turbo_speed_multiplier"] = Say(turboSpeed), ["slippery_trap_lifetime_seconds"] = Say(trapLife), ["slippery_effect_seconds"] = Say(slipTime),
        ["slippery_grip_multiplier"] = Say(slipGrip), ["wind_blast_range_metres"] = Say(windRange), ["wind_blast_push"] = Say(windPush), ["wind_blast_warning_seconds"] = Say(windWarn),
        ["power_weight_slippery"] = Say(weightSlippery), ["power_weight_wind"] = Say(weightWind), ["power_weight_shield"] = Say(weightShield), ["power_weight_turbo"] = Say(weightTurbo),
        ["power_weight_trailing_multiplier"] = Say(weightBehind),
        ["economy_enabled"] = Say(economy), ["coin_shop_enabled"] = Say(shop), ["daily_challenges_enabled"] = Say(daily), ["rewarded_coins_enabled"] = Say(coinAds), ["rewarded_cosmetics_enabled"] = Say(lookAds),
        ["coins_first_completion"] = $"{coinsFirst}", ["coins_repeat_completion"] = $"{coinsRepeat}", ["coins_new_star"] = $"{coinsStar}", ["coins_daily_challenge"] = $"{coinsDaily}", ["coins_rewarded_ad"] = $"{coinsAd}",
        ["coin_repeat_daily_limit"] = $"{repeatsADay}", ["coin_ad_daily_limit"] = $"{adsADay}", ["price_common"] = $"{priceCommon}", ["price_rare"] = $"{priceRare}", ["price_epic"] = $"{priceEpic}"
    };
    static string Say(float f) => f.ToString("0.####", CultureInfo.InvariantCulture);
    static string Say(bool b) => b ? "true" : "false";
    public override string ToString() => string.Join(";", Values.Select(v => $"{v.Key}={v.Value}"));
    public static MonetizationConfig Parse(string text) { var d = new Dictionary<string, string>(); foreach (string p in text.Split(';')) { int i = p.IndexOf('='); if (i > 0) d[p[..i]] = p[(i + 1)..]; } return Read(k => d.TryGetValue(k, out string v) ? v : null); }
}
