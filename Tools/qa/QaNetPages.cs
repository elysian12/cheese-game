using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;

/// Phase 13: the new pages, pressed like a finger would. QA_MODE=netwalk: every page is photographed and checked at this window's size. netfilm: a whole race found by quick match, filmed by every copy itself. Started by walk13.py and film13.py.
public partial class QaProbe
{
    /// By the pages: "Ride together" in the menu, then quick match.
    IEnumerator ToTogether() { var o = U.rooms; yield return Ready(U.menu); yield return Do("menu: ride together", o.entry, () => o.together.Ready); }
    IEnumerator LeaveByPage(string what, Component button) { var ask = U.question.GetComponentInParent<UiScreen>(); yield return Do(what, button, () => Net.Now == Net.Phase.Off || ask.Ready); if (Net.Now != Net.Phase.Off && ask.Ready) Tap(U.yes); yield return Wait(() => Net.Now == Net.Phase.Off && U && U.menu.Ready && !Curtain.Busy, 15, what + ": back in the menu"); }

    IEnumerator NetWalk()
    {
        yield return Prepare(); int n = int.Parse(Env("QA_PLAYERS", "4")); bool host = Env("QA_ROLE") == "host", quick = Env("QA_DO") != "friend"; Unplayed(); Played(5); yield return ToMenu(); Line($"# {Name} {Screen.width}x{Screen.height}"); yield return Barrier(n); yield return ToTogether(); var o = U.rooms; yield return Look("mode_selection", o.together);
        if (quick)
        {
            var s = o.search.GetComponent<Search>(); int nobody = 0; Net.Nobody += () => nobody++; string pool = Env("QA_POOL", "walk"); Net.pool = pool + Name; Net.lonelyAfter = 7;
            yield return Do("quick match", o.quick, () => o.search.Ready); yield return Wait(() => Net.Now == Net.Phase.In, 25, "in an own room"); yield return Look("searching_alone", o.search); yield return Wait(() => nobody > 0, 25, "nobody there"); yield return Look("nobody_there", o.search); yield return Do("keep looking", s.keep, () => Net.Searching && !s.keep.isActiveAndEnabled); yield return Wait(() => nobody > 1, 25, "nobody again");
            yield return Do("stop looking", s.stop, () => Net.Now == Net.Phase.Off); yield return Wait(() => !Curtain.Busy && (U.menu.Ready || o.together.Ready || LevelFlow.It), 10); Line($"after stop: {(LevelFlow.It ? "a level alone" : o.together.Ready ? "mode selection" : "menu")}");
            if (LevelFlow.It) { yield return ToMenu(); o = U.rooms; } if (!o.together.Ready) yield return ToTogether(); Net.lonelyAfter = 30; yield return Do("quick match, cancel", o.quick, () => o.search.Ready); s = o.search.GetComponent<Search>(); yield return Do("cancel", s.cancel, () => Net.Now == Net.Phase.Off && !o.search.Shown); if (!o.together.Ready) yield return ToTogether();
            Mark("ready" + Me); yield return Wait(() => Directory.GetFiles(Dir, "ready?").Length >= n, 60, "all through the first part"); Net.pool = pool; yield return Sleep(Me < 2 ? Me * 1.5f : 0); if (Me >= 2) { yield return Wait(() => File.Exists($"{Dir}/two"), 40); yield return Sleep(Me - 2); }
            yield return Do("quick match for real", o.quick, () => o.search.Ready); yield return Wait(() => Net.Found >= 2, 45, "another rider found"); yield return Look("searching_with_riders", o.search); Mark("two"); yield return Wait(() => Net.Riding, 60, "race found"); Line($"riders {Net.Found}");
        }
        else
        {
            if (host) { Tap(o.open); yield return Ready(o.create); while (o.pick.At != 0) { Tap(o.pick.prev); yield return null; } Tap(o.seats[0]); Tap(o.go); yield return Wait(() => o.lobby.Ready && Room.It && Link.Mine, 25, "room open"); File.WriteAllText($"{Dir}/code", Net.Code); }
            else { Tap(o.enter); yield return Ready(o.join); yield return Wait(() => File.Exists($"{Dir}/code"), 40); foreach (char c in File.ReadAllText($"{Dir}/code")) { Tap(o.keys[RoomCode.Letters.IndexOf(c)]); yield return null; } Tap(o.enterCode); yield return Wait(() => o.lobby.Ready && Room.It && Link.Mine, 25, "in the room"); }
            var lobby = o.lobby.GetComponent<Lobby>(); yield return Wait(() => Link.All.Count == 2, 40, "two in the lobby"); yield return Sleep(.5f); yield return Look("lobby_ride_together", o.lobby); Mark("seen" + Me); yield return Wait(() => Directory.GetFiles(Dir, "seen?").Length >= 2, 30);
            if (host) { Check("rooms start as ride together", !Room.It.Race, ""); yield return Do("choose ride together", lobby.ride, () => !Room.It.Race); yield return Do("choose race", lobby.race, () => Room.It.Race); } else { yield return Wait(() => Room.It.Race, 15, "the host's choice arrives"); Check("guest cannot choose", !lobby.race.isActiveAndEnabled && lobby.modeCard.activeInHierarchy, ""); }
            yield return Look("lobby_race", o.lobby); Mark("chosen" + Me); yield return Wait(() => Directory.GetFiles(Dir, "chosen?").Length >= 2, 30); if (host) { yield return Wait(() => lobby.main.interactable, 15, "guest ready"); yield return Do("start", lobby.main, () => LevelFlow.It, 15); } else yield return Do("ready", lobby.main, () => Link.Mine.Ready);
        }
        yield return Wait(() => LevelFlow.It && !Curtain.Busy, 30, "level there"); o = U.rooms; var r = R; yield return Wait(() => Net.Clock > -1.2f, 30); yield return Photo($"{Name}_countdown"); yield return Wait(() => !r.hold, 20, "go"); r.gameObject.AddComponent<Driver>().stuck = EnvF("QA_STUCK"); yield return Sleep(6); AuditHud("race_hud"); Audit("race place and rivals", U.hud.race); Check("place in the picture", Within(Of(U.hud.race), SafeArea.Now) && U.hud.place.isActiveAndEnabled && U.hud.place.text != "", U.hud.place.text); yield return Photo($"{Name}_race_hud"); Check("no ads in a race", AdPlacementManager.Multiplayer, "");
        yield return Wait(() => Race.Left >= 0 || r.finished, 100, "somebody is home"); yield return Sleep(.5f); if (!r.finished) { Check("finish window shown", U.hud.closing.gameObject.activeInHierarchy && Within(Of(U.hud.closing), SafeArea.Now), ""); yield return Photo($"{Name}_finish_window"); }
        yield return Wait(() => o.watch.Ready || o.podium.Shown || Race.Settled, 60);
        if (o.watch.Ready) { var w = o.watch.GetComponent<Spectate>(); yield return Look("watching", o.watch); var before = Race.Watched; if (Race.Rows.Count(x => !x.mine && x.how == Outcome.Racing && x.link) > 1) yield return Do("watch the next one", w.next, () => Race.Watched && Race.Watched != before); else Line("watch: only one rider left, next not pressed"); } else Line("watch: this copy was the last one, no spectator page");
        yield return Wait(() => o.podium.Ready, 90, "podium"); yield return Sleep(1.2f); yield return Look($"podium_{n}_riders", o.podium); var p = o.podium.GetComponent<Podium>(); Check("every rider is on the results", Race.Rows.Count == n, $"{Race.Rows.Count}");
        if (quick) { if (Me == 3) yield return Sleep(6); else { yield return Do("race again?", p.again, () => Race.Voted); yield return Sleep(1); yield return Look("rematch_vote", o.podium); } yield return LeaveByPage("podium: leave", p.leave); }
        else if (Env("QA_END") == "back") { if (host) { yield return Do("back to the room", p.back, () => U && U.rooms.lobby.Ready && !Curtain.Busy, 12); yield return Look("lobby_after_race", U.rooms.lobby); } else yield return Sleep(5); yield return Away(); }
        else { int ride = Net.It.Ridden; if (!host) yield return Sleep(3); yield return Do("race again?", p.again, () => Race.Voted || Net.It.Ridden != ride); if (host) yield return Look("rematch_vote", o.podium); yield return Wait(() => LevelFlow.It && Net.Riding && Net.It.Ridden != ride && !Curtain.Busy, 40, "rematch has begun"); yield return Sleep(1); yield return Away(); }
    }

