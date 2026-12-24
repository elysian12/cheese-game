using System;
using UnityEngine;

/// What Cheese Chaos looks, sounds and feels like, for the own rider and the others alike. It only looks at Chaos and never changes anything there.
/// Everything is made once with Resources/PowerFeel (Builder.PowerKit) and used again and again: nothing is created or destroyed while riding.
[DefaultExecutionOrder(30)]                                                       // after the mice have moved
public class PowerFeel : MonoBehaviour
{
    public GameObject kit;                                                        // all below; switched off outside Chaos races
    public Renderer[] puddles, bubbles, rims;                                     // bubbles and rims: one for each line of the race table
    public SpriteRenderer[] signs;                                                // one for each puddle: the icon of the trap floats above those of the others, because from ten metres a puddle is only a thin line
    public ParticleSystem gust, leaves, splash;

    /// A trap as it is drawn: it drops, splats, lies there and dissolves.
    class Spot { public int id; public float age, gone; public bool here, landed, mine; public Vector3 at, drift; public Quaternion turn; public Transform t; public Renderer r; public Material m; public SpriteRenderer sign; public float size; }
    class Seat { public CheeseRider rider; public MouseAnimator mouse; public Effects fx; public float open, hit = 1, turbo, drip; public Vector3 from; public bool gusted; public int gustFrom; public float spin, blow, warn; public Vector3 head; public Renderer bubble, rim; public Material skin, glow; }

    static readonly int Fade = Shader.PropertyToID("_Fade"), Pulse = Shader.PropertyToID("_Pulse"), Seed = Shader.PropertyToID("_Seed"), Edge = Shader.PropertyToID("_Edge"), Tint = Shader.PropertyToID("_Color"), Open = Shader.PropertyToID("_Open"), Glow = Shader.PropertyToID("_Glow"), HitAt = Shader.PropertyToID("_Hit");
    static readonly Color Danger = new(1.5f, .28f, .06f), Friend = new(.62f, .95f, .50f), Hot = new(1, .74f, .20f), Mild = new(1, .90f, .56f);
    static readonly Color32 Melted = new(255, 198, 66, 255), Breeze = new(226, 244, 255, 200), Leaf = new(134, 171, 108, 255), Straw = new(239, 208, 142, 255), Pale = new(255, 248, 214, 230);
    const float Radius = .58f, Drop = .16f;                                       // the puddle's outline is bent around the .55 m that count; seconds in the air
    Spot[] spots; Seat[] seats; int ride = -1, warm; Power asked;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Boot() { var p = Resources.Load<PowerFeel>("PowerFeel"); if (p) DontDestroyOnLoad(Instantiate(p).gameObject); }

    void Awake() { kit.SetActive(false); Chaos.Acted += Told; }
    void OnDestroy() => Chaos.Acted -= Told;

    /// Own materials, once: the pieces differ in colour and age, and this way they still batch.
    void Ready()
    {
        if (spots == null)
        {
            int k = 0; spots = Array.ConvertAll(puddles, r => new Spot { r = r, t = r.transform, m = r.material, sign = signs[k], size = 1 / signs[k++].sprite.bounds.size.y });
            seats = new Seat[bubbles.Length]; for (int i = 0; i < seats.Length; i++) seats[i] = new Seat { bubble = bubbles[i], rim = rims[i], skin = bubbles[i].material, glow = rims[i].material };
        }
        foreach (var s in spots) { s.id = 0; s.r.enabled = s.sign.enabled = false; }
        foreach (var s in seats) { Leave(s); s.rider = null; }
        gust.Clear(); leaves.Clear(); splash.Clear(); warm = 6;
    }

    static void Leave(Seat s)
    {
        s.open = s.turbo = s.drip = s.blow = s.warn = 0; s.hit = 1; s.gusted = false; s.bubble.enabled = s.rim.enabled = false;
        if (s.mouse) s.mouse.slipping = s.mouse.boosting = s.mouse.bracing = false; if (s.fx) s.fx.boost = 0;
    }

