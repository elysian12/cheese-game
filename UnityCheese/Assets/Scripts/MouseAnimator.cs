using System;
using UnityEngine;

/// Brings the mouse to life on its 31 bones. Only looks: it reads the ride and never writes to it, and no collider hangs under anything it moves.
/// Every pose is an extra turn on top of the modelled one, in the mouse's own directions (x nods forward, y looks right, z tips left), so layers simply add up.
/// Springs carry the weight: ears, tail and scarf trail behind the body, and every start and stop overshoots a little.
[DefaultExecutionOrder(20)]
public class MouseAnimator : MonoBehaviour
{
    public Transform mouse;
    public Renderer[] lids;                                                       // left, right; drawn only while an eye is closing

    class Bone
    {
        public Transform t; public Vector3 turn; Quaternion before, after;
        public Bone(Transform bone, Transform root) { t = bone; Quaternion up = Quaternion.Inverse(root.rotation); after = up * bone.rotation; before = Quaternion.Inverse(up * bone.parent.rotation); }
        public void Apply() { t.localRotation = before * Quaternion.Euler(turn) * after; turn = default; }
    }

    /// Bouncy: hz is how fast it swings, damp 1 stops dead, .3 rings on.
    struct Spring
    {
        public float x, v;
        public float Step(float to, float hz, float damp, float dt)
        {
            float w = hz * 2 * Mathf.PI; int n = Mathf.Max(1, Mathf.CeilToInt(dt * 120 - .01f)); dt /= n;
            for (; n > 0; n--) { v += ((to - x) * w * w - 2 * damp * w * v) * dt; x += v * dt; }
            return x;
        }
    }

    const float Seat = Tuning.WheelRadius * 2 - .015f;
    CheeseRider rider; Transform eye;
    Bone[] all; Bone hips, chest, head, scarf; Bone[] arm, fore, hand, thigh, shin, foot, ear, tip, tail, endA, endB;
    float t, was, yawWas, idle, fast, air, panic, cheer, fear, gust, brake, turn, push, rise, wind, sinceJump = 9, sinceLand = 9, sinceFinish, sinceCheck = 9, sinceBump = 9, blink = 9, nextBlink = 1.5f, nextLook, nextTwitch = 2, lookX, lookY, bumpWay;
    float cheerYaw; int hop = -1; bool twice, wink;
    Spring squash, lift, bodyX, bodyY, bodyZ, headX, headY; readonly Spring[] raise = new Spring[2], sweep = new Spring[2], earX = new Spring[2], earZ = new Spring[2], tipX = new Spring[2];
    readonly Spring[] tailX = new Spring[5], tailY = new Spring[5], endX = new Spring[3], endY = new Spring[3];
    readonly System.Random dice = new(7);

    static float Calm => Controls.calm ? .3f : 1;                                 // less motion: the same poses, hardly any bounce

    void Start()
    {
        rider = GetComponent<CheeseRider>(); eye = rider.cam.transform; rider.Happened += Ridden;
        var bones = new System.Collections.Generic.List<Bone>(); var parts = mouse.GetComponentsInChildren<Transform>();
        Bone B(string name) { var b = new Bone(Array.Find(parts, p => p.name == name), mouse); bones.Add(b); return b; }
        Bone[] Two(string name) => new[] { B(name + ".L"), B(name + ".R") };
        Bone[] Row(string name, int n) { var r = new Bone[n]; for (int i = 0; i < n; i++) r[i] = B(name + (i + 1)); return r; }
        hips = B("Hips"); chest = B("Chest"); head = B("Head"); scarf = B("Scarf");
        arm = Two("UpperArm"); fore = Two("ForeArm"); hand = Two("Hand"); thigh = Two("Thigh"); shin = Two("Shin"); foot = Two("Foot"); ear = Two("Ear"); tip = Two("EarTip");
        tail = Row("Tail", 5); endA = Row("ScarfA", 3); endB = Row("ScarfB", 2); all = bones.ToArray();
        was = rider.transform.position.y; yawWas = rider.transform.eulerAngles.y;
    }

