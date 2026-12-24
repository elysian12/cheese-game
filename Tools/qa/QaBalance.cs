using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;

/// Cheese Chaos on the real levels with the real ride and the real PowerReferee, without a network and much faster than real time.
/// QA_MODE=balance: four test pilots of different skill race again and again, with and without powers. A SIMULATION WITH BOTS, no human ever played these races. QA_RACES a level and kind (20), QA_LEVELS=1,2,3.
/// QA_MODE=powerlevel: every level alone: where traps may lie, what a Turbo Roll could skip, how often a gust means a fall.
/// Not in it: delay, others in the way, and what people think up.
public partial class QaProbe
{
    /// react, jitter, aim as in QaPlay.cs; pace: seconds of sprint in 14.
    class Skill { public string name; public float react, jitter, aim, pace; public Skill(string name, float react, float jitter, float aim, float pace) { (this.name, this.react, this.jitter, this.aim, this.pace) = (name, react, jitter, aim, pace); } }
    static readonly Skill[] skills = { new("practised", .16f, .025f, .05f, 4.5f), new("average", .22f, .045f, .09f, 3.5f), new("average", .22f, .045f, .09f, 3.5f), new("newcomer", .3f, .07f, .14f, 2.5f) };
    static readonly Skill pilot = new("pilot", 0, 0, 0, 0);                                    // AutoPlay itself: never late, never wrong
    static int[] LevelList => Env("QA_LEVELS") is { Length: > 0 } s ? s.Split(',').Select(int.Parse).ToArray() : Enumerable.Range(1, 10).ToArray();

