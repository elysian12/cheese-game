using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;

/// Phase 15, real copies in a real Photon room, beside the races of QaNetRace.cs. QA_LOOKS=1 (netrace, netchaos): all four looks reach every copy, also after a change in the lobby and between two races.
/// Every netwish: what the searching page announces is what starts; QA_NOCHAOS=1: Cheese Chaos is switched off in this copy only. QA_JAM (netquick, the first copy): start = its room never starts, room = there is no room object, freeze = the whole game stands still for 25 s.
public partial class QaProbe
{
    const BindingFlags Hidden15 = BindingFlags.NonPublic | BindingFlags.Instance;
    static readonly Cosmetics.Slot[] Slots = { Cosmetics.Slot.Scarf, Cosmetics.Slot.Cheese, Cosmetics.Slot.Hat, Cosmetics.Slot.Trail };
    /// Everybody else can work out what a rider wears in each round.
    static Cosmetics.Item Outfit(string name, int round, Cosmetics.Slot s) { var l = Cosmetics.All.Where(i => i.slot == s).ToArray(); return l[(Mathf.Max(0, Array.IndexOf(Crew, name)) + 1 + round) % l.Length]; }
    static void Wear15(int round) { foreach (var s in Slots) { var i = Outfit(Name, round, s); Cosmetics.Grant(i); Cosmetics.Wear(i); } }
    static string Wrong(int round) => string.Join("; ", Link.All.SelectMany(l => Slots.Where(s => l.Look(s) != Outfit(l.Name, round, s)).Select(s => $"{l.Name} {l.Look(s).id} for {Outfit(l.Name, round, s).id}")));
    /// What the other riders on the course have been given to wear, and for scarf and cheese the picture really on the model.
    static string WrongShown(int round)
    {
        var told = typeof(Puppet).GetField("looks", Hidden15);
        return string.Join("; ", Link.All.Where(l => l != Link.Mine).SelectMany(l => !l.shown ? new[] { l.Name + " is not shown" } : Slots.Where(s =>
        {
            var want = Outfit(l.Name, round, s); if (((int[])told.GetValue(l.shown.GetComponent<Puppet>()))[(int)s] != Array.IndexOf(Cosmetics.All, want)) return true; if (s > Cosmetics.Slot.Cheese || want.Free) return false;
            string m = s == Cosmetics.Slot.Scarf ? "Mouse" : "Wheel"; return !l.shown.GetComponentsInChildren<Renderer>(true).Any(r => r.sharedMaterial && r.sharedMaterial.name.StartsWith(m) && r.sharedMaterial.GetTexture("_BaseMap") is { } t && t.name == want.picture);
        }).Select(s => $"{l.Name} {s}")));
    }

    IEnumerator LobbyLooks(int n)
    {
        foreach (var s in Slots) Check($"a strange number shows the free {s}", Link.Look(s, 250).Free && Link.Look(s, 250).slot == s && Link.Look(s, Array.FindIndex(Cosmetics.All, i => i.slot != s)).slot == s, "");
        for (int round = 0; round < 2; round++)                                                     // 1: changed while in the room
        {
            Wear15(round); yield return Wait(() => Link.All.Count == n && Wrong(round) == "", 8, $"looks {round}: all four of everybody have arrived"); if (Wrong(round) is { Length: > 0 } w) Line("looks|" + w);
            Mark($"looks{round}_{Me}"); yield return Wait(() => Directory.GetFiles(Dir, $"looks{round}_?").Length >= n, 20);
        }
    }

    IEnumerator RaceLooks()
    {
        for (int round = 1; round < 3; round++)
        {
            int was = round == 1 ? 0 : Net.It.Ridden; yield return Wait(() => Net.Riding && Net.It.Ridden != was && Net.Clock > 4 && !Curtain.Busy, 90); if (!Net.Riding || Net.It.Ridden == was) yield break;
            yield return Wait(() => WrongShown(round) == "", 4, $"race {round}: the others wear what they chose"); if (WrongShown(round) is { Length: > 0 } w) Line("looks|" + w);
            if (round == 2) yield break; yield return Wait(() => Race.Settled || !Net.Riding, 180); if (!Net.Riding) yield break; Wear15(2);
        }
    }

