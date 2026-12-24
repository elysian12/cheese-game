using UnityEngine;

/// Crumbs, dust, sparkles and confetti. Listens to the ride, never touches it.
/// Every kind is one particle system with a fixed number of particles, made with the scene and used again and again: nothing is created or destroyed while riding.
/// All but the crumbs share one small picture (T_Fx) and one material. The sizes of the pools are the budget: see Builder.Fx.
public class Effects : MonoBehaviour
{
    public ParticleSystem crumbs, dust, rings, sparks, confetti, lines, drops, alert;
    [Tooltip("The mouse's head")] public Transform head;

    static readonly Color32 Gold = new(255, 226, 92, 255), Pale = new(255, 248, 214, 255), Dust = new(255, 246, 230, 220), Water = new(150, 214, 245, 235), White = new(255, 255, 255, 200);
    static readonly Color32[] Party = { new(255, 122, 108, 255), new(255, 222, 96, 255), new(136, 206, 250, 255), new(160, 226, 140, 255), new(255, 170, 204, 255), new(255, 250, 238, 255) };
    CheeseRider rider; float sinceFinish = -1, sinceDrop, sinceLine, sinceStar, sinceDust; int waves; bool sprint;

    static float Share => Controls.plain ? .3f : 1;                               // fewer effects: a third of the pieces, no speed lines, no confetti storm
    internal static int Few(int n) => Mathf.CeilToInt(n * Share);

    void Start() { rider = GetComponent<CheeseRider>(); rider.Happened += Ridden; }

    Vector3 Ground => transform.position - transform.up * (Tuning.WheelRadius - .03f);
    internal static float R(float lo, float hi) => Random.Range(lo, hi);

    internal static void Put(ParticleSystem p, Vector3 at, Vector3 v, float size, float life, Color32 c, Vector3 turn)
    {
        p.Emit(new ParticleSystem.EmitParams { position = at, velocity = v, startSize = size, startLifetime = life, startColor = c, rotation3D = turn, applyShapeToPosition = false }, 1);
    }
    internal static void Put(ParticleSystem p, Vector3 at, Vector3 v, float size, float life, Color32 c) => Put(p, at, v, size, life, c, new Vector3(0, 0, R(0, 360)));

    void Ridden(RideEvent what, float amount)
    {
        Vector3 at = Ground, ahead = transform.forward * rider.speed;
        switch (what)
        {
            case RideEvent.Jump: Puffs(at, Few(9), 1.7f, .32f, ahead * .3f); Bits(at, Few(4), 2.2f, ahead * .5f); break;
            case RideEvent.Land:
                if (amount < 2.5f) break; float hit = Mathf.InverseLerp(2.5f, 11, amount);
                Puffs(at, Few(5 + (int)(8 * hit)), 1.6f + 1.7f * hit, .22f + .12f * hit, ahead * .55f); Bits(at, Few(3 + (int)(8 * hit)), 2 + 1.6f * hit, ahead * .6f);
                if (hit > .35f && !Controls.plain) Ring(at, .9f + 1.1f * hit, .34f, White); break;
            case RideEvent.Bump: Puffs(at, Few(8), 2, .26f, Vector3.zero); Bits(at, Few(8), 2.6f, transform.right * amount * 2); Stars(head.position, Few(4), 1.8f, .13f, .55f, Pale); break;
            case RideEvent.Critical: Put(alert, transform.InverseTransformPoint(head.position + Vector3.up * .5f), Vector3.up * .3f, .42f, .75f, Color.white, Vector3.zero); sinceDrop = 0; break;
            case RideEvent.Recover: Stars(head.position, Few(12), 1.9f, .22f, .65f, Gold, ahead * .9f); break;
            case RideEvent.Topple: Bits(at, Few(12), 2.8f, Vector3.zero); Puffs(at, Few(8), 1.8f, .3f, Vector3.zero); break;
            case RideEvent.Fall: Drops(Few(6)); break;
            case RideEvent.Respawn: Puffs(at + Vector3.up * .1f, Few(12), 2.2f, .38f, Vector3.zero); Stars(head.position, Few(5), 1.2f, .14f, .6f, Pale); break;
            case RideEvent.Checkpoint:
                Stars(at + Vector3.up * .5f, Few(30), 4.2f, .27f, .9f, Gold, ahead * .7f); if (!Controls.plain) { Ring(at, 2.6f, .5f, Gold); Ring(at, 1.6f, .38f, Pale); } break;
            case RideEvent.Finish: sinceFinish = 0; waves = 0; Stars(at + Vector3.up * .8f, Few(30), 4.4f, .3f, 1.1f, Gold); if (!Controls.plain) Ring(at, 3, .6f, Gold); break;
        }
    }

