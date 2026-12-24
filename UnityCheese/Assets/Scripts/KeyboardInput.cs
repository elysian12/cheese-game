using UnityEngine;

/// What the player wants. Whatever fills it in (keys, bot, touch) knows nothing about the physics, and the physics nothing about it.
public struct RideInput
{
    public float steer;      // -1 left to 1 right, anything in between is fine
    public bool sprint, brake;
    public bool jump;        // true only in the frame of the press
}

/// Keys to RideInput. TouchInput adds the fingers afterwards.
[DefaultExecutionOrder(-100)]
public class KeyboardInput : MonoBehaviour
{
    CheeseRider rider;

    void Awake() => rider = GetComponent<CheeseRider>();

    static bool Down(KeyCode a, KeyCode b) => Input.GetKey(a) || Input.GetKey(b);

    void Update()
    {
        // ponytail: keys polled directly; move to the Input System package when rebinding or gamepads are needed
        if (Input.GetKeyDown(KeyCode.R)) LevelFlow.Restart();
        if (rider.autopilot) return;
        if (Net.Riding && LevelFlow.Paused) { rider.input = new RideInput { brake = true }; return; }       // the others ride on, so this rider only slows down
        if (!rider.finished && (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.LeftShift))) PowerHud.Press();
        rider.input = new RideInput
        {
            steer = (Down(KeyCode.D, KeyCode.RightArrow) ? 1 : 0) - (Down(KeyCode.A, KeyCode.LeftArrow) ? 1 : 0),
            sprint = Down(KeyCode.W, KeyCode.UpArrow), brake = Down(KeyCode.S, KeyCode.DownArrow), jump = Input.GetKeyDown(KeyCode.Space)
        };
    }
}
