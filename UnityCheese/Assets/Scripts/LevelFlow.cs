using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// Runs one level from countdown to finish, saves the result and moves on. One in every level scene.
/// The panel it draws is a temporary tool for developers (Tab), not the game's menu.
public class LevelFlow : MonoBehaviour
{
    public LevelCatalog catalog;
    public LevelData level;
    public CheeseRider rider;

    public static bool automated;                    // bots and tests: no countdown, no resuming, nothing saved
    static bool booted, loading, counted;            // counted: this level has had its countdown, a restart rolls at once
    static float fade;                               // 1 black, 0 clear

    bool panel, better;
    float count = -1;
    int Index => System.Array.IndexOf(catalog.levels, level);
    bool HasNext => Index + 1 < catalog.levels.Length;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Clear() { automated = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-autotest") >= 0; booted = loading = counted = false; fade = 0; }

    void Start()
    {
        rider.Happened += OnRide;
        rider.keys = level.number == 1;           // later levels keep the view free
        if (!booted)
        {
            booted = true;
            string[] args = System.Environment.GetCommandLineArgs(); int at = System.Array.IndexOf(args, "-level");
            string first = at >= 0 && at + 1 < args.Length && int.TryParse(args[at + 1], out int n) && n >= 1 && n <= catalog.levels.Length ? catalog.levels[n - 1].Scene : automated ? "" : Progress.Last;
            if (first != "" && first != level.Scene && catalog.IndexOf(first) >= 0) { Load(first); rider.hold = true; return; }
        }
        if (automated) return;
        Progress.Last = level.Scene;
        if (!counted) StartCoroutine(Countdown());
    }

    IEnumerator Countdown()
    {
        rider.hold = counted = true;
        for (count = 3; count > 0; count--) { Sound.Play(Cue.Count); yield return new WaitForSeconds(.55f); }
        Sound.Play(Cue.Go); rider.hold = false;
        yield return new WaitForSeconds(.6f); count = -1;
    }

    void OnRide(RideEvent what, float amount)
    {
        if (what != RideEvent.Finish) return;
        bool opens = HasNext && !Progress.Open(catalog, Index + 1);
        if (!automated) better = Progress.Finish(level, rider.runTime);
        rider.finishText = $"{level.title}: {rider.runTime:0.0} s{(better ? "  New best!" : automated ? "" : $"  Best {Progress.Best(level):0.0} s")}\n{(HasNext ? "N next level    " : "That was the last level!    ")}R ride again";
        if (opens && !automated) StartCoroutine(Unlocked());
    }

    IEnumerator Unlocked() { yield return new WaitForSeconds(2.6f); Sound.Play(Cue.Unlock); }

    void Update()
    {
        if (!loading) fade = Mathf.MoveTowards(fade, 0, Time.unscaledDeltaTime * 3);
        if (automated) return;
        if (Input.GetKeyDown(KeyCode.Tab)) { panel = !panel; Sound.Play(Cue.Click); }
        if (rider.finished && Input.GetKeyDown(KeyCode.N) && HasNext) { Sound.Play(Cue.Click); Open(Index + 1); }
        if (!panel) return;
        for (int i = 0; i < catalog.levels.Length; i++) if (Input.GetKeyDown(i == 9 ? KeyCode.Alpha0 : KeyCode.Alpha1 + i)) Pick(i);
    }

    void Pick(int i) { bool open = Progress.Open(catalog, i); Sound.Play(open ? Cue.Click : Cue.Locked); if (open) Open(i); }
    void Open(int i) { counted = false; Load(catalog.levels[i].Scene); }

    /// The same level again, straight away.
    public static void Restart() => Load(SceneManager.GetActiveScene().name);

    static void Load(string scene) { if (!loading) new GameObject("Loading").AddComponent<Loader>().scene = scene; }

    /// Fades out while the next scene loads in the background, then swaps.
    class Loader : MonoBehaviour
    {
        public string scene;
        IEnumerator Start()
        {
            DontDestroyOnLoad(gameObject); loading = true;
            var next = SceneManager.LoadSceneAsync(scene); next.allowSceneActivation = false;
            while (fade < 1) { fade = Mathf.MoveTowards(fade, 1, Time.unscaledDeltaTime * 6); yield return null; }
            next.allowSceneActivation = true;
            while (!next.isDone) yield return null;
            loading = false; Destroy(gameObject);
        }
    }

    void OnGUI()
    {
        float s = Screen.height / 720f;
        if (fade > 0) { GUI.color = new Color(1, .93f, .84f, fade); GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture); GUI.color = Color.white; }
        if (automated) return;
        var big = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = (int)(64 * s), fontStyle = FontStyle.Bold };
        if (count >= 0) GUI.Label(new Rect(0, Screen.height * .28f, Screen.width, 90 * s), count > 0 ? $"{count}" : "Go!", big);
        if (count > 0) { big.fontSize = (int)(30 * s); GUI.Label(new Rect(0, Screen.height * .2f, Screen.width, 50 * s), $"{level.number}. {level.title}", big); }
        if (!panel) return;
        GUI.matrix = Matrix4x4.Scale(Vector3.one * s);
        GUILayout.BeginArea(new Rect(16, 60, 330, 620), GUI.skin.box);
        GUILayout.Label("Developer panel (Tab closes it)");
        for (int i = 0; i < catalog.levels.Length; i++)
        {
            var l = catalog.levels[i]; float best = Progress.Best(l);
            if (GUILayout.Button($"{(i + 1) % 10}  {l.title}   {(best > 0 ? $"best {best:0.0} s" : Progress.Open(catalog, i) ? "open" : "locked")}")) Pick(i);
        }
        GUILayout.Space(6);
        if (GUILayout.Button(Progress.AllOpen ? "Lock levels again" : "Open all levels")) { Progress.AllOpen = !Progress.AllOpen; Sound.Play(Cue.Click); }
        if (GUILayout.Button("Forget all progress")) { Progress.Reset(catalog); Sound.Play(Cue.Click); }
        foreach (var g in Sound.Groups) { GUILayout.BeginHorizontal(); GUILayout.Label(g, GUILayout.Width(80)); float v = Sound.Volume(g), to = GUILayout.HorizontalSlider(v, 0, 1); if (to != v) Sound.SetVolume(g, to); GUILayout.EndHorizontal(); }
        bool mute = GUILayout.Toggle(Sound.Muted, " Mute"); if (mute != Sound.Muted) Sound.Muted = mute;
        GUILayout.EndArea(); GUI.matrix = Matrix4x4.identity;
    }
}