    void LateUpdate()
    {
        bool on = Chaos.On && Link.rider; if (!on) { if (kit.activeSelf) { foreach (var s in seats) Leave(s); kit.SetActive(false); ride = -1; } return; }
        if (!kit.activeSelf || ride != Net.It.Ridden) { ride = Net.It.Ridden; kit.SetActive(true); Ready(); }
        var cam = Link.rider.cam; if (!cam) return; Vector3 eye = cam.transform.position; float dt = Mathf.Min(Time.deltaTime, .1f);
        if (warm > 0) { Warm(cam.transform); return; }
        for (int i = 0; i < seats.Length; i++) Ride(i, seats[i], eye, dt);
        if (Chaos.Asked != asked) { asked = Chaos.Asked; if (asked == Power.Turbo && At(Chaos.Mine) is { } me) me.mouse.WindUp(); }                       // the mouse ducks at once; the rush comes with the referee's word
        Traps(dt, cam.transform);
    }

    /// The first frames of a race draw one of each, wholly dissolved: the graphics chip prepares its programs now and not in the middle of the first attack.
    void Warm(Transform cam)
    {
        warm--; bool show = warm > 0; Vector3 at = cam.position + cam.forward * 6; var p = spots[0]; var s = seats[0];
        p.t.position = s.bubble.transform.position = s.rim.transform.position = at; p.t.localScale = Vector3.one * .1f; p.m.SetFloat(Fade, 1); s.skin.SetFloat(Open, 0); s.glow.SetFloat(Glow, 0);
        p.r.enabled = s.bubble.enabled = s.rim.enabled = show;
    }

    // ---------- riders ----------
    void Ride(int line, Seat s, Vector3 eye, float dt)
    {
        var r = Chaos.Rider(line); if (r != s.rider) { Leave(s); s.rider = r; s.mouse = r ? r.GetComponent<MouseAnimator>() : null; s.fx = r ? r.GetComponent<Effects>() : null; }
        if (!r) return;
        Vector3 at = r.transform.position; bool near = (eye - at - Vector3.up * .8f).sqrMagnitude < 2.2f * 2.2f;                     // like Puppet: nothing right in front of the lens

        var ask = line == Chaos.Mine ? Chaos.Asked : Power.None; const float Hint = .3f;                                             // pressed, not granted yet: a first shimmer on the own screen, which fades when the answer is no
        float shield = Chaos.ShieldLeft(line); s.open = Mathf.MoveTowards(s.open, shield > 0 ? 1 : ask == Power.Shield ? Hint : 0, dt / (shield > 0 ? .34f : .26f)); s.hit = Mathf.Min(1, s.hit + dt / .5f);
        bool seen = s.open > 0 && !near; if (s.bubble.enabled != seen) s.bubble.enabled = seen;
        if (seen)
        {
            float last = shield is > 0 and < 1 ? Controls.calm ? .75f : .72f + .28f * Mathf.Cos(shield * 5 * Mathf.PI) : 1, big = shield > 0 || ask == Power.Shield ? .86f + .14f * Soft(s.open) : 1 + (1 - s.open) * (Controls.calm ? .05f : .18f);       // the last second: two and a half slow blinks. The end: a little bigger, and gone
            var t = s.bubble.transform; t.SetPositionAndRotation(at + Vector3.up * .40f, Quaternion.identity); t.localScale = new Vector3(1.72f, 2.2f, 1.9f) * big;
            s.skin.SetFloat(Open, s.open); s.skin.SetFloat(Glow, last * (Controls.plain ? .8f : 1)); s.skin.SetVector(HitAt, new Vector4(s.from.x, s.from.y, s.from.z, s.hit));
        }

        bool turbo = Chaos.TurboLeft(line) > 0; s.turbo = Mathf.MoveTowards(s.turbo, turbo ? 1 : ask == Power.Turbo ? Hint : 0, dt / (turbo || ask == Power.Turbo ? .15f : .45f)); s.mouse.boosting = turbo; s.fx.boost = turbo ? 1 : 0;
        seen = s.turbo > 0 && !near; if (s.rim.enabled != seen) s.rim.enabled = seen;
        if (seen) { var t = s.rim.transform; t.SetPositionAndRotation(r.wheel.position, r.leanPivot.rotation); t.localScale = r.leanPivot.localScale; s.glow.SetFloat(Glow, s.turbo); }

        bool slips = Chaos.SlipLeft(line) > 0; s.mouse.slipping = slips;
        if (slips && r.grounded && !r.Toppled && r.speed > .5f && (s.drip += dt * (Controls.plain ? 6 : 18)) > 1) { s.drip = 0; float side = Effects.R(-1, 1); Splash(at - Vector3.up * .44f, r.transform.right * Mathf.Sign(side) * Effects.R(.8f, 1.8f) + Vector3.up * Effects.R(.8f, 1.7f) + r.transform.forward * r.speed * .4f); }

        float due = Chaos.GustIn(line); s.mouse.bracing = due >= 0; if (due >= 0) s.mouse.windWay = Side(line); if (s.gusted) Blow(line, s, due, dt);
    }
    static float Soft(float x) => x * x * (3 - 2 * x);

