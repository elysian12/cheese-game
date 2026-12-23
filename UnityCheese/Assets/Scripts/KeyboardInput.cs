using UnityEngine;
using UnityEngine.SceneManagement;

/// What the player wants. Whatever fills it in (keys, bot, later touch) knows nothing about the physics, and the physics nothing about it.
public struct RideInput
{
    public float steer;      // -1 left to 1 right, anything in between is fine
    public bool sprint, brake;
    public bool jump;        // true only in the frame of the press
}

/// Keys to RideInput. Touch controls replace or join this component.
[DefaultExecutionOrder(-100)]
public class KeyboardInput : MonoBehaviour
{
    CheeseRider rider;

    void Awake() => rider = GetComponent<CheeseRider>();

    static bool Down(KeyCode a, KeyCode b) => Input.GetKey(a) || Input.GetKey(b);

    void Update()
    {
        // ponytail: keys polled directly; move to the Input System package when rebinding or gamepads are needed
        if (Input.GetKeyDown(KeyCode.R)) SceneManager.LoadScene(0);
        if (rider.autopilot) return;
        rider.input = new RideInput
        {
            steer = (Down(KeyCode.D, KeyCode.RightArrow) ? 1 : 0) - (Down(KeyCode.A, KeyCode.LeftArrow) ? 1 : 0),
            sprint = Down(KeyCode.W, KeyCode.UpArrow), brake = Down(KeyCode.S, KeyCode.DownArrow), jump = Input.GetKeyDown(KeyCode.Space)
        };
    }
}
