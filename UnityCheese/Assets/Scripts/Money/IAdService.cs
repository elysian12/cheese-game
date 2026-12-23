using System;

public enum AdKind { Rewarded, Interstitial }

/// An advertising network, reduced to what the game needs. Everything is called back on Unity's main thread. AdMobService is the real one; tests bring their own.
public interface IAdService
{
    void Start(Action<bool> ready);
    void Load(AdKind kind, string unit, Action<bool, string> done);
    bool Ready(AdKind kind);
    /// earned: the network says the reward is due (rewarded only). closed: over; false when it never came up.
    void Show(AdKind kind, Action opened, Action earned, Action<bool> closed);
    void Drop(AdKind kind);
    event Action<AdKind> Seen;
    /// Millionths of a currency, its code, and how exact Google says that is.
    event Action<AdKind, long, string, string> Paid;
}
