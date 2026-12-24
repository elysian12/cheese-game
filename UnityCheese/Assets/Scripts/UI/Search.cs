using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// Quick match: who has been found so far, how good the line is, and when it starts. Only real riders ever sit in these seats.
public class Search : MonoBehaviour
{
    [Serializable] public class Seat { public RectTransform at; public GameObject filled, empty; public Image card, look; public TMP_Text name, note; }
    public Seat[] seats; public TMP_Text heading, detail, clock, line; public Image[] bars; public RectTransform cheese; public UiButton cancel, keep, stop; public Sprite[] looks; public Sprite plain, chosen;
    [Header("Which race")] public RectTransform wishRow; public UiButton[] wishes; public Sprite on, off;
    public event Action Stop; UiScreen page; bool nobody; float next; int seconds = -1, starts = -1, shown = -1; Net.Line? drawn;
    /// Still in a public room after its race, but not asking for another one.
    static bool Idle => Net.Public && !Net.Searching && Net.Now == Net.Phase.In && Room.It && Room.It.State == RoomState.Lobby;

    void Start()
    {
        page = GetComponent<UiScreen>(); page.Opening += () => { nobody = false; next = 0; seconds = starts = shown = -1; drawn = null; Seats(true); Draw(); }; Net.Nobody += () => { nobody = true; next = 0; };
        for (int i = 0; i < wishes.Length; i++) { byte n = (byte)i; wishes[i].onClick.AddListener(() => { Net.Wish = n; next = 0; }); }
        cancel.onClick.AddListener(() => Stop?.Invoke()); stop.onClick.AddListener(() => Stop?.Invoke()); keep.onClick.AddListener(() => { nobody = false; next = 0; if (Idle) Net.It.Quick(); else Net.Get().KeepLooking(); });
    }

    void Update()
    {
        if (!page.Shown) return; if (!nobody && !Idle) cheese.Rotate(0, 0, -(Controls.calm ? 60 : 190) * Mathf.Min(Time.unscaledDeltaTime, .05f)); if (Time.unscaledTime < next) return; next = Time.unscaledTime + .15f; Draw();
    }

    void Draw()
    {
        int found = Net.Found, begin = Net.StartsIn < 0 ? -1 : Mathf.CeilToInt(Net.StartsIn); if (found > 1 || begin >= 0) nobody = false; bool idle = Idle, asks = nobody || idle;
        var lean = Room.It && found > 1 && !idle ? Room.It.Lean : Lean.Open; bool choice = Net.ChaosQuick, set = Room.It && Room.It.State != RoomState.Lobby; RaceList.Show(wishRow.gameObject, choice); float high = choice ? 650 : 572; if (page.body.sizeDelta.y != high) page.body.sizeDelta = new Vector2(page.body.sizeDelta.x, high);
        if (choice) for (int i = 0; i < wishes.Length; i++) { var s = i == Net.Wish ? on : off; if (wishes[i].image.sprite != s) wishes[i].image.sprite = s; wishes[i].interactable = !set && lean < Lean.SureClassic; }
        if (begin >= 0) { if (begin != starts) heading.text = $"Starting in {begin}"; } else RaceList.Write(heading, idle ? "Another race?" : nobody ? "Nobody is here right now" : !Net.Searching ? "Here we go!" : found > 1 ? "Looking for more riders..." : "Looking for riders..."); starts = begin;
        RaceList.Write(detail, idle ? "Press the button when you want to ride again." : nobody ? "Keep looking, or try again a little later." : set && !Net.Searching ? Room.It.Chaos ? "This one is Cheese Chaos!" : "This one is a Classic Race!" : Lead(lean, choice) is { } lead ? lead : begin >= 0 ? "Get your cheese ready!" : found > 1 ? "The race starts when everybody is ready." : "It takes two to start a race.");
        RaceList.Show(cancel.gameObject, !asks); RaceList.Show(keep.gameObject, asks); RaceList.Show(stop.gameObject, asks); keep.Say(idle ? "New match" : "Keep looking");
        int now = (int)Net.Searched; if (now != seconds) { seconds = now; clock.SetText("{0}:{1:00}", (float)(now / 60), (float)(now % 60)); }
        var q = Net.Quality; if (q != drawn) { drawn = q; int n = q switch { Net.Line.Good => 3, Net.Line.Fair => 2, Net.Line.Poor => 1, _ => 0 }; for (int i = 0; i < bars.Length; i++) bars[i].color = i < n ? new Color32(62, 132, 44, 255) : new Color32(217, 182, 124, 255); line.text = q switch { Net.Line.Good => "Good connection", Net.Line.Fair => "Fair connection", Net.Line.Poor => "Slow connection", _ => "Checking..." }; }
        if (Link.All.Count > 0) Seats(false);                                                            // between two rooms the list is empty for a moment
    }

    /// Only what the host's game says: it decides. choice: this game knows Cheese Chaos; without it a Classic Race is nothing to talk about.
    static string Lead(Lean l, bool choice) => l switch
    {
        Lean.SureChaos => "It will be Cheese Chaos!", Lean.Chaos => "So far Cheese Chaos. Most riders want it.", Lean.Even => "It is even between the two. A draw decides.",
        Lean.SureClassic when choice => "It will be a Classic Race.", Lean.Classic when choice => "So far a Classic Race. Most riders want it.", _ => null
    };

    void Seats(bool clear)
    {
        int most = Mathf.Clamp(Room.It ? Room.It.Seats : RemoteConfigService.Now.seats, 2, seats.Length); if (most != shown) { shown = most; for (int i = 0; i < seats.Length; i++) { seats[i].at.gameObject.SetActive(i < most); seats[i].at.anchoredPosition = new Vector2((i - (most - 1) / 2f) * 180, seats[i].at.anchoredPosition.y); } }
        for (int i = 0; i < most; i++)
        {
            var s = seats[i]; var l = !clear && i < Link.All.Count ? Link.All[i] : null; RaceList.Show(s.filled, l); RaceList.Show(s.empty, !l); bool me = l && l == Link.Mine; var c = me ? chosen : plain; if (s.card.sprite != c) s.card.sprite = c; if (!l) continue;
            RaceList.Write(s.name, l.Name); RaceList.Write(s.note, me ? "You" : l.Away ? "Away" : l.Ready ? "Ready" : "Getting ready"); var p = RaceList.Look(looks, l.Look(Cosmetics.Slot.Scarf)); if (s.look.sprite != p) s.look.sprite = p;
        }
    }
}