    // ---------- quick match: what is announced ----------
    IEnumerator Announced()
    {
        Check("rules of the announcement", Net.Leaning(1, 1, true, false, .1f) == Lean.Even && Net.Leaning(0, 1, true, false, .9f) == Lean.Chaos && Net.Leaning(2, 1, true, false, 0) == Lean.Classic && Net.Leaning(0, 3, false, false, 0) == Lean.SureClassic && Net.Leaning(0, 3, false, true, 0) == Lean.SureClassic && Net.Leaning(1, 1, true, true, .1f) == Lean.SureChaos && Net.Leaning(1, 1, true, true, .9f) == Lean.SureClassic, "");
        Check("the next room can be worked out", RoomCode.After("ABCDE9") == "ABCDEA" && RoomCode.After("ABCDEA") == "ABCDEB", "");
        var was = Lean.Open; string words = ""; float sureAt = 0; while (!Net.Searching) yield return null;
        while (!Net.Riding)
        {
            var room = Room.It; string t = U && U.rooms.search.Shown ? U.rooms.search.GetComponent<Search>().detail.text : words;
            if (room && room.State == RoomState.Lobby && (room.Lean != was || t != words)) { if (room.Lean != was) sureAt = room.Lean >= Lean.SureClassic ? Time.realtimeSinceStartup : 0; was = room.Lean; words = t; Line(N($"lean|{Net.Searched:0.0}|{was}|{Net.StartsIn:0.0}|{words}")); }
            yield return null;
        }
        if (!Room.It) yield break; bool chaos = Room.It.Chaos; Check("the race is the one announced last", Room.It.Lean == (chaos ? Lean.SureChaos : Lean.SureClassic) && (was < Lean.SureClassic || was == Room.It.Lean), $"{was}, then {Room.It.Lean}, race {(chaos ? "chaos" : "classic")}");
        Check("the page promised nothing else", !words.Contains(chaos ? "will be a Classic" : "will be Cheese"), words); Line(N($"announced|{was}|{(sureAt > 0 ? Time.realtimeSinceStartup - sureAt : 0):0.0}"));
    }

    /// As in a store build whose Firebase has everything but Cheese Chaos in quick match.
    IEnumerator NoChaos() { Net.hopAfter = 60; while (true) { var c = RemoteConfigService.Now; c.online = c.quick = c.racing = true; c.chaosQuick = false; Net.open = false; yield return null; } }

    // ---------- quick match: a room that does not work ----------
    bool jammed;
    IEnumerator Jam(string kind, int n)
    {
        while (!(Room.It && Room.It.Mine)) yield return null; string bad = Which; Line($"jam|{kind}|{bad}"); var start = typeof(Net).GetField("startAt", Hidden15); var orphan = typeof(Net).GetField("orphan", Hidden15); bool met = false;
        while (Which == bad || Which == "-" && !met)
        {
            if (Net.Now == Net.Phase.In && Net.It.Runner.SessionInfo.PlayerCount > 1) { met = true; Net.hopAfter = 3; }
            if (kind == "start") start.SetValue(Net.It, 0d);
            if (kind == "room" && met) { orphan.SetValue(Net.It, -999f); if (Room.It && Room.It.Mine) Net.It.Runner.Despawn(Room.It.Object); }
            if (kind == "freeze" && Net.Found >= n) { Line(N($"frozen|{Net.StartsIn:0.0}")); System.Threading.Thread.Sleep(25000); jammed = true; yield break; }
            yield return null;
        }
        Line(N($"jam over|{Net.Searched:0.0}|{Net.restarts}"));
    }
}
