using UnityEngine;

/// Everything about how the wheel rides (metres, seconds, radians). The defaults are the Balanced preset.
/// The presets live in Assets/Settings/Ride_*.asset; pick one on the Rider, or start with "-preset casual|balanced|challenge|phase05".
[CreateAssetMenu(menuName = "Cheese Rider/Ride settings")]
public class RideSettings : ScriptableObject
{
    [Header("Speed")]
    public float brakeSpeed = 2.5f;
    public float cruiseSpeed = 6, sprintSpeed = 10;
    [Tooltip("Gaining speed up to cruising")] public float accel = 14;
    [Tooltip("Gaining speed from cruising to sprinting: slower, so a sprint has a run-up")] public float sprintAccel = 9;
    [Tooltip("Losing speed with the brake held")] public float braking = 10;
    [Tooltip("Losing speed by itself after a sprint, and at the finish")] public float coasting = 5;

    [Header("Steering")]
    [Tooltip("How hard full steering pushes the wheel over")] public float steerTorque = 6.5f;
    [Tooltip("Steering push at sprint speed, as a share of the push at cruising speed")] public float sprintSteer = .85f;
    [Tooltip("How fast a held key builds up to full steering, per second")] public float steerRise = 12;
    [Tooltip("How fast steering lets go or changes side, per second")] public float steerRelease = 14;
    [Tooltip("Turning speed per radian of lean at cruising speed")] public float turnPerLean = 3.4f;
    [Tooltip("0: same turning speed at every speed. 1: same turning circle at every speed"), Range(0, 1)] public float turnFalloff = .3f;
    [Tooltip("Seconds the turn takes to follow the lean: the wheel's angular momentum"), Range(0, .3f)] public float turnLag = .06f;

    [Header("Balance")]
    public float leanDamping = 3;
    [Tooltip("Above 0 a slow wheel tips over by itself")] public float slowTopple = 1;
    [Tooltip("How strongly a wheel at cruising speed or more rights itself")] public float righting = 12;
    [Tooltip("Up to this lean the wheel looks after itself")] public float stableLean = .45f;
    [Tooltip("From this lean it falls further by itself and must be steered back")] public float criticalLean = .75f;
    [Tooltip("The lean it cannot go past: held there longer than the grace time, it topples")] public float toppleLean = .95f;
    [Tooltip("How strongly it falls further when critical")] public float criticalTip = 2.5f;
    [Tooltip("Push when steering against the lean, as a share of the normal push. Much above 1.6 people over-correct")] public float counterSteer = 1.6f;
    [Tooltip("Seconds at the limit before toppling, on the first deck")] public float graceAtStart = .5f;
    [Tooltip("The same on the last deck; it shrinks evenly in between")] public float graceAtFinish = .25f;

    [Header("Jump")]
    public float jumpSpeed = 9;
    public float gravity = 19.6f, maxFallSpeed = 25;
    [Tooltip("A jump still works this long after leaving an edge")] public float coyoteTime = .12f;
    [Tooltip("A jump pressed this long before landing still happens")] public float jumpBuffer = .12f;
    [Tooltip("Steering push in the air, as a share of the ground's")] public float airSteer = .7f;
    [Tooltip("Turning in the air, as a share of the ground's")] public float airTurn = .7f;
    [Tooltip("How strongly the wheel straightens in the air. 0: as on the ground")] public float airRighting = 8;
    [Tooltip("Landing while leaning throws the wheel further over by this much")] public float landingKick = 1;
    [Tooltip("A landing this far short of the top still scrambles up. .5, the axle, is the least that never leaves the wheel hanging on the edge")] public float edgeHelp = .5f;

    [Header("Falling and respawning")]
    [Tooltip("Metres below the last ground touched. 0: Phase 05 rule, 12 m below the checkpoint")] public float fallDepth = 6;
    [Tooltip("Seconds lying on the side before respawning")] public float toppleTime = .5f;
    [Tooltip("Seconds after a respawn in which the wheel cannot topple")] public float respawnShield = 1;

    [Header("Help for whoever is stuck")]
    [Tooltip("Falls in a row at the same checkpoint before turns towards the edge get softer and the wheel stays up longer at the limit, a little more with each fall. A new checkpoint ends it. 0: never")] public int helpAfter = 0;
    [Tooltip("How much of a turn over the edge is taken away at most"), Range(0, 1)] public float helpSteer = .8f;

    [Header("Simulation")]
    [Tooltip("Physics steps per second. 0: Phase 05, one step per drawn frame")] public int stepRate = 120;
}