    IEnumerator NetFilm()
    {
        yield return Prepare(); int n = int.Parse(Env("QA_PLAYERS", "4")); Unplayed(); Played(10); yield return ToMenu(); Net.pool = Env("QA_POOL", "film"); void At(string s) => Line(N($"at|{s}|{Utc:0.000}")); Race.PlaceChanged += (a, b) => At($"place {a} to {b}"); StartCoroutine(Roll()); yield return Barrier(n); At("start"); yield return Sleep(1.2f);
        var o = U.rooms; Tap(o.entry); yield return Ready(o.together); yield return Sleep(1.6f + Me * 1.2f); At("press"); yield return Do("quick match", o.quick, () => o.search.Ready || Net.Riding); yield return Wait(() => Net.Found == n, 60, "all found"); At("full"); Line($"name|{(Link.Mine ? Link.Mine.Name : Name)}"); yield return Wait(() => LevelFlow.It && !Curtain.Busy, 40, "level there"); At("level"); o = U.rooms;
        var r = R; yield return Wait(() => !r.hold, 40, "go"); At("go"); r.gameObject.AddComponent<Driver>(); yield return Wait(() => r.finished, 150, "finished"); At("finished"); if (o.watch.Shown || Race.Watched) At("watching"); yield return Wait(() => o.watch.Ready || o.podium.Shown, 20); if (o.watch.Ready) At("watching"); yield return Wait(() => o.podium.Ready, 120, "podium"); At("podium"); yield return Sleep(6 + Me * .9f); At("vote"); Tap(o.podium.GetComponent<Podium>().again); int ride = Net.It.Ridden;
        yield return Wait(() => Net.Riding && Net.It.Ridden != ride && LevelFlow.It && !Curtain.Busy, 40, "rematch"); At("rematch"); r = R; yield return Wait(() => !r.hold, 30, "go again"); At("go again"); r.gameObject.AddComponent<Driver>(); yield return Sleep(5); At("end"); rolling = false; yield return Away();
    }
}
