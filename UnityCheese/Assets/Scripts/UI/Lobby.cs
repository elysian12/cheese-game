using System;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// The room before a ride: the code for friends, who sits where, which level. The host chooses and starts, everybody else says when they are ready.
public class Lobby : MonoBehaviour
{
    [Serializable] public class SeatRow { public GameObject filled, empty; public Image look, state, crown; public TMP_Text name, words, ping; }
    public TMP_Text code, hint, host; public UiButton copy, share, main, leave; public LevelPick pick; public SeatRow[] rows; public Sprite gold, green, grey, blue; public Sprite[] scarves;
    [Header("What to ride")] public GameObject modes, modeCard; public UiButton ride, race, chaos; public Image modeSign; public TMP_Text modeWords; public Sprite rideSign, raceSign, chaosSign;
    public event Action Leave; UiScreen page; float next, copied, sent; Fusion.PlayerRef hosted;

    void Start()
    {
        page = GetComponent<UiScreen>(); page.Opening += () => { next = 0; Draw(); }; leave.onClick.AddListener(() => Leave?.Invoke()); main.onClick.AddListener(Main); pick.Chosen += i => { if (Room.It) Room.It.Choose(i); next = 0; };
        ride.onClick.AddListener(() => Compete(false, false)); race.onClick.AddListener(() => Compete(true, false)); chaos.onClick.AddListener(() => Compete(true, true));
        copy.onClick.AddListener(() => { Clipboard.Text = Net.Code; copied = Time.unscaledTime + 1.6f; next = 0; }); share.onClick.AddListener(Share);
    }

    void Compete(bool contest, bool powers) { if (Room.It) { Room.It.Compete(contest, powers); News(About(contest, powers)); } next = 0; }
    static string About(bool contest, bool powers) => !contest ? "Ride together: no places, just fun" : powers ? "Cheese Chaos: a race with surprise powers" : "Classic Race: no powers, only skill";

    void Main() { if (!Room.It || !Link.Mine) return; if (Room.It.Mine) { if (Room.It.Begin() && Net.RaceOffered) AnalyticsService.Log("race_mode_selected", ("mode", Net.Mode), ("where", "room")); } else if (Room.It.State == RoomState.Lobby) Link.Mine.Ready = !Link.Mine.Ready; next = 0; }

    void Update() { if (!page.Shown || Time.unscaledTime < next) return; next = Time.unscaledTime + .1f; Draw(); }

    string news = ""; float newsFor;
    /// In the line at the bottom for a few seconds, counted from when the page is open.
    public void News(string s) { news = s; newsFor = 4; }

    static void Write(TMP_Text t, string s) { if (t.text != s) t.text = s; }