    void Puffs(Vector3 at, int n, float speed, float size, Vector3 with)
    {
        float first = R(0, 360); for (int i = 0; i < n; i++) { Vector3 way = Quaternion.Euler(0, first + 360f * i / n + R(-14, 14), 0) * Vector3.forward; Put(dust, at + way * .22f, way * speed * R(.6f, 1) + Vector3.up * R(.2f, .8f) + with, size * R(.7f, 1.25f), R(.32f, .55f), Dust); }
    }
    void Bits(Vector3 at, int n, float speed, Vector3 with)
    {
        for (int i = 0; i < n; i++) { Vector3 way = Quaternion.Euler(0, R(0, 360), 0) * Vector3.forward; Put(crumbs, at + way * .15f, way * speed * R(.3f, .8f) + Vector3.up * speed * R(.5f, 1.1f) + with, R(.035f, .085f), R(.45f, .75f), Color.white, new Vector3(R(0, 360), R(0, 360), R(0, 360))); }
    }
    void Stars(Vector3 at, int n, float speed, float size, float life, Color32 c, Vector3 with = default)
    {
        for (int i = 0; i < n; i++) { Vector3 way = Random.onUnitSphere; way.y = Mathf.Abs(way.y) * .9f + .15f; Put(sparks, at + way * .25f, way * speed * R(.55f, 1) + with, size * R(.6f, 1.2f), life * R(.7f, 1.1f), i % 4 == 3 ? Pale : c); }
    }
    void Drops(int n)
    {
        for (int i = 0; i < n; i++) { float side = R(-1, 1); Vector3 way = transform.right * side * 1.5f + Vector3.up * R(1.2f, 2.1f) - transform.forward * R(0, .5f) + transform.forward * rider.speed * .8f; Put(drops, head.position + Vector3.up * .22f + transform.right * side * .2f, way, R(.10f, .15f), R(.4f, .6f), Water, new Vector3(0, 0, -side * 35)); }
    }
    /// Lies on the deck and spreads out.
    void Ring(Vector3 at, float size, float life, Color32 c)
    {
        Vector3 up = rider.floor ? rider.floor.transform.up : Vector3.up; Put(rings, at + up * .03f, transform.forward * rider.speed * .35f, size, life, c, Quaternion.LookRotation(-up, transform.forward).eulerAngles);
    }

