using UnityEngine;

/// How the ride is framed. Tune Assets/Settings/RideCamera.asset in the Inspector, also while playing; rebuilding the level keeps it.
/// Every "time" is how many seconds the camera trails a steadily moving target: larger is softer.
public class CameraSettings : ScriptableObject
{
    [Header("Framing")]
    [Tooltip("Metres behind the wheel, along the ground")] public float distance = 3.95f;
    [Tooltip("Metres above the wheel's centre")] public float height = 2.7f;
    [Tooltip("Vertical field of view at cruising speed on a 16:9 screen, degrees"), Range(35, 75)] public float fov = 57;
    [Tooltip("Where the middle of the character sits: 0 is the bottom of the screen, 1 the top"), Range(.2f, .6f)] public float riderScreenY = .33f;
    [Tooltip("Squarer screens widen the view until they see this much sideways, degrees")] public float minHorizontalFov = 74;
    [Tooltip("Wider screens stop here, so the edges do not stretch, degrees")] public float maxHorizontalFov = 100;

    [Header("Follow")]
    [Tooltip("How softly the camera reacts when the wheel speeds up or slows down")] public float followTime = .22f;
    public float heightTime = .22f, yawTime = .4f, pitchTime = .4f, zoomTime = .55f;
    [Tooltip("Sideways drift that is ignored, metres")] public float sideDeadZone = .06f;
    [Tooltip("Height change that is ignored, metres")] public float heightDeadZone = .03f;
    [Tooltip("Heading change that is ignored, degrees")] public float yawDeadZone = .8f;

    [Header("Look-ahead")]
    [Tooltip("The camera swings towards the heading expected this many seconds from now")] public float turnLead = .08f;
    [Tooltip("Averages out quick wobbles before the camera reacts to a turn, seconds")] public float turnSmoothing = .2f;
    public float maxTurnLead = 20;
    [Tooltip("How far the view turns from straight ahead towards the next deck: shows a turn before you take it"), Range(0, 1)] public float glance = .55f;
    [Tooltip("Largest glance, degrees. It moves the character off centre, away from the turn")] public float maxGlance = 16;
    public float glanceTime = .4f;
    [Tooltip("How much of a ramp's slope tilts the view"), Range(0, 1)] public float slopeTilt = .35f;

    [Header("High speed (blends in from cruise to sprint)")]
    public float fastFov = 4;
    public float fastDistance = .25f;

    [Header("Sharp turns (blends in up to 90 degrees per second)")]
    public float turnDistance = .1f;

    [Header("Jump and landing")]
    [Tooltip("How much of the jump's height the camera follows"), Range(0, 1)] public float jumpFollow = .7f;
    public float jumpDistance = .35f;
    [Tooltip("Extra downward tilt to show the landing, degrees")] public float jumpTilt = 2;
    [Tooltip("How far the camera sinks on landing, metres")] public float landingDip = .05f;

    [Header("Falling and respawn")]
    [Tooltip("Metres below the last deck that count as falling. The camera stays up and watches")] public float fallDepth = 1.2f;
    public float fallMaxPitch = 58, fallTime = .3f;
    [Tooltip("After a respawn the camera starts this much further back and eases in")] public float respawnPullBack = 1.1f;

    [Header("Finish")]
    public float finishOrbit = 142;
    [Tooltip("Degrees per second")] public float finishOrbitSpeed = 34;
    public float finishDistance = 4.1f, finishHeight = 1.35f;
    [Tooltip("Lower than usual, to clear the message in the middle"), Range(.2f, .6f)] public float finishScreenY = .27f;

    [Header("Obstructions")]
    public LayerMask obstacles = 1 | 1 << 2;                                 // decks and islands, plus the camera-only blockers Builder puts on the finish arch
    public float bodyRadius = .4f;
    public float pullInTime = .06f, recoverTime = .7f;
}
