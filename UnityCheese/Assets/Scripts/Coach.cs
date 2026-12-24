using System.Linq;
using UnityEngine;

public enum Tip { Steer, Balance, Jump, Sprint, Sails, Narrow }

/// Short tips, shown where they are needed and only until they have been done a few times. Hud draws them.
public class Coach : MonoBehaviour
{
    static readonly int[] enough = { 1, 3, 3, 3, 2, 2 };
    /// Everything that is remembered about tips; those of the powers (PowerHud) at the end.
    public static string[] Keys => System.Enum.GetNames(typeof(Tip)).Concat(System.Enum.GetNames(typeof(Power)).Skip(1)).Select(n => "tip." + n).ToArray();
    readonly int[] learned = new int[6];
    CheeseRider rider; Platform[] main; Platform last; float steered, over;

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

    void Learn(Tip t) { Ui.It.hud.TipDone(t); if (learned[(int)t] == 0 && !LevelFlow.automated) AnalyticsService.TutorialStep(t.ToString()); if (New(t) && !LevelFlow.automated) PlayerPrefs.SetInt("tip." + t, ++learned[(int)t]); }
    bool New(Tip t) => learned[(int)t] < enough[(int)t];

    void Update()
    {
        var hud = Ui.It.hud; if (LevelFlow.automated && !(TouchInput.It && TouchInput.It.Fed) || LevelFlow.Paused || rider.hold || rider.finished || rider.Toppled) { hud.TipOff(); return; }
        if (Mathf.Abs(rider.input.steer) > .3f && (steered += Time.deltaTime) > 1) { steered = -99; Learn(Tip.Steer); }
        var on = rider.floor; if (on && on != last) { if (last && on.index > last.index) { if (last.gate) Learn(Tip.Sails); if (last.width < 3) Learn(Tip.Narrow); } last = on; }
        if (!last) return; over = rider.balance.State == BalanceState.Stable ? 0 : over + Time.deltaTime; bool lost = rider.balance.State == BalanceState.Critical || over > .8f;      // leaning into a bend is no mistake
        bool keys = !TouchInput.Shown, tilt = !keys && TouchInput.It.Active == Scheme.Tilt, stick = !keys && TouchInput.It.Active == Scheme.Stick; float gap = last.index + 1 < main.Length && !last.shortcut ? main[last.index + 1].gap : 0;
        if (New(Tip.Balance) && lost) hud.Tip(Tip.Balance, tilt ? "Too far over! Tilt the other way" : "Too far over! Steer the other way");
        else if (New(Tip.Sails) && last.gate) hud.Tip(Tip.Sails, keys ? "Hold S to brake. Go when the sails are clear" : stick ? "Pull the stick down to brake. Go when the sails are clear" : "Hold BRAKE. Go when the sails are clear");
        else if (New(Tip.Sprint) && gap > 5) hud.Tip(Tip.Sprint, keys ? "Long jump: hold W, then Space at the edge" : stick ? "Long jump: push the stick up, then JUMP at the edge" : tilt ? "Long jump: hold GO, then JUMP at the edge" : "Long jump: hold GO, then roll your thumb onto JUMP");
        else if (New(Tip.Jump) && gap is > 0 and <= 5) hud.Tip(Tip.Jump, keys ? "Press Space just before the edge" : "Tap JUMP just before the edge");
        else if (New(Tip.Narrow) && last.width < 3) hud.Tip(Tip.Narrow, keys || !tilt ? "Narrow bridge: tiny touches, and keep rolling" : "Narrow bridge: tiny tilts, and keep rolling");
        else if (New(Tip.Steer)) hud.Tip(Tip.Steer, keys ? "Press A and D to lean and turn. Short taps are best" : tilt ? "Tilt the phone to lean and turn" : stick ? "Drag left or right to lean and turn" : "Touch the arrows to lean and turn. Short taps are best");
        else hud.TipOff();
    }
}