    void Draw()
    {
        Write(code, Net.Code); copy.Say(Time.unscaledTime < copied ? "Copied!" : "Copy"); share.Say(Time.unscaledTime < sent ? "Copied!" : "Share"); var room = Room.It; if (!room || !Link.Mine || !Net.It.Runner) { foreach (var r in rows) { r.filled.SetActive(false); r.empty.SetActive(true); } modes.SetActive(false); modeCard.SetActive(false); main.interactable = false; main.image.sprite = greyButton; Write(hint, ""); hosted = default; return; }
        bool mine = room.Mine; if (hosted != default && hosted != room.Host) News(mine ? "You are the host now" : $"{Link.Of(room.Host)?.Name} is the host now"); hosted = room.Host; pick.Show(room.Level, mine && room.State == RoomState.Lobby); Write(host, mine ? "You choose the level" : "The host chooses the level");
        bool choice = mine && Net.RaceOffered && room.State == RoomState.Lobby, contest = room.Race, powers = contest && room.Chaos; if (choice && powers && !Net.ChaosOffered) { room.Compete(true); powers = false; }          // a new host whose game has it switched off
        RaceList.Show(modes, choice); RaceList.Show(modeCard, !choice && (contest || Net.RaceOffered));
        if (choice) { RaceList.Show(chaos.gameObject, Net.ChaosOffered); ride.image.sprite = contest ? creamButton : goldButton; race.image.sprite = contest && !powers ? goldButton : creamButton; chaos.image.sprite = powers ? goldButton : creamButton; } else { modeSign.sprite = !contest ? rideSign : powers ? chaosSign : raceSign; Write(modeWords, About(contest, powers)); }
        for (int i = 0; i < rows.Length; i++)
        {
            var r = rows[i]; bool there = i < room.Seats; if (r.filled.transform.parent.gameObject.activeSelf != there) r.filled.transform.parent.gameObject.SetActive(there); if (!there) continue;
            var l = Link.Of(room.At(i)); if (r.filled.activeSelf != l) r.filled.SetActive(l); if (r.empty.activeSelf == l) r.empty.SetActive(!l); if (!l) continue; bool host = room.At(i) == room.Host;
            Write(r.name, l == Link.Mine ? $"{l.Name} (you)" : l.Name); r.look.sprite = scarves[Array.IndexOf(Cosmetics.All, l.Look(Cosmetics.Slot.Scarf))]; if (r.crown.enabled != host) r.crown.enabled = host; r.ping.rectTransform.anchoredPosition = new Vector2(host ? 134 : 100, r.ping.rectTransform.anchoredPosition.y); Write(r.ping, l.Away || l.Ping == 0 ? "" : $"{l.Ping} ms");
            var (words, look) = l.Away ? ("Away", grey) : l.Loaded != 0 ? room.State == RoomState.Lobby || l.Finish > 0 ? ("At the finish", blue) : ("Riding", blue) : host ? ("Host", gold) : l.Ready ? ("Ready", green) : ("Not ready", grey); Write(r.words, words); r.state.sprite = look; r.words.color = look == gold || look == grey ? new Color32(78, 42, 18, 255) : new Color32(255, 243, 214, 255);
        }
        bool alone = Link.All.Count < 2, off = room.State != RoomState.Lobby, can = mine ? room.CanStart : !off; string label = mine ? "Start" : Link.Mine.Ready ? "Not ready" : "Ready!"; main.Say(label); main.interactable = can; main.image.sprite = !can ? greyButton : !mine && Link.Mine.Ready ? creamButton : goldButton;
        if (newsFor > 0) newsFor -= .1f; Write(hint, newsFor > 0 ? news : off ? room.State == RoomState.Results ? "The race is over. The next one starts when everybody is back." : "The others are still riding. The next ride starts when they are back." : alone ? "Send the code to a friend. It takes two to start." : mine ? can ? "Everybody is ready." : "Waiting until everybody is ready." : Link.Mine.Ready ? "Waiting for the host to start." : "Press Ready when you are.");
    }
    public Sprite goldButton, greyButton, creamButton;

    void Share()
    {
        string s = $"Ride with me in {Ui.It.brand.title}! Room code: {Net.Code}";
#if UNITY_ANDROID && !UNITY_EDITOR
        try
        {
            using var intent = new AndroidJavaObject("android.content.Intent", "android.intent.action.SEND"); intent.Call<AndroidJavaObject>("setType", "text/plain").Dispose(); intent.Call<AndroidJavaObject>("putExtra", "android.intent.extra.TEXT", s).Dispose();
            using var kind = new AndroidJavaClass("android.content.Intent"); using var chooser = kind.CallStatic<AndroidJavaObject>("createChooser", intent, "Room code"); using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"); using var now = player.GetStatic<AndroidJavaObject>("currentActivity"); now.Call("startActivity", chooser); return;
        }
        catch (Exception e) { Debug.Log("NET share: " + e.Message); }
#endif
        Clipboard.Text = s; sent = Time.unscaledTime + 1.6f; next = 0;                               // no share sheet here: the message is on the clipboard
    }
}
