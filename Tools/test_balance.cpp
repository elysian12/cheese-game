// clang++ -std=c++17 Tools/test_balance.cpp -o /tmp/t && /tmp/t
#include "../Source/Cheese/CheeseTuning.h"
#include <cassert>
#include <cmath>
#include <cstdio>
#include <initializer_list>
using namespace CheeseTune;
static float Run(float Speed, float Steer, float Secs, float Start, float Dt, bool& Ok)
{
	FBalance B; B.Lean = Start; Ok = true;
	for (float t = 0; t < Secs && Ok; t += Dt) Ok = B.Step(Steer, Speed, Dt);
	return B.Lean;
}
int main()
{
	bool Ok;
	for (float Dt : {1/30.f, 1/60.f, 1/120.f})
	{
		assert(std::fabs(Run(CruiseSpeed, 0, 4, .4f, Dt, Ok)) < .05f && Ok); // rights itself
		float L = Run(CruiseSpeed, 1, 4, 0, Dt, Ok); assert(Ok && L > .3f);    // held turn is safe and turns right
		Run(BrakeSpeed, 0, 6, .1f, Dt, Ok); assert(!Ok);                       // slow wheel topples
		Run(BrakeSpeed, 1, 2, 0, Dt, Ok); assert(!Ok);                         // hard steer while slow topples
		printf("dt %.4f ok, held lean %.2f rad\n", Dt, L);
	}
}
