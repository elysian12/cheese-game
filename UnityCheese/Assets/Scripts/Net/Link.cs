using System;
using System.Collections.Generic;
using Fusion;
using UnityEngine;

/// How a rider sits at one moment of the ride. 32 bytes.
public struct Moment : INetworkStruct
{
    public float at;                                            // seconds since "Go!" on the rider's own clock
    public Vector3Compressed place;                             // on a sliding deck: as if the deck stood in its middle
    public FloatCompressed yaw, lean, speed;
    public int marks;                                           // see below

    public const int Grounded = 1, Finished = 2, Toppled = 4, Hold = 8, Sprint = 16, Brake = 32;
    public bool Is(int mark) => (marks & mark) != 0;
    public int Deck => (marks >> 8 & 255) - 1;                  // which sliding deck, -1: none
    public int Falls => marks >> 16;
}

/// Something that happened on the way: a jump, a landing, a checkpoint.
public struct Deed : INetworkStruct { public int count; public float at; public byte what; public FloatCompressed amount; }

/// One player in the room. Everything here belongs to that player's own game; nobody else, not even the host, can write it.
public class Link : NetworkBehaviour
{
    public static readonly List<Link> All = new();
    public static Link Mine { get; private set; }
    public static Link Of(PlayerRef p) { foreach (var l in All) if (l.Object && l.Object.StateAuthority == p) return l; return null; }

    [Networked] NetworkString<_16> Called { get; set; }
    [Networked] public NetworkBool Ready { get; set; }
    [Networked] byte Scarf { get; set; }
    [Networked] byte Cheese { get; set; }
    [Networked] byte Hat { get; set; }
    [Networked] byte Trail { get; set; }
    /// The ride whose level stands ready in this player's game.
    [Networked] public int Loaded { get; set; }
    /// Seconds, 0 while still on the way. In a race: from the tick of "Go!" to the finish on the common clock (see Net.Mine).
    [Networked] public float Finish { get; set; }
    /// Checkpoints reached in this ride.
    [Networked] public byte Flags { get; set; }
    /// Wants another race.
    [Networked] public NetworkBool Again { get; set; }
    /// Drawn anew at every start of the game: says that somebody who comes back after a lost connection is the same rider. Nothing personal.
    [Networked] public int Token { get; private set; }
    static readonly int token = System.Guid.NewGuid().GetHashCode() | 1;
    /// What this player would like in a quick match: 0 either, 1 classic, 2 chaos.
    [Networked] public byte Wish { get; set; }
    /// The last press of the power button: its number, counted up within a ride, and the power that was meant. The referee answers in Room.
    [Networked] public int Press { get; set; }
    [Networked] public Power Presses { get; set; }
    /// When it was pressed, in ticks since "Go!" (PowerReferee.Rate): an old press must not fire a power seconds later.
    [Networked] public int PressTick { get; set; }
    /// The same, kept by this game: after a lost connection there is a new Link, and no press may be lost or counted twice.
    internal static int pressed, pressedAt; static Power meant;
    public void Ask(Power p) { Press = ++pressed; Presses = meant = p; PressTick = pressedAt = Mathf.FloorToInt(Net.Clock * PowerReferee.Rate); }
    internal static void Fresh() { pressed = pressedAt = 0; meant = Power.None; if (Mine) { Mine.Press = Mine.PressTick = 0; Mine.Presses = Power.None; } }
    [Networked] public short Ping { get; set; }
    [Networked] int Beat { get; set; }
    [Networked] Moment Now { get; set; }
    [Networked, Capacity(4)] NetworkArray<Deed> Deeds => default;

    public string Name { get { if (name == null || !Called.Equals(calledWas) || strange != Net.Public) { calledWas = Called; strange = Net.Public; name = Known(Called.Value); } return name; } }
    string name; NetworkString<_16> calledWas; bool strange;
    public static string Known(string called) { if (Net.Public) return RiderName.Known(called); string s = RiderName.Clean(called); return s == "" ? "Rider" : s; }
    public void Call(string name) { if (Object && Object.HasStateAuthority) Called = name; }
    /// The newest report as it came, not smoothed. False: nothing usable yet.
    public bool Raw(out Moment m) { m = Now; return Loaded != 0 && Finite(m); }
    public byte Wears(Cosmetics.Slot s) => s switch { Cosmetics.Slot.Scarf => Scarf, Cosmetics.Slot.Cheese => Cheese, Cosmetics.Slot.Hat => Hat, _ => Trail };
    /// Tells the others what this player wears now. Only what differs is sent.
    public void Dress()
    {
        static byte At(Cosmetics.Slot s) => (byte)Array.IndexOf(Cosmetics.All, Cosmetics.Worn(s)); if (!Object || !Object.HasStateAuthority) return;
        Scarf = At(Cosmetics.Slot.Scarf); Cheese = At(Cosmetics.Slot.Cheese); Hat = At(Cosmetics.Slot.Hat); Trail = At(Cosmetics.Slot.Trail);
    }
    public Cosmetics.Item Look(Cosmetics.Slot s) => Look(s, Wears(s));
    public static Cosmetics.Item Look(Cosmetics.Slot s, int i) { if (i < Cosmetics.All.Length && Cosmetics.All[i].slot == s) return Cosmetics.All[i]; foreach (var x in Cosmetics.All) if (x.slot == s) return x; return null; }
    /// Nothing heard for a while: the phone is in a pocket, or its connection is gone.
    public bool Away => this != Mine && Time.realtimeSinceStartup - heard > 3;
    public float Silent => this == Mine ? 0 : Time.realtimeSinceStartup - heard;
    /// Newest last. Only for other people's riders.
    public readonly List<Moment> past = new();
    public event Action<Deed> Done;
    /// This player's rider on the course, if it is there.
    [NonSerialized] public CheeseRider shown;

