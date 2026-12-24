using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// QA_MODE=race: the referee's rules alone, without a network. A made-up course with a detour, two checkpoints and a shortcut; riders are points on a line, sampled 32 times a second as they would arrive.
public partial class QaProbe { void Referees() { foreach (var (what, ok, more) in QaRace.Run()) Check(what, ok, more); } }

public static class QaRace
{
    static Course.Bit Deck(float x, float z, bool east, float length, bool flag = false, int joins = 0, bool plank = false) => new() { at = new Vector3(x, 0, z), ahead = east ? Vector3.right : Vector3.forward, right = east ? Vector3.back : Vector3.right, up = Vector3.up, half = length / 2, side = 2, flag = flag, joins = joins, plank = plank };
    /// 0, 1, then east, north over the checkpoint 3, back west, 5, checkpoint 6, finish 7. The shortcut goes straight from 1 to 5.
    static Course Track() => new(new[] { (Deck(0, 6, false, 12), 0f), (Deck(0, 20, false, 12, joins: 5), 2f), (Deck(20, 20, true, 12), 8f), (Deck(20, 36, false, 12, true), 4f), (Deck(12, 48, true, 12), 4f), (Deck(0, 62, false, 12), 6f), (Deck(0, 78, false, 12, true), 4f), (Deck(0, 94, false, 12), 4f), (Deck(0, 41, false, 14, joins: 5, plank: true), 8f) });
    static readonly Vector2[] Main = { new(0, 6), new(0, 20), new(20, 20), new(20, 48), new(0, 48), new(0, 92) }, Short = { new(0, 6), new(0, 92) }, Skip = { new(0, 6), new(0, 20), new(20, 20), new(20, 48), new(0, 48), new(0, 60), new(15, 62), new(15, 90), new(0, 92) };

    class Ride { public float speed = 10, delay, jitter, loss, silentFrom = -1, silentFor, fallAt = -1, jumpAt = -1; public Vector2[] way = Main; public int seed = 1; }

    /// What the referee makes of a ride: the finish it would decide, the farthest metres believed, samples refused.
    static (Outcome how, float along, int refused, float time) Go(Ride r, Func<float, float> claim = null, float claimAt = -1)
    {
        var c = Track(); var t = new Trail(); var dice = new System.Random(r.seed); var how = Outcome.Racing; float gone = 0, done = -1, last = -1, whole = 0; int falls = 0; bool jumped = false; for (int i = 1; i < r.way.Length; i++) whole += (r.way[i] - r.way[i - 1]).magnitude;
        for (int k = 0; k < 32 * 90 && how == Outcome.Racing; k++)
        {
            float at = k / 32f; bool fallen = false; if (k > 0) gone = Mathf.Min(whole, gone + r.speed / 32); if (r.fallAt >= 0 && at > r.fallAt && falls == 0) { falls = 1; fallen = true; gone = Mathf.Max(0, gone - 9); } if (r.jumpAt >= 0 && at > r.jumpAt && !jumped) { jumped = true; gone = Mathf.Min(whole, gone + 45); }
            float left = gone; Vector2 p = r.way[^1]; for (int i = 1; i < r.way.Length; i++) { float d = (r.way[i] - r.way[i - 1]).magnitude; if (left <= d) { p = Vector2.Lerp(r.way[i - 1], r.way[i], left / d); break; } left -= d; }
            if (done < 0 && gone >= whole - 3) done = at; if (claimAt >= 0 && at >= claimAt && done < 0) done = at;
            float clock = Mathf.Max(last, at + (r.delay + (float)dice.NextDouble() * r.jitter) / 1000); last = clock; bool silent = r.silentFrom >= 0 && at > r.silentFrom && at < r.silentFrom + r.silentFor; if (silent || dice.NextDouble() < r.loss && !fallen) continue;
            t.Feed(c, at, new Vector3(p.x, .5f, p.y), -1, falls, clock); if (done >= 0) how = Referee.Finish(how, c, t, claim?.Invoke(done) ?? done, clock);
        }
        return (how, t.along, t.refused, done);
    }

