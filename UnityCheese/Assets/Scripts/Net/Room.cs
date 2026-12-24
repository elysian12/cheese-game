using Fusion;
using UnityEngine;

public enum RoomState : byte { Lobby, Loading, Riding }

/// What everybody in a room shares: who sits where, which level, and when the ride starts. Only the host's game can write it (Photon refuses the others); when the host leaves, Photon hands it to somebody who is still there.
public class Room : NetworkBehaviour
{
    public const int Most = 4;
    public static Room It { get; private set; }
    [Networked] public RoomState State { get; set; }
    /// Counts the rides of this room, so a late answer cannot be taken for the next one.
    [Networked] public int Ride { get; set; }
    [Networked] public byte Level { get; set; }
    [Networked] public byte Seats { get; set; }
    /// The tick of "Go!", for everybody the same.
    [Networked] public int Go { get; set; }
    [Networked] int Since { get; set; }
    /// One bit for each seat that takes part in this ride.
    [Networked] public byte Riders { get; set; }
    [Networked, Capacity(Most)] NetworkArray<PlayerRef> Places => default;

    public const float Lead = 3.2f, Patience = 25;                                          // seconds from "all are there" to "Go!"; how long the others wait for a slow phone

    /// This game is the host's.
    public bool Mine => Object && Object.HasStateAuthority;
    public PlayerRef Host => Runner.GetMasterClient();
    public PlayerRef At(int seat) => Places[seat];
    public int Seat(PlayerRef p) { for (int i = 0; i < Most; i++) if (Places[i] == p) return i; return -1; }

    public override void Spawned() { DontDestroyOnLoad(gameObject); if (It && It != this && Mine) { Runner.Despawn(Object); return; } It = this; }
    public override void Despawned(NetworkRunner runner, bool still) { if (It == this) It = null; }

    /// Photon hands the room to the next host, but does not start running it there.
    public override void Render() { if (Mine && !Object.IsInSimulation) Runner.SetIsSimulated(Object, true); }

    /// Runs only in the host's game.
    public override void FixedUpdateNetwork()
    {
        if (It != this) return;
        for (int i = 0; i < Most; i++) if (Places[i] != PlayerRef.None && !Runner.IsPlayerValid(Places[i])) { Places.Set(i, PlayerRef.None); Riders &= (byte)~(1 << i); }
        foreach (var p in Runner.ActivePlayers) if (Seat(p) < 0) for (int i = 0; i < Seats; i++) if (Places[i] == PlayerRef.None) { Places.Set(i, p); break; }
        if (State == RoomState.Riding) for (int i = 0; i < Most; i++) if (Link.Of(Places[i]) is { } back && back.Loaded == Ride) Riders |= (byte)(1 << i);          // back after a lost connection: part of the ride again
        float waited = (Runner.Tick - Since) * Runner.DeltaTime;
        if (State == RoomState.Loading && (All(l => l.Loaded == Ride) || waited > Patience)) { State = RoomState.Riding; Since = Runner.Tick; Go = Runner.Tick + Mathf.CeilToInt(Lead / Runner.DeltaTime); }
        else if (State == RoomState.Riding && waited > Lead && All(l => l.Loaded != Ride || l.Finish > 0)) End();
    }

    bool All(System.Func<Link, bool> ok) { for (int i = 0; i < Most; i++) if ((Riders & 1 << i) != 0 && Link.Of(Places[i]) is { } l && !ok(l)) return false; return true; }

    public bool CanStart { get { int n = 0; foreach (var l in Link.All) { if (l.Object.StateAuthority != Host && !l.Ready) return false; n++; } return Mine && State == RoomState.Lobby && n >= 2; } }

    public void Choose(int level) { if (Mine && State == RoomState.Lobby) Level = (byte)level; }

    public bool Begin()
    {
        if (!CanStart) return false; Riders = 0; for (int i = 0; i < Most; i++) if (Link.Of(Places[i])) Riders |= (byte)(1 << i);
        Ride++; State = RoomState.Loading; Since = Runner.Tick; return true;
    }

    /// Back to the lobby, for all.
    public void End() { if (Mine && State != RoomState.Lobby) { State = RoomState.Lobby; Since = Runner.Tick; } }
}
