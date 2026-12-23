using UnityEngine;

public static class Tuning { public const float WheelRadius = .5f; }

public enum BalanceState { Stable, Unstable, Critical }

public struct Balance
{
    public float Lean, Rate; // + is right
    public BalanceState State;
    float push, over;        // steering after its build-up; seconds spent at the limit

    /// Returns false once the wheel has toppled. No randomness: the same input always gives the same lean.
    public bool Step(RideSettings s, float steer, float speed, bool air, float grace, float dt, float help = 0)
    {
        if (s.stepRate == 0) return Phase05(s, steer, speed, dt);
        push = Mathf.MoveTowards(push, steer, (steer == 0 || steer * push < 0 ? s.steerRelease : s.steerRise) * dt);
        float t = Mathf.Clamp01((speed - s.brakeSpeed) / (s.cruiseSpeed - s.brakeSpeed));
        float stability = s.slowTopple - (s.righting + s.slowTopple) * t;        // slow wheel falls over, fast wheel rights itself
        float torque = s.steerTorque * Mathf.Lerp(1, s.sprintSteer, (speed - s.cruiseSpeed) / (s.sprintSpeed - s.cruiseSpeed));
        if (air) { torque *= s.airSteer; if (s.airRighting > 0) stability = -s.airRighting; }
        else
        {
            stability = Mathf.Lerp(stability, Mathf.Max(stability, s.criticalTip), Mathf.SmoothStep(0, 1, Mathf.InverseLerp(s.stableLean, s.criticalLean, Mathf.Abs(Lean))));
            if (push * Lean < 0) torque *= s.counterSteer;
        }
        Rate += (push * torque + stability * Lean - s.leanDamping * Rate) * dt;
        Lean += Rate * dt;

        float tilt = Mathf.Abs(Lean);
        State = tilt < s.stableLean ? BalanceState.Stable : tilt < s.criticalLean ? BalanceState.Unstable : BalanceState.Critical;
        if (tilt < s.criticalLean) over = 0;
        if (tilt < s.toppleLean) return true;
        if (air || (over += dt) <= grace + help * .5f)                                        // teeters at the limit: the last chance to steer back
        {
            Lean = Mathf.Sign(Lean) * s.toppleLean;
            if (Rate * Lean > 0) Rate = 0;
            return true;
        }
        return false;
    }

    /// The approved Phase 05 formula, kept as it was so that ride stays the same to the last digit.
    bool Phase05(RideSettings s, float steer, float speed, float dt)
    {
        float t = (speed - s.brakeSpeed) / (s.cruiseSpeed - s.brakeSpeed);
        t = t < 0 ? 0 : t > 1 ? 1 : t;
        float stability = s.slowTopple - (s.righting + s.slowTopple) * t;
        Rate += (steer * s.steerTorque + stability * Lean - s.leanDamping * Rate) * dt;
        Lean += Rate * dt;
        return Lean < s.toppleLean && Lean > -s.toppleLean;
    }
}
