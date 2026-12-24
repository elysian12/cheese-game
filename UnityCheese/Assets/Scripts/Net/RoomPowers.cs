using Fusion;
using UnityEngine;

/// The network part of Cheese Chaos. Only the host's game writes here; a player asks through its own Link (Press) and reads the answer here.
public partial class Room
{
    public const int Traps = 8, News = 12;
    [Networked] public PowerRules Rules { get; set; }
    [Networked, Capacity(Most)] public NetworkArray<Hand> Hands => default;
    [Networked, Capacity(Traps)] public NetworkArray<Trap> Laid => default;
    /// The newest acts, act n at place n % News. The numbers go on through all races of the room.
    [Networked, Capacity(News)] public NetworkArray<Act> Acts => default;
    readonly PowerReferee judge = new(); readonly Seen[] seen = new Seen[Most];

    /// Before a race with powers: rules as they are in Firebase now, empty hands.
    void Shuffle() { Rules = PowerRules.From(RemoteConfigService.Now); judge.Reset(Rules); Write(); }
    void Write() { for (int i = 0; i < Most; i++) Hands.Set(i, judge.hands[i]); for (int i = 0; i < Traps; i++) Laid.Set(i, judge.traps[i]); }          // Fusion sends only what differs

    /// Every tick of a race with powers, in the host's game. Everything is read from the room first, so another game can go on at any tick.
    void Deal()
    {
        judge.course = global::Race.CourseOf(this); if (judge.course == null) return; judge.rules = Rules; judge.act = 0;
        for (int i = 0; i < Most; i++) judge.hands[i] = Hands[i]; for (int i = 0; i < Traps; i++) judge.traps[i] = Laid[i]; for (int i = 0; i < News; i++) judge.act = Mathf.Max(judge.act, Acts[i].id);
        See(seen); judge.Step(Mathf.FloorToInt(Net.It.Since(Go) * PowerReferee.Rate), seen); Write(); foreach (var a in judge.news) Acts.Set(a.id % News, a); judge.news.Clear();
    }

    /// What the riders' own games have reported, as far as the race referee believes it.
    internal void See(Seen[] seen)
    {
        for (int i = 0; i < Most; i++)
        {
            var s = Table[i]; var l = RiderOf(i); seen[i] = default; if (s.how != Outcome.Racing || !l || l.Loaded != Ride || l.Finish != 0 || !l.Raw(out var m)) continue; var t = global::Race.TrailOf(i);
            seen[i] = new Seen { racing = true, grounded = m.Is(Moment.Grounded), toppled = m.Is(Moment.Toppled), critical = Mathf.Abs(m.lean) >= .75f, at = t.Last, deck = t.Deck, along = t.along, yaw = m.yaw, speed = Mathf.Clamp(m.speed, 0, 20), falls = m.Falls, place = s.place, press = l.Press, pressedAt = l.PressTick, presses = l.Presses };      // .75: RideSettings.criticalLean
        }
    }
}
