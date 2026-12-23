#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine;

/// Asks Android for the speaker and gives it up politely: silent during calls and other players, quieter under a navigation voice.
public class AudioFocus : MonoBehaviour
{
    const int Music = 3, Gain = 1, Loss = -1, LossShort = -2, LossDuck = -3;
    AndroidJavaObject manager; Listener listener; int change;

    class Listener : AndroidJavaProxy
    {
        readonly AudioFocus owner;
        public Listener(AudioFocus o) : base("android.media.AudioManager$OnAudioFocusChangeListener") => owner = o;
        void onAudioFocusChange(int to) => System.Threading.Interlocked.Exchange(ref owner.change, to);           // comes on Android's own thread: handled in Update
    }

    void Start()
    {
        using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"); using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
        manager = activity.Call<AndroidJavaObject>("getSystemService", "audio"); listener = new Listener(this); Ask();
    }

    void Ask() { if (manager != null) change = manager.Call<int>("requestAudioFocus", listener, Music, Gain) == 1 ? Gain : Loss; }

    void OnApplicationPause(bool paused) { if (manager == null) return; if (paused) manager.Call<int>("abandonAudioFocus", listener); else Ask(); }

    void Update()
    {
        int to = System.Threading.Interlocked.Exchange(ref change, 0); if (to == 0) return;
        Debug.Log("AUDIO focus " + to);
        var sound = GetComponent<Sound>(); sound.Taken(to is Loss or LossShort); if (to is LossDuck or Gain) sound.Soft(to == LossDuck);
        if (to == LossShort) LevelFlow.Pause();          // a ringing phone shows only a banner: the ride would go on behind it
    }
}
#endif
