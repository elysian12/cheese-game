using System.Collections.Generic;
using UnityEngine;

/// What a race sounds and feels like: places won and lost, rivals coming home, the last seconds, and the celebration. It only looks at Race and never changes anything there.
public class RaceFeel : MonoBehaviour
{
    /// Who is celebrated once the results are final; the camera goes there. Null before that, or when nobody finished.
    public static CheeseRider Star { get; private set; }

    /// The celebration has begun, with or without a star.
    public static bool Over { get; private set; }

    const float Settle = .35f, Rest = 2.2f;                                       // a new place has to hold this long; at least this long between two place sounds
    readonly HashSet<Link> home = new(); int ride, told, place, ticked, riders; float placeAt, nextPlace, endAt; bool own;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Boot() { Star = null; Over = false; DontDestroyOnLoad(new GameObject("RaceFeel").AddComponent<RaceFeel>().gameObject); }

    static CheeseRider Body(in Race.Row r) => r.mine ? Link.rider : r.link ? r.link.shown : null;

    void Update()
    {
        int n = Net.Searching ? Link.All.Count : 0; if (n > riders && n > 1) { Sound.Play(Cue.Found); Haptics.Nudge(false); } riders = n;
        if (!Race.On) { if (!Net.Riding) ride = 0; return; }                       // a lost connection is not a new race; Star stays while the curtain closes, so the picture does not jump
        if (ride != Net.It.Ridden) { ride = Net.It.Ridden; home.Clear(); told = place = 0; ticked = 6; endAt = 0; Over = own = false; Star = null; }
        if (Net.Clock < 1 || Curtain.Busy || !Link.rider) return;                  // before that the table may still be the last race's
        float now = Time.unscaledTime;

        if (!own && Link.rider.finished) { own = true; endAt = now + 1.3f; }
        foreach (var r in Race.Rows)
        {
            if (!r.mine && r.how == Outcome.Finished && r.link && home.Add(r.link)) { endAt = Mathf.Max(endAt, now + 1.1f); Sound.Play(Cue.RivalHome); }
            if (Body(r) is { } body && body && body.TryGetComponent(out Effects fx)) fx.leads = r.place == 1 && !Race.Settled;
        }

        if (Race.Settled) { if (!Over && now >= endAt) { Over = true; Celebrate(); } return; }

        if (Race.Place != place) { place = Race.Place; placeAt = now; }
        if (own || place == 0) told = place;
        else if (place != told && now - placeAt > Settle && now > nextPlace)
        {
            if (told > 0) { bool up = place < told; Sound.Play(up ? Cue.PlaceUp : Cue.PlaceDown); if (up) Haptics.Nudge(false); nextPlace = now + Rest; }
            told = place;
        }
        int left = Race.Left > 0 ? Mathf.CeilToInt(Race.Left) : 6; if (left < ticked && left <= 5) Sound.Play(Cue.LastSeconds, own ? .5f : 1, left == 1 ? 1.12f : 1); ticked = left;
    }

    void Celebrate()
    {
        bool won = false; int k = 0;
        foreach (var r in Race.Rows) if (r.place == 1 && r.how == Outcome.Finished) { won = r.mine; Star = Body(r); }
        foreach (var r in Race.Rows)
        {
            var body = Body(r); if (!body) continue; var mouse = body.GetComponent<MouseAnimator>();
            if (body == Star) { mouse.Win(); body.GetComponent<Effects>().Win(); } else mouse.Applaud(k++ % 2 == 1);
        }
        Sound.Play(won ? Cue.Victory : Cue.Defeat); Haptics.Nudge(won);
    }
}