    // ---------- wind ----------
    /// The gust on its way: a corkscrew of streaks that leaves the attacker and gets there exactly when it counts.
    void Blow(int line, Seat s, float due, float dt)
    {
        s.warn += dt; var from = Chaos.Rider(s.gustFrom); float whole = Mathf.Max(.1f, Chaos.Rules.warn); if (due < 0 || s.warn > whole + 1) { if (s.warn > .2f) s.gusted = false; return; }
        Vector3 a = from ? from.transform.position : s.head, b = s.rider.transform.position; float u = 1 - Mathf.Clamp01(due / whole); Vector3 head = Vector3.Lerp(a, b, u) + Vector3.up * .45f, way = b - a; if (way.sqrMagnitude < .01f) way = s.rider.transform.forward; way.Normalize();
        Vector3 right = Vector3.Cross(Vector3.up, way).normalized, up = Vector3.Cross(way, right), pace = dt > 0 && s.blow > 0 ? Vector3.ClampMagnitude((head - s.head) / dt, 26) : way * 8; s.head = head;
        s.blow += dt * (Controls.plain ? 22 : 70);
        for (int most = 5; s.blow > 1 && most > 0; most--)
        {
            s.blow--; s.spin += .8f; float wide = .3f + .4f * u; Vector3 round = right * Mathf.Cos(s.spin) + up * Mathf.Sin(s.spin), along = up * Mathf.Cos(s.spin) - right * Mathf.Sin(s.spin);
            Effects.Put(gust, head + round * wide, pace * .55f + along * 3.2f, Effects.R(.07f, .11f), Effects.R(.26f, .4f), Breeze, Vector3.zero);
            if (UnityEngine.Random.value < .2f) Flutter(head + round * wide, pace * .5f + along * 2.5f);
        }
        s.blow = Mathf.Max(s.blow, .001f);
    }
    void Flutter(Vector3 at, Vector3 v) => Effects.Put(leaves, at, v, Effects.R(.09f, .15f), Effects.R(.6f, 1), UnityEngine.Random.value < .6f ? Leaf : Straw, new Vector3(Effects.R(0, 360), Effects.R(0, 360), Effects.R(0, 360)));

    /// It has arrived: across the rider from the side, or past it when it does no harm.
    void Arrive(Seat s, float way, bool hit)
    {
        var r = s.rider; s.gusted = false; if (!r) return; Vector3 at = r.transform.position, right = r.transform.right * way, ride = r.transform.forward * r.speed;
        for (int i = Effects.Few(hit ? 16 : 9); i > 0; i--) Effects.Put(gust, at - right * Effects.R(.8f, 2) + Vector3.up * Effects.R(-.35f, 1.3f) + r.transform.forward * Effects.R(-.7f, .7f), (hit ? right * Effects.R(5, 9) : right * 2 + r.transform.forward * 5) + Vector3.up * Effects.R(-.3f, 1) + ride, Effects.R(.08f, .13f), Effects.R(.25f, .42f), Breeze, Vector3.zero);
        for (int i = Effects.Few(hit ? 9 : 4); i > 0; i--) Flutter(at - right * Effects.R(.5f, 1.5f) + Vector3.up * Effects.R(-.3f, 1), right * Effects.R(2.5f, 5) + Vector3.up * Effects.R(.5f, 2) + ride * .8f);
    }

    static float Side(int line) => Chaos.Way(line) < 0 ? -1 : 1;