    void Ridden(RideEvent what, float amount)
    {
        switch (what)
        {
            case RideEvent.Jump: sinceJump = 0; squash.v -= 4.2f; bodyX.v += 260; Flick(1); break;        // the crouch plays while the wheel already leaves the ground: no waiting for the jump
            case RideEvent.Land:
                float hit = Mathf.InverseLerp(1, 11, amount); if (amount < 1.5f) break;
                sinceLand = 0; squash.v -= 1.8f + 5.4f * hit; bodyX.v += 140 + 300 * hit; headX.v += 260 * hit; lift.x *= .3f; lift.v = 0; for (int i = 0; i < 2; i++) { raise[i].v -= 620 * hit; earX[i].v += 260 * hit; }
                if (hit > .55f) Blink(); break;
            case RideEvent.Critical: Flick(-1.6f); break;
            case RideEvent.Recover: squash.v -= .9f; wink = true; blink = 0; Flick(1); break;               // phew
            case RideEvent.Bump: sinceBump = 0; bumpWay = amount; bodyZ.v -= amount * 320; squash.v -= 1.6f; Blink(); break;
            case RideEvent.Checkpoint: sinceCheck = 0; squash.v += 1.6f; Flick(1.4f); break;
            case RideEvent.Respawn: was = rider.transform.position.y; yawWas = rider.transform.eulerAngles.y; rise = turn = push = panic = air = 0; squash = new Spring { x = -.3f * Calm, v = 3 * Calm }; lift = default; Blink(); twice = true; break;
            case RideEvent.Finish: sinceFinish = 0; hop = -1; break;
        }
    }

    /// Greets whoever taps it: a hop, one arm up, a wink.
    public void Cheer() { sinceCheck = 0; squash.v += 3.4f; lift.v += 4.5f * Calm; Flick(1.6f); wink = true; blink = 0; }

    /// Won the race: the finish dance again, longer and with turns. It starts once the rider is over the line.
    public void Win() { hops = 13; sinceFinish = 0; hop = -1; Flick(1.6f); }
    /// For the winner: claps, or waves with one arm.
    public void Applaud(bool wave) { claps = true; waves = wave; Flick(1); }
    int hops = 5; bool claps, waves; float fan, spin;

    // ---- Cheese Chaos: set and called by PowerFeel. Never set anywhere else, and then every pose is the same as without. ----
    [NonSerialized] public bool slipping, boosting, bracing; [NonSerialized] public float windWay;      // windWay: +1 the gust pushes to the right
    float slide, boost, brace, sinceWind = 9;
    public void Gift() { squash.v += 1.1f; Flick(1.2f); }
    /// Turbo: a crouch and a lean back while the wheel is already off, let go a moment later.
    public void WindUp() { sinceWind = 0; squash.v -= 3.2f; bodyX.v -= 220; Flick(1); }
    /// Turbo over: ears and scarf catch up.
    public void Unwind() { squash.v += 1.8f; bodyX.v += 190; Flick(-1.6f); for (int i = 0; i < 3; i++) endX[i].v -= 190; }
    public void Blown(float way) { sinceBump = 0; bumpWay = way; bodyZ.v -= way * 380; squash.v -= 1.2f; for (int i = 0; i < 3; i++) endY[i].v -= way * 240; for (int i = 0; i < 2; i++) earZ[i].v += (i * 2 - 1) * way * 220; Blink(); }
    public void Slip() { squash.v -= 1.5f; Flick(2); for (int i = 0; i < 2; i++) raise[i].v += 480; blink = 9; }

    void Flick(float up) { for (int i = 0; i < 2; i++) { earX[i].v += 200 * up; earZ[i].v -= 60 * up; } }
    void Blink() { blink = 0; wink = false; }

    static void Ease(ref float w, bool on, float time, float dt) => w = Mathf.MoveTowards(w, on ? 1 : 0, dt / time);
    static float Soft(float w) => w * w * (3 - 2 * w);
    float Dice(float lo, float hi) => lo + (hi - lo) * (float)dice.NextDouble();
    float Wave(float hz, float phase = 0) => Mathf.Sin((t * hz + phase) * 2 * Mathf.PI);

