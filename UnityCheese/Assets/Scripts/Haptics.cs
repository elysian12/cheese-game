using UnityEngine;

/// Short taps in the hand at the moments that matter. Uses Android's own touch feedback, so it needs no permission and stays off when the phone's setting is off.
public class Haptics : MonoBehaviour
{
    const int Tick = 4, Key = 3, Context = 6, Long = 0, Confirm = 16;     // android.view.HapticFeedbackConstants
    static float restUntil;
#if UNITY_ANDROID && !UNITY_EDITOR
    static AndroidJavaObject activity, view; static int api;
#endif

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Clear() => restUntil = 0;

    void Start() => GetComponent<CheeseRider>().Happened += Ridden;

    void Ridden(RideEvent e, float x)
    {
        switch (e)
        {
            case RideEvent.Jump: Buzz(Key); break;
            case RideEvent.Land: if (x > 4) Buzz(x > 9.8f ? Context : Tick); break;
            case RideEvent.Critical: Buzz(Long); break;
            case RideEvent.Checkpoint: Buzz(Context); break;
            case RideEvent.Finish: Buzz(Confirm); Invoke(nameof(Second), .18f); break;
        }
    }
    void Second() { restUntil = 0; Buzz(Confirm); }

    /// A button of the interface goes down.
    public static void Tap() => Buzz(Tick);

    /// Something in a race: a light tick, or the firm one of a finish.
    public static void Nudge(bool firm) => Buzz(firm ? Confirm : Tick);

    static void Buzz(int kind)
    {
        if (!Controls.haptics || LevelFlow.automated || Time.unscaledTime < restUntil) return;
        restUntil = Time.unscaledTime + .06f;
#if UNITY_ANDROID && !UNITY_EDITOR
        if (view == null)
        {
            using var version = new AndroidJavaClass("android.os.Build$VERSION"); api = version.GetStatic<int>("SDK_INT");
            using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"); activity = player.GetStatic<AndroidJavaObject>("currentActivity");
            using var window = activity.Call<AndroidJavaObject>("getWindow"); view = window.Call<AndroidJavaObject>("getDecorView");
        }
        if (kind == Confirm && api < 30) kind = Long;
        activity.Call("runOnUiThread", new AndroidJavaRunnable(() => view.Call<bool>("performHapticFeedback", kind)));
#endif
    }
}