    // ---------- traps ----------
    void Traps(float dt, Transform cam)
    {
        foreach (var s in spots) s.here = false;
        foreach (var (trap, where, turn) in Chaos.Traps)
        {
            Spot s = null, free = null; foreach (var x in spots) if (x.id == trap.id) { s = x; break; } else if (free == null || x.id == 0 && free.id != 0 || x.id != 0 && free.id != 0 && x.gone > free.gone) free = x;
            if (s == null)
            {
                s = free; s.id = trap.id; s.age = s.gone = 0; s.landed = false; s.at = where; s.mine = trap.owner == Chaos.Mine; s.m.SetFloat(Fade, 0); s.m.SetFloat(Seed, trap.id * 1.7f % 6.28f);
                s.m.SetColor(Edge, s.mine ? Friend : Danger); s.m.SetColor(Tint, s.mine ? Mild : Hot);                                // somebody else's: orange rim and rings that run outwards. Own: pale, green rim, still
            }
            if (s.gone > 0) continue; s.here = true; s.drift = dt > 0 ? (where - s.at) / dt : Vector3.zero; s.at = where; s.turn = turn;
        }
        foreach (var s in spots)
        {
            if (s.id == 0) continue; s.age += dt;
            if (!s.here) { s.at += s.drift * dt; s.gone += dt / .45f; if (s.gone >= 1) { s.id = 0; s.r.enabled = s.sign.enabled = false; continue; } s.m.SetFloat(Fade, s.gone); }      // a sliding deck takes it along to the end
            float fall = Mathf.Clamp01(s.age / Drop), since = s.age - Drop, wide = since < 0 ? .4f : 1 - .6f * Mathf.Exp(-11 * since) * (Controls.calm ? 1 : Mathf.Cos(20 * since));
            if (!s.landed && since >= 0) { s.landed = true; if (s.here) for (int i = Effects.Few(9); i > 0; i--) { Vector3 way = Quaternion.Euler(0, Effects.R(0, 360), 0) * Vector3.forward; Splash(s.at + way * .2f, way * Effects.R(1, 2.2f) + Vector3.up * Effects.R(1, 2.2f)); } }
            s.t.SetPositionAndRotation(s.at + Vector3.up * (.7f * (1 - fall * fall) + .006f), s.turn); s.t.localScale = new Vector3(wide * Radius, since < 0 ? 3 : 1 + .8f * Mathf.Exp(-9 * since), wide * Radius); s.r.enabled = true;
            bool sign = !s.mine && s.landed && s.here; if (s.sign.enabled != sign) s.sign.enabled = sign;
            if (sign) { float far = Vector3.Distance(cam.position, s.at); s.sign.transform.SetPositionAndRotation(s.at + Vector3.up * (1.3f + (Controls.calm ? 0 : .08f * Mathf.Sin(s.age * 5))), cam.rotation); s.sign.transform.localScale = Vector3.one * (s.size * Mathf.Clamp(far * .08f, .6f, 1.6f) * Mathf.Min(1, since * 6)); s.sign.color = new Color(1, 1, 1, Mathf.InverseLerp(2.5f, 5, far)); }      // gone when close, so it never hides the way
            s.m.SetFloat(Pulse, s.mine || !s.here || Controls.calm ? 0 : 1);
            if (!s.mine && s.here && since > .3f && !Controls.plain && UnityEngine.Random.value < dt * 2.5f) Effects.Put(splash, s.at + new Vector3(Effects.R(-.3f, .3f), .08f, Effects.R(-.3f, .3f)), Vector3.up * Effects.R(1.4f, 2.1f), Effects.R(.07f, .11f), .45f, Melted, Vector3.zero);      // it spits now and then: seen from far off
        }
    }
    void Splash(Vector3 at, Vector3 v) => Effects.Put(splash, at, v, Effects.R(.09f, .17f), Effects.R(.35f, .6f), Melted, Vector3.zero);

    // ---------- acts ----------
    /// How loud: the own ones in full, the others softer the further away they are.
    float Near(int line)
    {
        if (line == Chaos.Mine) return 1; var r = Chaos.Rider(line); if (!r || !r.cam) return 0;
        return .55f * Mathf.Clamp01(1 - ((r.cam.transform.position - r.transform.position).magnitude - 5) / 20);
    }
    static void Say(Cue cue, float volume, float pitch = 1) { if (volume > .04f) Sound.Play(cue, volume, pitch); }
    Seat At(int line) => line >= 0 && line < seats.Length && seats[line].rider ? seats[line] : null;

