/// When a full-screen ad between levels is allowed. Knows no network and no clock of its own, so every rule can be tested in a moment.
public class AdFrequencyController
{
    int finished, shown; double last = double.NegativeInfinity;
    public int Finished => finished; public int Shown => shown;

    public void LevelFinished() => finished++;
    /// Any full-screen ad, the player's own choice included, starts the pause again.
    public void AdShown(bool interstitial, double now) { last = now; if (interstitial) { shown++; finished = 0; } }
    public void NewSession() { shown = 0; finished = 0; }

    /// Null when an ad may come now, otherwise the reason why not.
    public string Refuses(MonetizationConfig c, int bucket, bool multiplayer, int level, double now) =>
        !c.ads ? "ads off" : multiplayer ? "multiplayer" : !c.interstitials ? "interstitials off" : bucket >= c.rollout ? "not in the rollout" : shown >= c.perSession ? "session limit" :
        level < c.minLevel ? "early level" : finished < c.interval ? "too few levels" : now - last < c.cooldown ? "cooldown" : null;
}