    void Update()
    {
        var r = rider; var s = r.settings; float dt = Time.deltaTime; bool rolling = r.grounded && !r.Toppled && !r.hold && !r.finished;
        var trail = crumbs.emission; trail.rateOverTime = r.grounded ? (r.speed * 1.3f + boost * 22) * Share : 0;
        float fast = rolling ? Mathf.InverseLerp(s.cruiseSpeed * 1.05f, s.sprintSpeed, r.speed) : 0;
        if (rolling && r.input.sprint && !sprint && r.speed < s.sprintSpeed * .8f) Puffs(Ground - transform.forward * .3f, Few(5), 1.1f, .24f, -transform.forward * 1.2f);       // kicks off
        sprint = r.input.sprint;
        if (fast + boost > 0 && rolling && !Controls.plain && (sinceLine += dt * (8 + 16 * fast + 14 * boost)) > 1)
        {
            sinceLine = 0; float a = R(-105, 105) * Mathf.Deg2Rad, far = R(.75f, 1.35f);                          // around the mouse, never in front of it
            Put(lines, transform.position + transform.right * Mathf.Sin(a) * far + Vector3.up * (.25f + Mathf.Cos(a) * far * .9f) + transform.forward * R(.8f, 2.4f), -transform.forward * R(5, 8), R(.06f, .09f), R(.24f, .36f), boost > 0 ? new Color32(255, 232, 160, 235) : new Color32(255, 252, 242, (byte)(120 + 110 * fast)), Vector3.zero);
        }
        if (r.floor && rolling && Mathf.Abs(r.balance.Lean) > s.stableLean && (sinceDust += dt * 9 * Share) > 1) { sinceDust = 0; Put(dust, Ground, transform.right * -Mathf.Sign(r.balance.Lean) * 1.1f + Vector3.up * .4f, R(.12f, .2f), .35f, Dust); }   // scrapes round the bend
        bool scared = rolling && r.balance.State == BalanceState.Critical || !r.grounded && !r.finished && r.transform.position.y < lastGround - 2.5f;
        if (r.grounded) lastGround = r.transform.position.y;
        if (scared && (sinceDrop += dt * 7 * Mathf.Max(Share, .5f)) > 1) { sinceDrop = 0; Drops(1); }
        if (r.Toppled && (sinceStar += dt * 14 * Share) > 1) { sinceStar = 0; float a = Time.time * 9; Put(sparks, head.position + new Vector3(Mathf.Cos(a) * .3f, .3f, Mathf.Sin(a) * .3f), Vector3.up * .2f, .17f, .45f, Gold); }     // seeing stars
        if (boost > 0 && rolling && (sinceGlow += dt * 14 * Share) > 1) { sinceGlow = 0; Put(sparks, Ground - transform.forward * .35f + transform.right * R(-.25f, .25f) + Vector3.up * R(.05f, .4f), -transform.forward * R(.5f, 2) + Vector3.up * R(.4f, 1.4f), R(.12f, .2f), R(.35f, .55f), Gold); }
        if (leads && rolling && !Controls.plain && !Controls.calm && (sinceSpark += dt * 7) > 1) { sinceSpark = 0; Put(sparks, transform.position - transform.forward * .45f + transform.right * R(-.35f, .35f) + Vector3.up * R(-.3f, .5f), Vector3.up * .35f, R(.1f, .17f), .7f, Gold); }
        if (sinceFinish >= 0) Celebrate(dt);
    }
    float lastGround;

    // ---- Cheese Chaos: called by PowerFeel ----
    [System.NonSerialized] public float boost; float sinceGlow;                   // 1 while Turbo Roll lasts: more lines, crumbs and golden sparks
    public void Gift() => Stars(head.position + Vector3.up * .15f, Few(9), 1.5f, .2f, .6f, Gold, transform.forward * rider.speed * .9f);
    public void Kick() { Vector3 back = -transform.forward; Puffs(Ground + back * .3f, Few(9), 1.6f, .3f, back * 1.5f); Bits(Ground, Few(12), 2.8f, back * 1.5f); if (!Controls.plain) Ring(Ground, 1.5f, .34f, Gold); }
    public void Sigh() => Puffs(Ground, Few(6), 1.1f, .24f, transform.forward * rider.speed * .5f);
    public void Shine(Vector3 at, int n, float speed) => Stars(at, Few(n), speed, .2f, .55f, Gold, transform.forward * rider.speed * .9f);

    /// First in a race: a few sparkles stay behind on the deck.
    [System.NonSerialized] public bool leads; float sinceSpark;
    /// Won the race: the cannons once more, and for longer.
    public void Win() { sinceFinish = 0; waves = 0; rounds = Controls.calm ? 2 : 7; Stars(transform.position + Vector3.up * .8f, Few(24), 4.4f, .3f, 1.1f, Gold); }
    int rounds = 4;

    /// Two paper cannons, one each side, four times; gold glitter in between.
    void Celebrate(float dt)
    {
        sinceFinish += dt; if (sinceFinish > 6) { sinceFinish = -1; return; }
        if (waves < (Controls.plain ? 1 : rounds) && sinceFinish > waves * .75f)
        {
            for (int i = 0; i < Few(waves == 0 ? 40 : 22); i++)
            {
                float side = (i & 1) * 2 - 1; Vector3 from = transform.position + transform.right * side * 1.5f - Vector3.up * .4f, way = -transform.right * side * R(.2f, 1.6f) + Vector3.up * R(5, 9) + transform.forward * R(-1.5f, 1.5f);
                Put(confetti, from, way, R(.09f, .17f), R(2, 3.1f), Party[i % Party.Length], new Vector3(R(0, 360), R(0, 360), R(0, 360)));
            }
            waves++;
        }
        if ((sinceStar += dt * 9 * Share) > 1) { sinceStar = 0; Vector3 o = Random.insideUnitSphere * 1.3f; Put(sparks, transform.position + Vector3.up * .9f + o, Vector3.up * .3f, R(.12f, .24f), .7f, Gold); }
    }
}
