#pragma once
// Every feel knob, plus the balance maths. No Unreal includes, so Tools/test_balance.cpp can compile it alone.
namespace CheeseTune
{
constexpr float WheelRadius  = 50.f;   // cm, matches SM_Cheese
constexpr float BrakeSpeed   = 250.f;  // cm/s holding S
constexpr float CruiseSpeed  = 600.f;  // no input: the wheel always rolls
constexpr float SprintSpeed  = 1000.f; // holding W
constexpr float JumpSpeed    = 900.f;
constexpr float GravityScale = 2.f;
constexpr float SteerTorque  = 5.5f;   // rad/s^2 of lean at full steer
constexpr float LeanDamping  = 2.6f;
constexpr float SlowTopple   = 1.5f;   // slow wheel falls over
constexpr float FastRighting = 11.f;   // fast wheel stands itself up
constexpr float ToppleLean   = 0.85f;  // rad, past this you fall off
constexpr float TurnPerLean  = 3.2f;   // yaw rad/s per rad of lean

struct FBalance
{
	float Lean = 0.f; // + is right
	float Rate = 0.f;

	// Returns false once the wheel has toppled.
	bool Step(float Steer, float Speed, float Dt)
	{
		float T = (Speed - BrakeSpeed) / (CruiseSpeed - BrakeSpeed);
		T = T < 0.f ? 0.f : T > 1.f ? 1.f : T;
		const float Stability = SlowTopple + (-FastRighting - SlowTopple) * T;
		Rate += (Steer * SteerTorque + Stability * Lean - LeanDamping * Rate) * Dt;
		Lean += Rate * Dt;
		return Lean < ToppleLean && Lean > -ToppleLean;
	}
};
}