    /// The rider of this game, while there is a ride.
    public static CheeseRider rider; static Moving[] decks = Array.Empty<Moving>();
    float heard, nextBeat; int beatWas = -1, deeds;

    public override void Spawned()
    {
        DontDestroyOnLoad(gameObject); All.Add(this); heard = Time.realtimeSinceStartup; for (int i = 0; i < 4; i++) deeds = Mathf.Max(deeds, Deeds[i].count); if (!Object.HasStateAuthority) return;
        Mine = this; Token = token; Press = pressed; Presses = meant; PressTick = pressedAt; Called = Net.Public ? RiderName.Public : RiderName.Mine; Dress(); Net.It.Joined(this);
    }
    public override void Despawned(NetworkRunner runner, bool still) { All.Remove(this); if (Mine == this) Mine = null; }

    // ---------- this player's own rider, outwards ----------
    public static void Take(CheeseRider r, Moving[] sliding) { rider = r; decks = sliding; }

    public override void FixedUpdateNetwork()
    {
        if (Time.realtimeSinceStartup > nextBeat) { nextBeat = Time.realtimeSinceStartup + 1; Beat++; if (Beat > 2) Ping = (short)Mathf.Clamp((float)(Runner.GetPlayerRtt(Runner.LocalPlayer) * 1000), 0, 9999); if (!rider) Dress(); }          // between two rides the look may change
        if (!rider || Loaded == 0) return; var r = rider; int deck = -1; Vector3 at = r.transform.position; if (r.grounded && r.floor && r.floor.slider) { deck = Array.IndexOf(decks, r.floor.slider); at -= r.floor.slider.Offset(r.clock); }
        Now = new Moment
        {
            at = r.hold ? Net.Clock : r.clock, place = at, yaw = r.transform.eulerAngles.y, lean = r.balance.Lean, speed = r.speed,
            marks = (r.grounded ? Moment.Grounded : 0) | (r.finished ? Moment.Finished : 0) | (r.Toppled ? Moment.Toppled : 0) | (r.hold ? Moment.Hold : 0) | (r.input.sprint ? Moment.Sprint : 0) | (r.input.brake ? Moment.Brake : 0) | deck + 1 << 8 | Mathf.Min(r.falls, 9999) << 16
        };
    }

    public void Tell(RideEvent what, float amount) { if (!Object || !Object.HasStateAuthority || !rider) return; deeds++; Deeds.Set(deeds % 4, new Deed { count = deeds, at = rider.clock, what = (byte)what, amount = amount }); }

    // ---------- somebody else's rider, inwards ----------
    public override void Render()
    {
        if (Object.HasStateAuthority) return; var n = Now; bool fresh = past.Count == 0 || past[^1].at != n.at || past[^1].marks != n.marks;
        if (Beat != beatWas || fresh) { beatWas = Beat; heard = Time.realtimeSinceStartup; }
        if (fresh && Loaded != 0 && Finite(n)) { if (past.Count > 0 && n.at < past[^1].at - .5f) past.Clear(); if (past.Count == 0 || n.at >= past[^1].at) past.Add(n); if (past.Count > 64) past.RemoveAt(0); }
        int newest = deeds; for (int i = 0; i < 4; i++) newest = Mathf.Max(newest, Deeds[i].count); if (newest == deeds) return;
        for (int k = Mathf.Max(deeds + 1, newest - 3); k <= newest; k++) { var d = Deeds[k % 4]; if (d.count == k && d.what <= (byte)RideEvent.Bump && float.IsFinite(d.at) && float.IsFinite(d.amount)) Done?.Invoke(d); }
        deeds = newest;
    }

    /// What arrives is somebody else's word: no number that could break the picture gets through.
    static bool Finite(Moment p) { Vector3 v = p.place; return float.IsFinite(p.at) && float.IsFinite(v.x + v.y + v.z) && v.sqrMagnitude < 1e8f && float.IsFinite(p.yaw) && float.IsFinite(p.lean) && float.IsFinite(p.speed); }
    public void Forget() { past.Clear(); }
}
