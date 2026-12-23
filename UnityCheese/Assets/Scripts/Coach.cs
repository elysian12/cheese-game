using System.Linq;
using UnityEngine;

/// Short tips for touch players, shown where they are needed and only until they have been done a few times.
public class Coach : MonoBehaviour
{
    enum Tip { Steer, Balance, Jump, Sprint, Sails, Narrow }
    static readonly int[] enough = { 1, 3, 3, 3, 2, 2 };
    public static string[] Keys => System.Enum.GetNames(typeof(Tip)).Select(n => "tip." + n).ToArray();
    readonly int[] learned = new int[6];
    CheeseRider rider; Platform[] main; Platform last; float steered; GUIStyle box; string showing;

    void Start()
    {
        rider = GetComponent<CheeseRider>(); main = FindObjectsByType<Platform>().Where(p => !p.shortcut).OrderBy(p => p.index).ToArray();
        for (int i = 0; i < 6; i++) learned[i] = PlayerPrefs.GetInt(Keys[i], 0);
        rider.Happened += (e, x) =>
        {
            if (e == RideEvent.Jump) Learn(x > 8.5f ? Tip.Sprint : Tip.Jump);
            if (e == RideEvent.Recover) Learn(Tip.Balance);
        };
    }

    void Learn(Tip t) { if (learned[(int)t] >= enough[(int)t]) return; PlayerPrefs.SetInt("tip." + t, ++learned[(int)t]); }
    bool New(Tip t) => learned[(int)t] < enough[(int)t];

    void Update()
    {
        showing = null; if (LevelFlow.automated && !TouchInput.It.Fed || LevelFlow.Paused || rider.hold || rider.finished || rider.Toppled) return;
        if (Mathf.Abs(rider.input.steer) > .3f && (steered += Time.deltaTime) > 1) { steered = -99; Learn(Tip.Steer); }
        var on = rider.floor; if (on && on != last) { if (last && on.index > last.index) { if (last.gate) Learn(Tip.Sails); if (last.width < 3) Learn(Tip.Narrow); } last = on; }
        if (!last) return;
        bool tilt = TouchInput.It.Active == Scheme.Tilt, stick = TouchInput.It.Active == Scheme.Stick; float gap = last.index + 1 < main.Length && !last.shortcut ? main[last.index + 1].gap : 0;
        if (New(Tip.Balance) && rider.balance.State != BalanceState.Stable) showing = tilt ? "Too far over! Tilt the other way" : "Too far over! Steer the other way";
        else if (New(Tip.Sails) && last.gate) showing = stick ? "Pull the stick down to brake, and go when the sails are clear" : "Hold BRAKE, and go when the sails are clear";
        else if (New(Tip.Sprint) && gap > 5) showing = stick ? "Long jump: push the stick up for speed, then JUMP at the edge" : tilt ? "Long jump: hold GO, then JUMP at the edge" : "Long jump: hold GO, then roll your thumb onto JUMP";
        else if (New(Tip.Jump) && gap is > 0 and <= 5) showing = "Tap JUMP just before the edge";
        else if (New(Tip.Narrow) && last.width < 3) showing = tilt ? "Narrow bridge: tiny tilts, and keep rolling" : "Narrow bridge: tiny touches, and keep rolling";
        else if (New(Tip.Steer)) showing = tilt ? "Tilt the phone to lean and turn" : stick ? "Drag left or right to lean and turn" : "Touch the arrows to lean and turn. Short taps are best";
    }

    void OnGUI()
    {
        if (showing == null || Event.current.type != EventType.Repaint) return;
        float s = Screen.height / 720f; box ??= new GUIStyle(GUI.skin.box) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, normal = { textColor = Color.white, background = Texture2D.whiteTexture } };
        box.fontSize = (int)(26 * s); var c = new GUIContent(showing); Vector2 d = box.CalcSize(c) + new Vector2(36, 20) * s;
        GUI.backgroundColor = new Color(.1f, .12f, .18f, .7f); GUI.Box(new Rect((Screen.width - d.x) / 2, Screen.height * .13f, d.x, d.y), c, box); GUI.backgroundColor = Color.white;
    }
}
