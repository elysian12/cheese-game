/// Feel knobs and balance maths (metres, radians). Same numbers as the Unreal CheeseTuning.h.
public static class Tuning
{
    public const float WheelRadius = .5f, BrakeSpeed = 2.5f, CruiseSpeed = 6f, SprintSpeed = 10f;
    public const float JumpSpeed = 9f, Gravity = 19.6f, Accel = 14f, Slowdown = 7f;
    public const float SteerTorque = 5.5f, LeanDamping = 2.6f, ToppleLean = .85f, TurnPerLean = 3.2f;
    public const float SlowTopple = 1.5f, FastRighting = 11f; // slow wheel falls over, fast wheel rights itself
}

public struct Balance
{
    public float Lean, Rate; // + is right

    /// Returns false once the wheel has toppled.
    public bool Step(float steer, float speed, float dt)
    {
        float t = (speed - Tuning.BrakeSpeed) / (Tuning.CruiseSpeed - Tuning.BrakeSpeed);
        t = t < 0 ? 0 : t > 1 ? 1 : t;
        float stability = Tuning.SlowTopple - (Tuning.FastRighting + Tuning.SlowTopple) * t;
        Rate += (steer * Tuning.SteerTorque + stability * Lean - Tuning.LeanDamping * Rate) * dt;
        Lean += Rate * dt;
        return Lean < Tuning.ToppleLean && Lean > -Tuning.ToppleLean;
    }
}
