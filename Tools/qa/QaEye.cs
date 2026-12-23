using System; using System.Linq; using System.Reflection; using UnityEngine;
/// Test build only. QA_EYE = "right,up,ahead[,lens[,height looked at]]": the picture is taken from there, in the rider's own directions, instead of from the game's camera. QA_COMFORT = "calm,plain": the player's comfort settings.
[DefaultExecutionOrder(1000)]
public class QaEye : MonoBehaviour
{
    float[] at;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Boot()
    {
        foreach (var kv in (Environment.GetEnvironmentVariable("QA_COMFORT") ?? "").Split(',').Where(x => x != "")) typeof(Controls).GetField(kv, BindingFlags.Static | BindingFlags.Public)?.SetValue(null, true);
        if (Environment.GetEnvironmentVariable("QA_EYE") is { } e) { var q = new GameObject("QaEye").AddComponent<QaEye>(); q.at = e.Split(',').Select(float.Parse).ToArray(); DontDestroyOnLoad(q.gameObject); }
    }
    /// QA_HOLD = seconds waiting at the start, as in the countdown.
    void Update() { var r = FindAnyObjectByType<CheeseRider>(); if (r && Environment.GetEnvironmentVariable("QA_HOLD") is { } h) r.hold = Time.timeSinceLevelLoad < float.Parse(h); }
    void LateUpdate()
    {
        var r = FindAnyObjectByType<CheeseRider>(); if (!r) return; var c = r.cam; Vector3 look = r.transform.position + Vector3.up * (at.Length > 4 ? at[4] : .56f); Quaternion y = Quaternion.Euler(0, r.transform.eulerAngles.y, 0);
        c.transform.position = r.transform.position + y * new Vector3(at[0], at[1], at[2]); c.transform.LookAt(look); c.fieldOfView = at.Length > 3 ? at[3] : 34;
    }
}