    /// Other numbers without another build: QA_GUST=.4 (PowerReferee.FullGust, larger is softer, 0 the wind of Phase 14), QA_TURN=20,45,1 (FullTurn, NoTurn, Lead), QA_EASE=0 (Turbo Roll as in Phase 14). Only for these two modes.
    void Knobs() { PowerReferee.FullGust = Num("QA_GUST", PowerReferee.FullGust); if (Env("QA_TURN") is { Length: > 0 } s) { var t = s.Split(',').Select(x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray(); (PowerReferee.FullTurn, PowerReferee.NoTurn) = (t[0], t[1]); if (t.Length > 2) PowerReferee.Lead = t[2]; } Line(N($"# full gust {PowerReferee.FullGust}, turbo eased from {PowerReferee.FullTurn} to {PowerReferee.NoTurn} degrees, {PowerReferee.Lead} s ahead{(Env("QA_EASE") == "0" ? ", easing OFF" : "")}")); }

    CheeseRider mould; Moving[] movers; SlidingDeck[] slides; Course way; Platform[] decks;
    IEnumerator Mould(int level)
    {
        SceneManager.LoadScene($"Level_{level:00}"); yield return null; yield return null; var r = R; var box = new GameObject("Mould"); box.SetActive(false); mould = Instantiate(r, box.transform); mould.enabled = true; mould.hold = true;
        foreach (var c in mould.GetComponentsInChildren<MonoBehaviour>(true)) if (c is KeyboardInput or TouchInput or Haptics or Coach or AutoPlay) DestroyImmediate(c); else if (c != mould) c.enabled = false;
        r.cam.GetComponent<RideCamera>().enabled = false; r.gameObject.SetActive(false); way = Course.Read(); movers = FindObjectsByType<Moving>(); decks = FindObjectsByType<Platform>();
        slides = FindObjectsByType<SlidingDeck>().OrderBy(d => d.Home.z).ThenBy(d => d.Home.x).ToArray();                     // numbered as in Together.Enter
    }

    /// Riders on that level. They do not touch each other, as in a real room.
    class Crowd
    {
        public readonly CheeseRider[] r; public readonly AutoPlay[] bot; public readonly Seen[] seen = new Seen[Room.Most]; public readonly PowerReferee p; public readonly List<Act> acts = new(); public Action<Act> told; public float clock; public int tick = -1;
        readonly QaProbe q; readonly Skill[] who; readonly Player[] hands; readonly int[] fell, warned; readonly float[] held, wait, turn; readonly int seed; readonly Vector2[] free;
        public readonly float[] home; public readonly int[] slipTicks; public bool will = true, dash;                     // dash: sprints wherever the way ahead is straight, over every edge as well

        public Crowd(QaProbe q, CheeseRider[] r, Skill[] who, int seed, PowerReferee p)
        {
            this.q = q; this.r = r; this.who = who; this.seed = seed; this.p = p; int n = r.Length; bot = new AutoPlay[n]; hands = new Player[n]; fell = new int[n]; warned = new int[n]; held = new float[n]; wait = new float[n]; turn = new float[n]; home = new float[n]; slipTicks = new int[n]; free = new Vector2[n]; var rnd = new System.Random(seed); var lane = Enumerable.Range(0, n).OrderBy(_ => rnd.Next()).ToArray();
            for (int i = 0; i < n; i++)
            {
                r[i].enabled = false; r[i].hold = false; r[i].fair = true; r[i].settings = r[i].presets.First(x => x.name == "Ride_Balanced"); r[i].Place(new Vector3(n == 1 ? 0 : (lane[i] - 1.5f) * .95f, 0, 0)); bot[i] = r[i].gameObject.AddComponent<AutoPlay>(); bot[i].enabled = false; bot[i].Setup(); bot[i].side = 0; hands[i] = Someone(i); turn[i] = (float)rnd.NextDouble() * 14; home[i] = -1;
                for (int k = 0; k < i; k++) Physics.IgnoreCollision(r[i].GetComponent<CharacterController>(), r[k].GetComponent<CharacterController>());
            }
        }
        Player Someone(int i) => new(r[i], bot[i], seed * 31 + i * 1009 + r[i].falls * 7919, who[i].react, who[i].jitter, who[i].aim);
        public bool Racing(int i) => i < r.Length && home[i] < 0;
        public float Along(int i) => seen[i].along;

        public void Step(float dt)
        {
            for (int i = 0; i < r.Length; i++)
            {
                if (!Racing(i)) continue; var x = r[i]; var b = bot[i]; if (x.falls != fell[i]) { fell[i] = x.falls; hands[i] = Someone(i); }
                if (x.floor) b.at = b.Where(x.floor); if (who[i].react > 0) hands[i].Drive(dt); else b.Drive();
                float edge = Edge(i); if (x.grounded && !x.input.brake && edge > 10 && Straight(i) && Mathf.Repeat(clock + turn[i], 14) < who[i].pace) x.input.sprint = true; if (dash && x.grounded && !x.input.brake && Straight(i)) x.input.sprint = true;
                if (p != null) { x.turbo = p.hands[i].turboTo > tick ? p.rules.turboSpeed : 1; x.ease = x.turbo > 1 ? Ease(i) : 1; x.grip = p.hands[i].slipTo > tick ? p.rules.grip : 1; }
                foreach (var m in q.movers) m.At(x.clock);                                    // the decks as this rider left them: each one carries them on by itself
                x.Advance(dt); if (x.finished) home[i] = x.runTime;
            }
            clock += dt; while (clock * PowerReferee.Rate >= tick + 1) Judge();
        }
        public float Edge(int i) => bot[i].at + 1 < bot[i].course.Length && bot[i].Gap(bot[i].at + 1) > 0 ? bot[i].ToEdge() : 99;
        public bool Straight(int i) => Mathf.Abs(bot[i].Error(8)) < .12f;

        /// As in Chaos.Ride, for the whole ride of this frame.
        public float Ease(int i) { if (!easing) return 1; var x = r[i]; int deck = x.floor && x.floor.slider ? Array.IndexOf(q.slides, x.floor.slider) : -1; return PowerReferee.Ease(q.way, x.transform.position - (deck >= 0 ? q.slides[deck].Offset(x.clock) : Vector3.zero), deck, x.transform.eulerAngles.y, x.speed); }
        static readonly bool easing = Env("QA_EASE") != "0";

        void Judge()
        {
            tick++; for (int i = 0; i < r.Length; i++) { var was = seen[i]; seen[i] = See(i, was); }
            for (int i = 0; i < r.Length; i++) seen[i].place = 1 + Enumerable.Range(0, r.Length).Count(k => k != i && Before(k, i));
            if (p == null) return; for (int i = 0; will && i < r.Length; i++) if (Racing(i)) Use(i);
            p.Step(tick, seen); foreach (var a in p.news) { acts.Add(a); if (a.deal == Deal.Hit && a.power == Power.Wind && a.to >= 0) r[a.to].Blow(Mathf.Sign(a.way) * p.rules.push, Mathf.Abs(a.way) / 100f); if (a.deal is Deal.NoTarget or Deal.NoRoom && a.from >= 0) wait[a.from] = clock + .5f; told?.Invoke(a); } p.news.Clear();
            for (int i = 0; i < r.Length; i++) if (Racing(i) && p.hands[i].slipTo > tick) slipTicks[i]++;
        }
        bool Before(int a, int b) => home[a] >= 0 ? home[b] < 0 || home[a] < home[b] : home[b] < 0 && (seen[a].along > seen[b].along || seen[a].along == seen[b].along && a < b);
        /// As Link reports it: on a sliding deck as if that stood in its middle.
        Seen See(int i, Seen was)
        {
            var x = r[i]; int deck = x.floor && x.floor.slider ? Array.IndexOf(q.slides, x.floor.slider) : -1; Vector3 at = x.transform.position - (deck >= 0 ? q.slides[deck].Offset(x.clock) : Vector3.zero);
            return new Seen { racing = Racing(i), grounded = x.grounded, toppled = x.Toppled, critical = x.balance.State == BalanceState.Critical, at = at, yaw = x.transform.eulerAngles.y, speed = x.speed, along = q.way.Along(at, tick > 0 ? was.along : -1, out _), deck = deck, falls = x.falls, press = was.press, pressedAt = was.pressedAt, presses = was.presses };
        }
        void Use(int i)
        {
            var h = p.hands[i]; if (h.windAt == 0) warned[i] = 0; else if (warned[i] == 0) warned[i] = tick; if (h.holds == Power.None) { held[i] = clock; return; } if (clock < wait[i] || h.asked != seen[i].press) return;
            float behind = 999; bool target = false, near = false; for (int k = 0; k < r.Length; k++) { if (k == i || !Racing(k)) continue; float d = seen[i].along - seen[k].along; if (d > 0) behind = Mathf.Min(behind, d); if (Mathf.Abs(d) < 15) near = true; if (d < 0 && -d < p.rules.range && p.hands[k].safeTo <= tick && p.hands[k].windAt == 0 && seen[k].grounded) target = true; }
            if (QaWill.Wants(h.holds, clock - held[i], target, behind, warned[i] > 0 && tick - warned[i] > who[i].react * PowerReferee.Rate, Edge(i), Straight(i), near)) { seen[i].press++; seen[i].pressedAt = tick; seen[i].presses = h.holds; }
        }
        public void Clear() { foreach (var x in r) if (x) DestroyImmediate(x.gameObject); }
    }
    CheeseRider[] Cast(int n) => Enumerable.Range(0, n).Select(_ => { var x = Instantiate(mould); x.hold = true; return x; }).ToArray();      // the caller waits a frame: Start

    // ---------- races ----------
    class Tally { public int received, used, hit, blocked, spared, kept, gone, falls, change, changes; }
    IEnumerator BalanceRaces()
    {
        const float dt = 1 / 60f; int races = (int)Num("QA_RACES", 20); var began = System.Diagnostics.Stopwatch.StartNew(); Knobs(); Line("# SIMULATION WITH BOTS. Real levels, ride and power rules, but test pilots instead of people, no network, no delay. It says nothing about fun.");
        var perRider = new StringBuilder("level;kind;race;rider;skill;place;finished;time;falls;received;used;hits_taken;slippery_share;last_used\n"); var perPower = new StringBuilder("level;race;tick;power;by;skill;result;to;place_then;place_5s_later;victim_fell_within_3s\n");
        var sum = new Dictionary<Power, Tally>(); foreach (Power w in Enum.GetValues(typeof(Power))) sum[w] = new Tally(); var best = new int[2]; var count = new int[2]; var times = new[] { new List<float>(), new List<float>() }; var falls = new float[2]; var ridden = new float[2]; var under = 0f; var last = new Dictionary<Power, (int n, int won)>(); var had = new Dictionary<Power, (int n, int won)>(); var wonBySkill = new Dictionary<(int, string), int>(); var byLevel = new List<string>(); int unfinished = 0; var changesOfLead = new int[2];

        foreach (int level in LevelList)
        {
            yield return Mould(level); var here = new[] { new List<float>(), new List<float>() }; var hereBest = new int[2]; int hereHits = 0, hereFalls = 0;
            for (int k = 0; k < races; k++) foreach (int kind in new[] { 0, 1 })                    // the same seed with and without powers
            {
                var riders = Cast(4); yield return null; int seed = level * 1000 + k; var dice = new System.Random(seed); var p = kind == 1 ? new PowerReferee { rules = QaPowers.Usual(), course = way, dice = () => (float)dice.NextDouble() } : null; p?.Reset(p.rules); var c = new Crowd(this, riders, skills, seed, p);
                var received = new int[4, 5]; var lastUsed = new Power[4]; var used = new int[4]; var taken = new int[4]; var hitAt = new int[4]; var hitBy = new Power[4]; var fellFrom = new List<(Power w, int to, int tick)>(); var watch = new List<(Power w, int by, int place, int tick)>(); var attacks = new List<(Act a, int by)>(); int lead = -1;
                for (int i = 0; i < 4; i++) { int me = i; hitAt[i] = -999; riders[i].Happened += (e, _) => { if (e is not (RideEvent.Topple or RideEvent.Fall)) return; if (c.tick - hitAt[me] <= 96) { fellFrom.Add((hitBy[me], me, hitAt[me])); hitAt[me] = -999; } }; }
                c.told = a =>
                {
                    var t = sum[a.power]; int by = a.from, to = a.to; if (a.deal == Deal.Received) { int me = to >= 0 ? to : by; received[me, (int)a.power]++; t.received++; }
                    if (a.deal is Deal.Used) { t.used++; used[by]++; lastUsed[by] = a.power; watch.Add((a.power, by, c.seen[by].place, a.tick)); }
                    if (a.deal == Deal.Hit) { t.hit++; taken[to]++; hitAt[to] = a.tick; hitBy[to] = a.power; attacks.Add((a, by)); } if (a.deal == Deal.Blocked) { t.blocked++; attacks.Add((a, by)); } if (a.deal == Deal.Spared) { t.spared++; attacks.Add((a, by)); } if (a.deal is Deal.NoTarget or Deal.NoRoom) t.kept++; if (a.deal == Deal.Expired && a.power == Power.Slippery) t.gone++;
                };
                float first = -1; while (c.clock < 240 && Enumerable.Range(0, 4).Any(c.Racing) && (first < 0 || c.clock < first + 30))
                {
                    c.Step(dt); if (first < 0 && c.home.Any(h => h >= 0)) first = c.clock; for (int w = watch.Count - 1; w >= 0; w--) if (c.tick >= watch[w].tick + 160) { var x = watch[w]; sum[x.w].change += x.place - c.seen[x.by].place; sum[x.w].changes++; perPower.AppendLine(N($"{level};{k};{x.tick};{x.w};{x.by};{skills[x.by].name};used;;{x.place};{c.seen[x.by].place};")); watch.RemoveAt(w); }
                    int now = Enumerable.Range(0, 4).First(i => c.seen[i].place == 1); if (lead >= 0 && now != lead) changesOfLead[kind]++; lead = now;
                }
                foreach (var (w, _, _) in fellFrom) sum[w].falls++; foreach (var (a, by) in attacks) perPower.AppendLine(N($"{level};{k};{a.tick};{a.power};{by};{(by >= 0 ? skills[by].name : "")};{a.deal};{a.to};;;{(a.deal == Deal.Hit && fellFrom.Any(f => f.to == a.to && f.tick == a.tick) ? 1 : 0)}"));
                var order = Enumerable.Range(0, 4).OrderBy(i => c.home[i] < 0 ? 1e6f - c.Along(i) : c.home[i]).ToArray(); count[kind]++; if (order[0] == 0) { best[kind]++; hereBest[kind]++; } wonBySkill[(kind, skills[order[0]].name)] = wonBySkill.GetValueOrDefault((kind, skills[order[0]].name)) + 1;
                for (int i = 0; i < 4; i++)
                {
                    int place = Array.IndexOf(order, i) + 1; bool won = place == 1; float t = c.home[i] < 0 ? c.clock : c.home[i]; if (c.home[i] >= 0) { times[kind].Add(t); here[kind].Add(t); } else unfinished++; falls[kind] += riders[i].falls; ridden[kind] += t; float share = c.slipTicks[i] / 32f / t; if (kind == 1) { under += c.slipTicks[i] / 32f; hereHits += taken[i]; }
                    if (kind == 1) { if (lastUsed[i] != Power.None) { var x = last.GetValueOrDefault(lastUsed[i]); last[lastUsed[i]] = (x.n + 1, x.won + (won ? 1 : 0)); } for (int w = 1; w < 5; w++) if (received[i, w] > 0) { var x = had.GetValueOrDefault((Power)w); had[(Power)w] = (x.n + 1, x.won + (won ? 1 : 0)); } }
                    perRider.AppendLine(N($"{level};{(kind == 1 ? "chaos" : "classic")};{k};{i};{skills[i].name};{place};{(c.home[i] >= 0 ? 1 : 0)};{t:0.00};{riders[i].falls};{Enumerable.Range(1, 4).Sum(w => received[i, w])};{used[i]};{taken[i]};{share:0.000};{lastUsed[i]}"));
                }
                hereFalls += fellFrom.Count; c.Clear();
            }
            byLevel.Add(N($"level {level}: median finish {Mid(here[0]):0.0} s classic, {Mid(here[1]):0.0} s chaos; best pilot wins {hereBest[0]} and {hereBest[1]} of {races}; {hereHits / (float)races:0.0} hits a race, {hereFalls} falls after {hereHits} hits")); File.WriteAllText($"{Out}/balance_riders.csv", perRider.ToString()); File.WriteAllText($"{Out}/balance_powers.csv", perPower.ToString()); Line(byLevel[^1]);
        }

        Line(N($"# {count[0]} classic and {count[1]} chaos races, {LevelList.Length} levels, {began.Elapsed.TotalSeconds:0} s of computing, {unfinished} riders not home within the window")); Line("power | received | used | hits | blocked | spared | pressed without target or room | trap expired | falls within 3 s of a hit | places won 5 s after use, mean");
        foreach (var w in new[] { Power.Slippery, Power.Wind, Power.Shield, Power.Turbo }) { var t = sum[w]; Line(N($"{w} | {t.received} | {t.used} | {t.hit} | {t.blocked} | {t.spared} | {t.kept} | {t.gone} | {t.falls} ({100f * t.falls / Mathf.Max(1, t.hit):0} % of hits) | {t.change / (float)Mathf.Max(1, t.changes):+0.00;-0.00}")); }
        Line(N($"for comparison, falls in any 3 s of riding: {300 * falls[0] / ridden[0]:0.0} % classic, {300 * falls[1] / ridden[1]:0.0} % chaos")); Line("won when this was the last power used (25 % is even): " + string.Join(", ", last.OrderBy(x => x.Key).Select(x => N($"{x.Key} {100f * x.Value.won / x.Value.n:0} % of {x.Value.n}")))); Line("won when received at least once: " + string.Join(", ", had.OrderBy(x => x.Key).Select(x => N($"{x.Key} {100f * x.Value.won / x.Value.n:0} % of {x.Value.n}"))));
        foreach (int kind in new[] { 0, 1 }) Line(N($"{(kind == 0 ? "classic" : "chaos")}: best pilot wins {100f * best[kind] / Mathf.Max(1, count[kind]):0} %, by skill {string.Join(", ", wonBySkill.Where(x => x.Key.Item1 == kind).Select(x => $"{x.Key.Item2} {x.Value}"))} (two riders are average); finish median {Mid(times[kind]):0.0} s; {falls[kind] / count[kind]:0.0} falls and {changesOfLead[kind] / (float)count[kind]:0.0} changes of the lead a race")); Line(N($"share of riding time on slippery cheese: {100 * under / Mathf.Max(1, ridden[1]):0.0} %"));
        // limits set before the first run: they say "look at this", not "this is fun"
        var wins = last.Where(x => x.Value.n >= 30).Select(x => 100f * x.Value.won / x.Value.n).ToArray(); Check("Balance (bots): no power wins more than 40 % or less than 12 % of the races it ends", wins.Length > 0 && wins.Max() <= 40 && wins.Min() >= 12, string.Join(" ", wins.Select(x => N($"{x:0}"))));
        foreach (var w in new[] { Power.Slippery, Power.Wind }) Check($"Balance (bots): fewer than half of the {w} hits end in a fall", sum[w].hit > 0 && sum[w].falls * 2 < sum[w].hit, $"{sum[w].falls} of {sum[w].hit}"); Check("Balance (bots): skill still counts, the best pilot wins more than its share", best[1] > .25f * count[1], $"{best[1]} of {count[1]}"); Check("Balance (bots): every power is used", new[] { Power.Slippery, Power.Wind, Power.Shield, Power.Turbo }.All(w => sum[w].used > 0), "");
    }
    static float Mid(List<float> l) { if (l.Count == 0) return 0; var s = l.OrderBy(x => x).ToList(); return s[s.Count / 2]; }

    // ---------- every level alone ----------
    IEnumerator PowerLevel()
    {
        const float dt = 1 / 60f; int allHits = 0, allFalls = 0; Knobs();
        foreach (int level in LevelList)
        {
            yield return Mould(level); string L = $"Level {level}: ";
            // 1. one plain ride written down, then replayed: a trap at every quarter of a second of it (not more than four lie at once, the room has places for eight)
            var c = new Crowd(this, Cast(1), new[] { pilot }, 1, null); yield return null; var ride = new List<Seen>(); while (c.home[0] < 0 && c.clock < 200) { c.Step(dt); while (ride.Count <= c.tick) ride.Add(c.seen[0]); } bool done = c.home[0] >= 0; float plain = c.home[0]; c.Clear(); Check(L + "the pilot gets round", done, N($"{plain:0.0} s"));
            int laid = 0, no = 0, gates = 0; float end = 99, free = 99, back = 0; var bad = new List<string>();
            for (int off = 0; off < 64; off += 8)
            {
                var p = new PowerReferee { rules = QaPowers.Usual(), course = way, dice = () => .5f }; p.Reset(p.rules); var seen = new Seen[Room.Most]; int press = 0;
                for (int t = 0; t < ride.Count; t++)
                {
                    seen[0] = ride[t]; seen[0].place = 1; if (t % 64 == off) { p.hands[0].holds = Power.Slippery; press++; } seen[0].press = press; seen[0].pressedAt = t; seen[0].presses = Power.Slippery; p.Step(t, seen);
                    foreach (var a in p.news) { if (a.deal == Deal.NoRoom) no++; if (a.deal != Deal.Used) continue; laid++; var trap = p.traps.OrderByDescending(x => x.id).First(); back = Mathf.Max(back, ride[t].along - way.Along(trap.at, -1, out _)); Look(trap); }
                    p.news.Clear();
                }
            }
            void Look(Trap t)
            {
                Platform on = null; Vector3 q = default; float near = 1; foreach (var d in decks) { Vector3 at = d.slider ? d.slider.Home : d.transform.position, l = Quaternion.Inverse(d.transform.rotation) * (t.at - at); if (Mathf.Abs(l.x) <= d.width / 2 && Mathf.Abs(l.z) <= d.length / 2 && Mathf.Abs(l.y) < near) { near = Mathf.Abs(l.y); on = d; q = l; } }
                if (!on) { bad.Add("beside every deck"); return; } if (on.checkpoint || on.finish || on.index == 0) bad.Add($"on {on.name}, a checkpoint, start or finish"); if (on.gate) { gates++; if (q.z < 2.49f) bad.Add(N($"{q.z:0.0} m from the middle of {on.name}, in front of its sails")); }
                var next = decks.FirstOrDefault(d => !d.shortcut && d.index == on.index + 1); if (on.gap > 0) Near(on.length / 2 + q.z, "landing"); if (next && next.gap > 0) Near(on.length / 2 - q.z, "jump"); void Near(float m, string what) { end = Mathf.Min(end, m); if (m < 1.5f) bad.Add(N($"{m:0.0} m from a {what} on {on.name}")); }
                float room = on.width / 2 + Mathf.Abs(q.x) - .55f; free = Mathf.Min(free, room); if (room < 1.1f) bad.Add(N($"only {room:0.0} m to pass on {on.name}"));
            }
            Check(L + "traps lie only where they may", laid > 0 && bad.Count == 0, N($"{laid} laid, {no} times no room; at least {free:0.0} m to pass, {end:0.0} m from a jump or landing, at most {back:0.0} m back, {gates} on decks with sails, always behind them; {string.Join("; ", bad.Distinct().Take(4))}"));

            // 2. Turbo Roll from the start to the finish, far more than anybody ever gets: nothing may be skipped and no jump may get longer
            foreach (bool cuts in decks.Any(d => d.joins > 0) ? new[] { false, true } : new[] { false })
            {
                string with = cuts ? " with shortcuts" : "", how = "Turbo Roll all the way" + with; var g = new TurboLog(); yield return TurboRide(g, pilot, 1, cuts, false, _ => true, 1.25f);
                Check(L + how + ": no deck or checkpoint skipped, the referee believes it", g.home >= 0 && g.skipped.Count == 0 && g.doubts.Count == 0 && g.trail.Home, N($"{g.home:0.0} s instead of {plain:0.0}, {g.falls} falls{g.Where}, refused: {string.Join(", ", g.doubts.Distinct().Take(3))} {string.Join(", ", g.skipped.Take(3))}, {g.ground:0.0} m/s at most"));
                // the same at a real sprint, off every edge, once with and once without: only this shows what a Turbo Roll does to a jump
                var a = new TurboLog(); var b = new TurboLog(); yield return TurboRide(a, pilot, 1, cuts, true, _ => true, 1.25f); yield return TurboRide(b, pilot, 1, cuts, true, _ => true, 1); var more = a.skipped.Except(b.skipped).ToList();
                Check(L + "sprinting with Turbo Roll" + with + ": in the air no faster than a sprint", a.air <= mould.settings.sprintSpeed + .01f, N($"{(a.takeoff > mould.settings.sprintSpeed * 1.05f ? "" : "NOT REACHED: no edge was left at Turbo speed here; ")}left the edge at up to {a.takeoff:0.0} m/s, in the air at most {a.air:0.0}; longest flight {a.flight:0.0} m, without turbo {b.flight:0.0}"));
                Check(L + "sprinting with Turbo Roll" + with + ": skips no deck that a plain sprint does not skip", more.Count == 0 && a.doubts.Count == 0, N($"skipped {string.Join(", ", more.Take(3))}; refused {string.Join(", ", a.doubts.Distinct().Take(3))}")); Line(N($"{L}sprinting{with}: turbo {a.home:0.0} s, {a.falls} falls{a.Where}; plain sprint {b.home:0.0} s, {b.falls} falls{b.Where}"));
            }

            // Turbo Roll as in a race: 3 s of it, 18 s from one to the next, begun at eight different moments, so that it meets every part of the course. The same rides without it show what the pilot does wrong by itself.
            foreach (var s in new[] { pilot, skills[1] })
            {
                int rolls = 0, notHome = 0; float kept = 0, whole = 0, gained = 0; var home = new float[2]; var drops = new int[2]; var where = new List<string>();
                for (int o = 0; o < 8; o++) foreach (int k in new[] { 0, 1 }) { float from = 10 + o * 2.25f; var g = new TurboLog(); yield return TurboRide(g, s, 300 + o, false, false, t => t >= from && (t - from) % 18 < 3, k == 1 ? 1.25f : 1); drops[k] += g.near.Count; home[k] = g.home; if (k == 1) { kept += g.eased; whole += g.turbo; if (home[0] >= 0 && home[1] >= 0) gained += home[0] - home[1]; rolls += g.rolls; where.AddRange(g.near); if (g.home < 0) notHome++; } }
                Check(L + $"Turbo Roll as in a race, {s.name} pilot: every ride gets home, extra falls in fewer than a quarter of them", notHome == 0 && rolls > 0 && (drops[1] - drops[0]) * 4 < rolls, $"{rolls} Turbo Rolls, {drops[1]} falls during them or within 3 s, {drops[0]} at the same moments without; {notHome} not home; {100 * kept / Mathf.Max(.01f, whole):0} % of the extra speed left after easing, {gained / Mathf.Max(1, rolls):0.00} s won by each{(where.Count == 0 ? "" : "; " + string.Join(", ", where.GroupBy(x => x).OrderByDescending(x => x.Count()).Take(4).Select(x => $"{x.Count()} on {x.Key}")))}");
            }

            // 3. a rider behind with one Wind Blast after the other, as fast as the rules allow, at an average test pilot
            int hits = 0, fell = 0, calm = 0, still = 0, blows = (int)Num("QA_RACES", 6); float hard = 0;
            foreach (bool real in new[] { true, false }) for (int k = 0; k < blows; k++)                                            // the same again with gusts that push nobody: what this pilot falls by itself at the same places
            {
                c = new Crowd(this, Cast(1), new[] { skills[1] }, 50 + k, null); yield return null; var x = c.r[0]; var p = new PowerReferee { rules = QaPowers.Usual(), course = way, dice = () => .5f }; p.Reset(p.rules); var seen = new Seen[Room.Most]; int press = 0, judged = -1, hitAt = -999; x.Happened += (e, _) => { if (e is RideEvent.Topple or RideEvent.Fall && c.tick - hitAt <= 96) { if (real) fell++; else calm++; hitAt = -999; } };
                while (c.home[0] < 0 && c.clock < 200)
                {
                    c.Step(dt); if (c.tick == judged) continue; judged = c.tick; seen[0] = c.seen[0]; seen[0].place = 1; int then = Mathf.Max(0, judged - 24); trailOf.Add(c.seen[0]); seen[1] = trailOf[Mathf.Min(then, trailOf.Count - 1)]; seen[1].racing = seen[1].grounded = true; seen[1].toppled = seen[1].critical = false; seen[1].place = 2; seen[1].falls = 0;
                    if (judged % 8 == 0) { p.hands[1].holds = Power.Wind; press++; } seen[1].press = press; seen[1].pressedAt = judged; seen[1].presses = Power.Wind; p.Step(judged, seen);
                    foreach (var a in p.news) if (a.deal == Deal.Hit && a.to == 0) { hitAt = c.tick; if (!real) { still++; continue; } hits++; hard += Mathf.Abs(a.way); x.Blow(Mathf.Sign(a.way) * p.rules.push, Mathf.Abs(a.way) / 100f); } p.news.Clear();
                }
                trailOf.Clear(); c.Clear();
            }
            allHits += hits; allFalls += fell; Line(N($"{L}{hits} gusts in {blows} rides of an average test pilot, {fell} falls within 3 s ({100f * fell / Mathf.Max(1, hits):0} %), strength {hard / Mathf.Max(1, hits):0} % on average; the same without a push: {calm} of {still} ({100f * calm / Mathf.Max(1, still):0} %)")); if (hits >= 20) Check(L + "gusts: the average pilot falls after at most 12 % of them, or hardly more often than without a push", fell <= .12f * hits || fell / (float)hits <= calm / (float)Mathf.Max(1, still) + .03f, $"{fell} of {hits}, without {calm} of {still}");
        }
        Check("a gust does not mean a fall (fewer than half, average test pilot)", allHits > 0 && allFalls * 2 < allHits, $"{allFalls} of {allHits}");
    }
    readonly List<Seen> trailOf = new();

    class TurboLog
    {
        public float home = -1, air, ground, takeoff, flight; public float eased, turbo; public int falls, rolls; public readonly Trail trail = new(); public readonly List<string> skipped = new(), doubts = new(), places = new(), near = new();
        public string Where => places.Count == 0 ? "" : " (" + string.Join(", ", places.GroupBy(x => x).OrderByDescending(x => x.Count()).Take(3).Select(x => $"{x.Count()} on {x.Key}")) + ")";
    }
    /// One rider alone. on: is it turbo time? boost 1: the same ride without, but counted at the same moments. near: the decks it fell from in turbo time or within 3 s of it.
    IEnumerator TurboRide(TurboLog g, Skill s, int seed, bool cuts, bool dash, Func<float, bool> on, float boost)
    {
        const float dt = 1 / 60f; var c = new Crowd(this, Cast(1), new[] { s }, seed, null) { dash = dash }; yield return null; var x = c.r[0]; if (cuts) { c.bot[0].shortcuts = true; c.bot[0].Setup(); }
        int fed = -1, from = 0; float last = -99, was = 0; bool up = false, rolling = false; Vector3 left = default; string deck = "";
        x.Happened += (e, _) => { if (e is not (RideEvent.Topple or RideEvent.Fall)) return; g.places.Add(deck); if (c.clock - last <= 3) g.near.Add(deck); };
        while (c.home[0] < 0 && c.clock < 200)
        {
            bool now = on(c.clock); if (now) last = c.clock; if (now && !rolling) g.rolls++; rolling = now; x.turbo = now ? boost : 1; x.ease = now && boost > 1 ? c.Ease(0) : 1; if (now) { g.eased += x.ease * dt; g.turbo += dt; } was = x.speed; Vector3 at = x.transform.position; if (x.floor) deck = x.floor.name; c.Step(dt);
            if (!x.grounded) { g.air = Mathf.Max(g.air, x.speed); if (!up) { g.takeoff = Mathf.Max(g.takeoff, was); left = at; } } else { g.ground = Mathf.Max(g.ground, x.speed); if (up && x.floor) { Vector3 d = x.transform.position - left; d.y = 0; if (x.falls == g.falls) g.flight = Mathf.Max(g.flight, d.magnitude); } }
            up = !x.grounded; if (x.grounded && x.floor) { int to = x.floor.index; if (!x.floor.shortcut && !cuts && to > from + 1) g.skipped.Add($"{from} to {to}"); from = to; } g.falls = x.falls;
            if (c.tick != fed) { fed = c.tick; var y = c.seen[0]; var d = g.trail.Feed(way, c.clock, y.at, y.deck, y.falls, c.clock, 1.25f); if (d != Doubt.None) g.doubts.Add(N($"{d} at {y.along:0} m")); }
        }
        g.home = c.home[0]; c.Clear();
    }
}