    void LateUpdate()
    {
        float dt = Mathf.Min(Time.deltaTime, 1 / 30f); if (dt <= 0) return;
        var r = rider; var s = r.settings; float calm = Calm, lean = r.balance.Lean, tilt = Mathf.Abs(lean), y = r.transform.position.y, yaw = r.transform.eulerAngles.y, speed = r.speed / s.cruiseSpeed;
        t += dt; sinceJump += dt; sinceLand += dt; sinceCheck += dt; sinceBump += dt; blink += dt; sinceFinish = r.finished ? sinceFinish + dt : 0;

        // ---- what is going on, each eased in and out ----
        bool off = !r.grounded && !r.Toppled, lost = r.Toppled || off && rise < -11 && !r.finished, live = !r.finished && !lost;
        float now = off ? Mathf.Clamp((y - was) / dt, -20, 12) : 0; rise += (now - rise) * (1 - Mathf.Exp(-dt * 22)); was = y;
        turn += (Mathf.DeltaAngle(yawWas, yaw) / dt - turn) * (1 - Mathf.Exp(-dt * 9)); yawWas = yaw;
        float drive = r.grounded && live ? r.input.sprint ? 1 : r.input.brake ? -1 : 0 : 0; push += (drive - push) * (1 - Mathf.Exp(-dt * 7));
        Ease(ref idle, r.hold || live && r.grounded && r.speed < .4f, .35f, dt); Ease(ref air, off, off ? .09f : .06f, dt); Ease(ref panic, lost, .14f, dt); Ease(ref cheer, r.finished, .2f, dt); Ease(ref brake, drive < 0, .2f, dt); Ease(ref fan, claps, .3f, dt);
        Ease(ref slide, slipping && live, .16f, dt); Ease(ref boost, boosting && live, .22f, dt); Ease(ref brace, bracing && live, .14f, dt); float before = sinceWind; sinceWind += dt; float wound = sinceWind < .2f ? Mathf.Sin(sinceWind / .2f * Mathf.PI) : 0;
        if (before < .15f && sinceWind >= .15f) { squash.v += 3.6f; bodyX.v += 380; Flick(-1.4f); }                // and off
        fast += (Mathf.InverseLerp(1, s.sprintSpeed / s.cruiseSpeed, speed) - fast) * (1 - Mathf.Exp(-dt * 6));
        fear += ((live ? Mathf.InverseLerp(s.stableLean * .8f, s.criticalLean, tilt) : 0) - fear) * (1 - Mathf.Exp(-dt * 14));
        wind += (Mathf.Min(speed, 1.7f) - wind) * (1 - Mathf.Exp(-dt * 5)); gust = .5f + .5f * Mathf.Sin(t * 1.7f) * Mathf.Sin(t * 2.9f + 1);
        float up = Mathf.Clamp01(rise / 7) * air, down = Mathf.Clamp01(-rise / 8) * air, ride = 1 - Mathf.Max(idle, Mathf.Max(Soft(panic), Soft(cheer)));

        // ---- the finish: a crouch, five big hops with both arms up, then a happy bounce for as long as it takes ----
        float leap = 0, beat = 0, flex = 0; spin = 0;
        if (r.finished)
        {
            float u = (sinceFinish - .2f) / .56f; int k = Mathf.FloorToInt(u); float f = u - k;
            if (k != hop && k <= hops && hop >= 0) { if (!r.puppet) Sound.Play(Cue.Land, .3f, 1.25f); Blink(); }                // the paws touch down: heard and seen together
            hop = k;
            if (u < 0) flex = -.13f * Mathf.Sin((sinceFinish / .2f) * Mathf.PI * .5f);
            else { float big = k < hops ? 1 : .22f; if (hops > 5 && k < hops && k % 4 == 2 && !Controls.calm) { big = 1.5f; spin = 360 * Soft(f); }          // every fourth hop goes once around
                 leap = .15f * big * 4 * f * (1 - f); flex = big * (.09f * Mathf.Sin(f * Mathf.PI) - .14f * Mathf.Pow(Mathf.Abs(2 * f - 1), 7)); beat = (k & 1) == 0 ? 1 : -1; }
        }

        // ---- body ----
        float breath = Mathf.Sin(t * Mathf.Lerp(2.3f, 6.5f, Mathf.Max(fear, fast * .6f))), steady = Mathf.Rad2Deg * lean;
        float shake = Mathf.Sin(t * 24) * .13f * Mathf.Rad2Deg * fear * calm;
        bodyX.Step(-push * 7 + fast * 24 - brake * 12 - up * 12 + down * 9 - idle * 2 - wound * 14 + boost * 8 - slide * 8 + brace * 7, 2.6f, .42f, dt);
        bodyY.Step(Mathf.Clamp(turn * .09f, -12, 12) + (slide > 0 ? Wave(1.9f) * 13 * slide : 0), 2.2f, .5f, dt);
        bodyZ.Step(-Mathf.Clamp(r.balance.Rate * 5, -14, 14) * (live ? 1 : 0) + brace * windWay * 11, 3, .4f, dt);                        // thrown the other way as the wheel tips
        squash.Step(-.03f * fast + .11f * up + .03f * down - .02f * brake - .13f * wound - .05f * brace, 3.4f, .33f, dt); float q = Mathf.Clamp((squash.x + flex) * calm, -.32f, .2f) + breath * .006f;
        lift.Step(panic > 0 ? .17f : Mathf.Clamp(.015f - rise * .019f, 0, .17f) * air, 3.6f, .8f, dt);              // floats off the seat on the way down

        mouse.localPosition = Vector3.up * (Seat + Mathf.Abs(Mathf.Sin(r.WheelAngle * 2)) * .025f * Mathf.Min(speed, 1.5f) + (Mathf.Max(0, lift.x) + leap) * Mathf.Max(calm, .4f));
        mouse.localRotation = Quaternion.Euler(0, spin, (r.Toppled || r.finished ? 0 : 1) * shake + steady * .6f);
        float wide = 1 / Mathf.Sqrt(1 + q); mouse.localScale = new Vector3(wide, 1 + q, wide);
        float give = Mathf.Clamp(squash.x * calm, -.3f, .2f) * .2f; r.leanPivot.localScale = new Vector3(1 - give * .5f, 1 + give, 1 - give * .5f);     // the cheese gives a little too, from the ground up
        if (slide > 0) r.leanPivot.localRotation = Quaternion.Euler(0, Wave(2.9f) * 9 * slide * Mathf.Max(calm, .4f), -steady + Wave(2.1f, .3f) * 3 * slide * calm);      // the wheel shimmies; CheeseRider sets it straight again every frame

        hips.turn = new Vector3(bodyX.x * .3f, 0, steady * .14f + bodyZ.x * .5f);
        chest.turn = new Vector3(bodyX.x * .7f + breath * 1.2f, bodyY.x, steady * .24f + bodyZ.x * .7f);
        chest.t.localScale = Vector3.one * (1 + breath * .012f * (1 + idle));

        // ---- head: stays level, looks where the ride goes, glances about when nothing happens ----
        if (t > nextLook) { nextLook = t + Dice(.8f, 2.2f); float free = Mathf.Lerp(.35f, 1, idle); lookY = Dice(-26, 26) * free; lookX = Dice(-7, 7) * free; }
        float seeY = Mathf.Clamp(turn * .22f, -26, 26) + lookY * (1 - fear) * (1 - cheer) * (1 - fast * .7f), seeX = lookX - bodyX.x * .8f - up * 4 + down * 8 + fear * 6 - slide * 10 + brace * 6;
        if (r.finished) { Vector3 to = r.transform.InverseTransformPoint(eye.position); cheerYaw = Mathf.MoveTowards(cheerYaw, Mathf.Clamp(Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, -75, 75), dt * 160); seeY = cheerYaw * .72f; seeX = -8 + Wave(1.8f) * 5; chest.turn.y += cheerYaw * .28f; chest.turn.z += beat * 5 * calm; } else cheerYaw = 0;
        if (panic > 0) { seeX = -16; seeY = Wave(2.6f) * 24 * panic; }
        headX.Step(seeX, 2.4f, .5f, dt); headY.Step(seeY, idle > .5f ? 3.2f : 2.2f, .62f, dt);
        head.turn = new Vector3(headX.x, headY.x, steady * .12f - bodyZ.x * .5f + (r.finished ? beat * 7 * calm : 0) + (sinceBump < .4f ? bumpWay * 10 * Mathf.Sin(sinceBump / .4f * Mathf.PI) : 0));

        // ---- arms: out to the high side as a balancing pole, circling in a panic, back when fast, up for joy ----
        float pump = sinceCheck < .75f ? Mathf.Sin(Mathf.Sqrt(sinceCheck / .75f) * Mathf.PI) * (1 - fear) : 0, mill = 2.7f + panic * 1.2f, wild = Mathf.Max(Mathf.Max(fear * fear, panic), slide * .5f) * Mathf.Max(calm, .45f);
        for (int i = 0; i < 2; i++)
        {
            float side = i == 0 ? -1 : 1, phase = i * .42f, a = Wave(mill, phase), b = Wave(mill, phase + .25f);
            float high = ride * (Mathf.Clamp(-side * lean * 105, -48, 78) + fear * 24 - fast * 16 + breath * 1.5f + up * 66 + down * 74 + down * a * 22 + slide * 30 + brace * 18 - wound * 18 - boost * 8) - idle * 16 + panic * 66 + Soft(cheer) * (70 + (beat == side ? 16 : -6)) + a * 50 * wild + (i == 1 ? pump * 92 : pump * 14);
            float front = ride * (-fast * 30 + brake * 16 + side * lean * 14 - up * 34 + down * 8 + brace * 34 + wound * 18 - boost * 12) + b * 50 * wild + idle * 12 + pump * 14;
            float clap = 0; if (fan > 0) { float w = Soft(fan), hit = Wave(waves ? 1.7f : 2.4f); bool tall = waves && i == 1; high = Mathf.Lerp(high, tall ? 78 : waves ? -10 : 27, w); front = Mathf.Lerp(front, tall ? 6 : waves ? 14 : 52 + 20 * hit, w); clap = tall ? hit * 26 * w * Mathf.Max(calm, .6f) : 0; }       // clapping: the paws meet in front of the chest
            raise[i].Step(high, 3.4f, .45f, dt); sweep[i].Step(front, 3, .5f, dt);
            arm[i].turn = new Vector3(0, -side * sweep[i].x, side * raise[i].x);
            fore[i].turn = new Vector3(0, -side * (idle * 14 + Mathf.Clamp(-raise[i].v * .02f, -16, 16)), side * (Mathf.Clamp(raise[i].x * .25f, -8, 22) - Mathf.Clamp(raise[i].v * .035f, -18, 18) + clap));   // the lower arm drags behind the upper
            hand[i].turn = new Vector3(0, 0, side * (-Mathf.Clamp(raise[i].v * .04f, -25, 25) + 10 * fear));

            // ---- legs: stay on the cheese, stretch when lifted off it, paddle in a fall ----
            float hang = Mathf.Clamp01((lift.x + leap) / .12f), kick = Wave(3.4f, i * .5f) * panic * 34;
            thigh[i].turn = new Vector3(hang * 42 + kick, 0, 0); shin[i].turn = new Vector3(-hang * 26 + kick * .6f, 0, 0); foot[i].turn = new Vector3(hang * 34, 0, 0);

            // ---- ears: streamline, flatten in fear, stand up on the way down, twitch when idle ----
            earX[i].Step(-fast * 30 - wind * 5 - up * 44 + down * 30 + panic * 14 + cheer * 6 - bodyX.x * .3f + Wave(7.3f, i * .3f) * fast * 3 - boost * 13 + slide * 20 - brace * 12, 3.6f, .24f, dt);
            earZ[i].Step(fear * 24 + fast * 6 + idle * 3 - down * 8 - side * bodyZ.x * .6f - cheer * 6, 3.2f, .3f, dt);
            tipX[i].Step(earX[i].x, 2.9f, .26f, dt);
            ear[i].turn = new Vector3(earX[i].x * .75f, side * fast * 8, -side * earZ[i].x); tip[i].turn = new Vector3((tipX[i].x - earX[i].x) * 1.3f + tipX[i].x * .35f, 0, -side * earZ[i].x * .4f);
        }
        if (t > nextTwitch) { nextTwitch = t + Dice(1.2f, 4); int i = dice.Next(2); earX[i].v -= 260; earZ[i].v += 160; }

        // ---- tail and scarf: each piece follows the one before it ----
        float wag = Mathf.Lerp(Wave(.42f) * 5, Wave(2.4f) * 15, cheer) + Wave(2.6f) * 11 * fear, high0 = Mathf.Clamp(-rise * 2, -15, 17) * air + fast * 3 + panic * 8 - squash.x * 40 * calm + cheer * 5;
        for (int i = 0; i < 5; i++)
        {
            tailY[i].Step(i == 0 ? wag - lean * 24 - Mathf.Clamp(turn * .07f, -9, 9) : tailY[i - 1].x * 1.08f, 3.6f - i * .3f, .38f, dt); tailX[i].Step(i == 0 ? high0 : tailX[i - 1].x, 3.8f - i * .3f, .36f, dt);
            tail[i].turn = new Vector3(tailX[i].x, tailY[i].x, 0);
        }
        float blow = -20 + 20 * Mathf.Min(wind, 1) + 10 * fast + Mathf.Clamp(-rise * 2.4f, -16, 24) * air + panic * 14, flap = (1.5f + 3.5f * Mathf.Min(wind, 1) * (.6f + .8f * gust) + 5 * fast + 4 * air + 6 * panic) * Mathf.Max(calm, .5f), beatHz = 1.6f + 1.9f * wind;
        flutter += dt * beatHz;
        for (int i = 0; i < 3; i++)
        {
            endX[i].Step(i == 0 ? blow : endX[i - 1].x, 2.6f - i * .3f, .4f, dt); endY[i].Step(i == 0 ? -Mathf.Clamp(turn * .16f, -20, 20) - lean * 14 : endY[i - 1].x, 2.6f - i * .3f, .4f, dt);
            float w = Mathf.Sin((flutter - i * .2f) * 2 * Mathf.PI) * flap * (1 + i * .35f), w2 = Mathf.Sin((flutter * 1.13f - i * .22f + .37f) * 2 * Mathf.PI) * flap * (1 + i * .35f);
            endA[i].turn = new Vector3(endX[i].x * .62f + w, endY[i].x * .7f + w2 * .5f, 0);
            if (i < 2) endB[i].turn = new Vector3(endX[i].x * .8f + w2, endY[i].x * .8f - w * .5f, 0);
        }
        scarf.turn = new Vector3(-bodyX.x * .15f, 0, 0);

        foreach (var b in all) b.Apply();
        Eyes(dt);
    }
    float flutter;

    /// Lids slide down for a blink and up from below for a happy squint. Wide open in a scare: no blinking then.
    void Eyes(float dt)
    {
        if (blink > .17f && twice) { twice = false; blink = 0; }
        if (t > nextBlink) { nextBlink = t + Dice(1.8f, 4.6f); if (fear < .3f && panic == 0 && slide == 0) { Blink(); twice = dice.Next(5) == 0; } }
        float shut = blink < .05f ? blink / .05f : blink < .085f ? 1 : Mathf.Clamp01(1 - (blink - .085f) / .085f);
        float joy = r2(sinceFinish);
        for (int i = 0; i < 2; i++)
        {
            float v = wink && i == 0 ? 0 : shut, open = joy > v ? joy : v; bool seen = open > .02f; if (lids[i].enabled != seen) lids[i].enabled = seen;
            if (seen) lids[i].transform.localRotation = Quaternion.Euler((joy > v ? 1 : -1) * 135 * (1 - open), 0, 0);
        }
        static float r2(float s) => s < .75f ? 0 : Mathf.Clamp01(Mathf.Sin((s - .75f) * 1.25f) * 5);                  // about two and a half seconds shut, then a look around
    }
}