    public static IEnumerable<(string, bool, string)> Run()
    {
        (string, bool, string) Fair(string what, Ride r) { var x = Go(r); return ($"Referee: {what} is accepted", x.how == Outcome.Finished && x.refused == 0, $"{x.how}, {x.time:0.0} s, {x.refused} refused"); }
        yield return Fair("an honest sprint", new Ride()); yield return Fair("a slow ride", new Ride { speed = 5 }); yield return Fair("the shortcut", new Ride { way = Short });
        foreach (int seed in new[] { 1, 2, 3, 4, 5 }) yield return Fair($"200 ms, 60 ms jitter, 5 % loss (draw {seed})", new Ride { delay = 200, jitter = 60, loss = .05f, seed = seed });
        yield return Fair("half of the samples lost", new Ride { loss = .5f, delay = 200 }); yield return Fair("a fall and a respawn", new Ride { fallAt = 5, delay = 100, loss = .05f }); yield return Fair("the shortcut with loss", new Ride { way = Short, loss = .05f, delay = 200 });
        yield return Fair("8 s without a line", new Ride { silentFrom = 2, silentFor = 8 }); yield return Fair("a finish while the line is down", new Ride { silentFrom = 6, silentFor = 20 }); yield return Fair("a clock 6 % behind", new Ride { speed = 10.6f });

        (string, bool, string) Foul(string what, (Outcome how, float along, int refused, float time) x) => ($"Referee: {what} is caught", x.how == Outcome.Invalid, $"{x.how}, {x.along:0} m believed, {x.refused} refused");
        yield return Foul("double speed", Go(new Ride { speed = 20 })); yield return Foul("a teleport to the finish", Go(new Ride { jumpAt = 7 })); yield return Foul("a skipped checkpoint", Go(new Ride { way = Skip }));
        yield return Foul("a finish reported on the way", Go(new Ride(), claimAt: 8)); yield return Foul("a finish time two seconds too good", Go(new Ride(), d => d - 2)); yield return Foul("a finish time from the future", Go(new Ride(), d => d + 5)); yield return Foul("a finish time that is no number", Go(new Ride(), _ => float.NaN));
        { var c = Track(); var t = new Trail(); t.Feed(c, 0, new Vector3(0, .5f, 6), -1, 0, 0); t.Feed(c, .5f, new Vector3(0, .5f, 60), -1, 0, .5f); yield return ("Referee: a teleport gives no metres", t.along < 10 && t.refused == 1, $"{t.along:0.0} m"); yield return ("Referee: a clock far ahead is refused", t.Feed(c, 9, new Vector3(0, .5f, 20), -1, 0, .6f) == Doubt.Clock, ""); }
        { var c = Track(); yield return ("Referee: a second finish changes nothing", Referee.Finish(Outcome.Finished, c, new Trail(), 1, 60) == Outcome.Finished && Referee.Finish(Outcome.Invalid, c, new Trail(), 30, 60) == Outcome.Invalid && Referee.Finish(Outcome.OutOfTime, c, new Trail(), 30, 60) == Outcome.OutOfTime, ""); }

        var legal = new HashSet<(RoomState, RoomState)> { (RoomState.Lobby, RoomState.Loading), (RoomState.Loading, RoomState.Riding), (RoomState.Riding, RoomState.Results), (RoomState.Results, RoomState.Loading), (RoomState.Results, RoomState.Lobby), (RoomState.Riding, RoomState.Lobby), (RoomState.Loading, RoomState.Lobby) };
        var all = (RoomState[])Enum.GetValues(typeof(RoomState)); yield return ("Referee: only the right state changes", all.All(a => all.All(b => Referee.May(a, b) == legal.Contains((a, b)))), "");

        Standing S(Outcome how, float time, float along, byte place = 0) => new() { how = how, time = time, along = along, place = place }; string P(Standing[] t) => string.Join(" ", t.Select(s => s.place));
        var end = new[] { S(Outcome.OutOfTime, 0, 90), S(Outcome.Finished, 31, 99), S(Outcome.Left, 0, 95), S(Outcome.Finished, 31, 99) }; Referee.Rank(end, true); yield return ("Referee: time, then seat, then metres; who left has no place", P(end) == "3 1 0 2", P(end));
        var live = new[] { S(Outcome.Racing, 0, 50, 1), S(Outcome.Racing, 0, 50.3f, 2) }; Referee.Rank(live, false); string near = P(live); live[1].along = 51; Referee.Rank(live, false); yield return ("Referee: side by side the places do not flicker", near == "1 2" && P(live) == "2 1", $"{near}, then {P(live)}");
    }
}