    void Told(Act a)
    {
        if (seats == null || !kit.activeSelf) return; int me = Chaos.Mine; bool gave = a.from == me && me >= 0, got = a.to == me && me >= 0;
        switch (a.deal)
        {
            case Deal.Received:
            {
                int who = a.to >= 0 ? a.to : a.from; if (At(who) is { } s) { s.fx.Gift(); s.mouse.Gift(); }
                if (who == me) { Sound.Play(Cue.PowerReady); Haptics.Nudge(false); } break;
            }
            case Deal.Used:
            {
                float loud = Near(a.from); bool said = gave && Chaos.Waiting; if (!said) Say(Cue.PowerUse, loud); if (gave) Haptics.Nudge(false); var s = At(a.from);
                switch (a.power)
                {
                    case Power.Slippery: Say(Cue.TrapDrop, loud); break;
                    case Power.Shield: Say(Cue.ShieldUp, loud); break;
                    case Power.Turbo: Say(Cue.Turbo, loud); if (s != null) { if (!said) s.mouse.WindUp(); s.fx.Kick(); } break;
                    case Power.Wind: if (s != null) { s.mouse.Gift(); s.fx.Shine(s.rider.transform.position + s.rider.transform.forward * .6f + Vector3.up * .5f, 5, 1.4f); } break;
                }
                break;
            }
            case Deal.NoTarget: case Deal.NoRoom: case Deal.Refused: if (gave && (a.deal != Deal.Refused || Chaos.Waiting)) Sound.Play(Cue.PowerNo); break;
            case Deal.Warned:
                if (At(a.to) is { } w) { w.gusted = true; w.gustFrom = a.from; w.warn = w.blow = 0; if (At(a.from) is { } f) w.head = f.rider.transform.position; }
                if (got) { Sound.Play(Cue.WindWarn); Haptics.Nudge(false); } break;
            case Deal.Hit:
            {
                float loud = Mathf.Max(Near(a.to), gave ? .75f : 0); var s = At(a.to); if (got) Haptics.Nudge(true);
                if (a.power == Power.Wind) { Say(Cue.WindBlast, loud); if (s != null) { float way = Side(a.to); s.mouse.Blown(way); Arrive(s, way, true); } }
                else { Say(Cue.TrapHit, loud); if (s != null) { s.mouse.Slip(); for (int i = Effects.Few(14); i > 0; i--) { Vector3 way = Quaternion.Euler(0, Effects.R(0, 360), 0) * Vector3.forward; Splash(s.rider.transform.position - Vector3.up * .44f + way * .3f, way * Effects.R(1, 2.6f) + Vector3.up * Effects.R(1.2f, 2.8f) + s.rider.transform.forward * s.rider.speed * .6f); } } }
                break;
            }
            case Deal.Blocked:
            {
                Say(Cue.ShieldBlock, Mathf.Max(Near(a.to), gave ? .6f : 0)); if (got) Haptics.Nudge(false); if (At(a.to) is not { } s) break;
                Vector3 at = s.rider.transform.position, from = a.power == Power.Slippery ? -Vector3.up * .6f + s.rider.transform.forward : At(a.from) is { } f ? f.rider.transform.position - at : -s.rider.transform.forward;
                s.from = from.normalized; s.hit = 0; s.fx.Shine(at + Vector3.up * .4f + s.from * .9f, 12, 2.4f); if (a.power == Power.Wind) Arrive(s, Side(a.to), false); break;
            }
            case Deal.Spared: Say(Cue.WindBlast, Near(a.to) * .4f, 1.12f); if (At(a.to) is { } p) Arrive(p, Side(a.to), false); break;
            case Deal.Expired:
            {
                int who = a.to >= 0 ? a.to : a.from; if (a.power is not (Power.Shield or Power.Turbo)) break;                         // a trap goes quietly
                Say(Cue.PowerEnd, Near(who), a.power == Power.Shield ? 1.12f : 1); if (At(who) is not { } s) break;
                if (a.power == Power.Turbo) { s.mouse.Unwind(); s.fx.Sigh(); } else s.fx.Shine(s.rider.transform.position + Vector3.up * .5f, 8, 2.2f); break;
            }
        }
    }
}
