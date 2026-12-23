using System;
using System.Collections;
using UnityEngine;

/// mend: help for whoever is stuck, and Pace, which makes the game lighter on slow phones. Start it with -pace -preset casual.
public partial class QaProbe
{
    IEnumerator Mend()
    {
        // help
        yield return Arena(6, Sky); var r = R; var s = r.settings; string helps = ""; var fall = typeof(CheeseRider).GetMethod("Respawn", Any); float before = 0;
        for (int i = 1; i <= 7; i++) { fall.Invoke(r, null); if (i == s.helpAfter - 1) before = r.Help; helps += $" {r.Help:0.00}"; }
        Check("help comes after repeated falls and has a limit", s.helpAfter == 3 && before == 0 && r.Help == 1, $"after 1 to 7 falls:{helps}");
        var others = Array.FindAll(r.presets, p => !p.name.Contains("Casual")); Check("the other rides know no help", Array.TrueForAll(others, p => p.helpAfter == 0), string.Join(", ", Array.ConvertAll(others, p => p.name)));
        var soften = typeof(CheeseRider).GetMethod("Soften", Any); float Soft(float t) => (float)soften.Invoke(r, new object[] { t }); const float dt = 1 / 60f;
        var bot = r.gameObject.AddComponent<AutoPlay>(); bot.enabled = false; bot.Setup(); var deck = Array.Find(bot.course, p => p.checkpoint && p.index > 0);
        void Stand(float side) { Put(r, deck.transform.position + deck.transform.right * side + Vector3.up * .55f, deck.transform.eulerAngles.y); r.speed = 1; r.input = default; Set(r, "reached", deck); for (int k = 0; k < 12 && (k < 2 || !r.grounded); k++) r.Advance(dt); r.speed = 1; }
        void Stuck(int n) => Set(r, "stuck", n);
        Stand(deck.width / 2 - .3f); Stuck(5); float over = Soft(1), back = Soft(-1); Stand(0); Stuck(5); float mid = Soft(1); Stuck(2); Stand(deck.width / 2 - .3f); float early = Soft(1);
        Stand(deck.width / 2 - .3f); string hits = $" grounded {r.grounded}, help {r.Help:0.00}, deck {deck.name} {deck.width:0.0} wide:"; foreach (float side in new[] { -.7f, .7f }) hits += Physics.Raycast(r.transform.position + r.transform.forward * .4f + r.transform.right * side + Vector3.up * .5f, Vector3.down, out var h, 2.5f, ~0, QueryTriggerInteraction.Ignore) ? $" {h.collider.name} {h.distance:0.00} m" : " nothing";
        Check("only a turn over the edge gets softer", over > 0 && over < .5f && back == -1 && mid == 1 && early == 1, $"near the right edge: right {over:0.00}, left {back:0.00}; in the middle {mid:0.00}; before help starts {early:0.00};{hits}");
        Stuck(6); Set(r, "reached", null); Stand(0); Set(r, "reached", null); for (int k = 0; k < 4; k++) r.Advance(dt); Check("a new checkpoint ends the help", r.Help == 0, $"help {r.Help:0.00}");

        // Pace
        string[] keys = { "pace.step", "pace.chosen" }; int?[] had = Array.ConvertAll(keys, k => PlayerPrefs.HasKey(k) ? PlayerPrefs.GetInt(k) : (int?)null); int fps = Controls.fps; string look = Controls.quality; Controls.fps = 60; Controls.quality = "";
        var p = FindAnyObjectByType<Pace>(); Check("Pace runs", p && Pace.On, "with -pace"); if (!p) yield break;
        bool Ride(float ms, float lateShare, float seconds) { int n = 0; for (float t = 0; t < seconds;) { float d = n++ % 100 < lateShare * 100 ? ms / 1000 : 1f / Pace.Fps; p.Count(d); t += d; } return p.Judge(); }
        void From(int step) { Pace.Reset(); PlayerPrefs.SetInt("pace.step", step); p.Judge(); Ride(0, 0, 11); }
        Check("weak phones start light", Pace.First(2800) == 2 && Pace.First(5600) == 0, $"3 GB phone: {Pace.Steps[Pace.First(2800)]}, 6 GB phone: {Pace.Steps[Pace.First(5600)]}");
        From(0); Check("a fluent ride changes nothing", !Ride(33, .05f, 40) && Pace.Step == 0, $"5 % late frames: step {Pace.Step}");
        From(0); bool one = Ride(33, .3f, 40), two = Ride(33, .3f, 40); Check("two uneven rides step down once", !one && two && Pace.Step == 1, $"first {one}, second {two}, now {Pace.Look} {Pace.Fps}");
        From(0); one = Ride(40, .3f, 40); Ride(0, 0, 40); two = Ride(40, .3f, 40); Check("a fluent ride in between forgives", !one && !two && Pace.Step == 0, $"step {Pace.Step}");
        From(0); one = Ride(40, .8f, 20); Check("a very slow ride steps down at once", one && Pace.Step == 1, $"now {Pace.Look} {Pace.Fps}");
        From(0); one = Ride(40, 1, 5); Check("a few seconds are not enough to judge", !one && Pace.Step == 0, $"step {Pace.Step}");
        From(1); Ride(40, .8f, 20); bool more = Ride(60, .9f, 20); Check("it ends at Low, 30 fps", !more && Pace.Step == 2 && Pace.Fps == 30 && Pace.Look == "Low", $"{Pace.Look} {Pace.Fps}");
        From(2); Pace.Choose(); Controls.quality = "High"; Check("the player's own choice counts", Pace.Chosen && !Ride(100, 1, 40) && Pace.Look == "High" && Pace.Fps == 30, $"{Pace.Look} {Pace.Fps}: the frame rate stays as it was until picked");
        Controls.fps = fps; Controls.quality = look; Pace.Reset(); for (int i = 0; i < keys.Length; i++) if (had[i] is { } v) PlayerPrefs.SetInt(keys[i], v); PlayerPrefs.Save();
    }
}
