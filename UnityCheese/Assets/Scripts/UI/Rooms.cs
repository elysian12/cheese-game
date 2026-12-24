using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// The way into a room of friends: name, open or join, waiting, what went wrong, and the short messages while riding. Net does the work, this only shows it.
public class Rooms : MonoBehaviour
{
    public UiScreen together, create, join, lobby, over, wait, search, watch, podium; public UiButton entry;
    [Header("Together")] public TMP_Text codeWhy; public TMP_InputField called; public UiButton open, enter, quick; public RectTransform nameRow, quickRow, roomRow; public Sprite blue; public Material flat;
    [Header("Open a room")] public LevelPick pick; public UiButton[] seats; public UiButton go; public Sprite on, off;
    [Header("Join a room")] public TMP_Text[] boxes; public Image[] frames; public Sprite plain, chosen, ready, waiting; public UiButton[] keys; public UiButton erase, paste, enterCode; public TMP_Text hint;
    [Header("Waiting")] public RectTransform cheese; public TMP_Text waitWords; public UiButton cancel;
    [Header("Messages")] public CanvasGroup note; public TMP_Text noteWords;

    int riders = 4; string code = ""; bool joining, podiumShown; float ended; Net.Trouble? trouble; float noteFor; bool sticky;
    static bool InLevel => LevelFlow.It;

    /// Where this player waits between rides: the lobby among friends, the searching page among strangers.
    public UiScreen Hall => Net.Public || Net.Searching ? search : lobby;

    void Start()
    {
        quick.onClick.AddListener(() => Net.Get().Quick()); together.Opening += Modes; search.GetComponent<Search>().Stop += StopSearch;
        entry.onClick.AddListener(() => Ui.Show(together)); open.onClick.AddListener(() => { Named(called.text); Ui.Show(create); }); enter.onClick.AddListener(() => { Named(called.text); Ui.Show(join); });
        together.Opening += () => { int most = RemoteConfigService.Now.seats - 1; codeWhy.text = $"You get a code to send to {(most == 1 ? "a friend" : most == 2 ? "one or two friends" : "up to three friends")}"; }; together.Opening += () => called.SetTextWithoutNotify(RiderName.Mine); called.onEndEdit.AddListener(Named);
        create.Opening += () => { riders = Mathf.Min(riders, RemoteConfigService.Now.seats); pick.Show(pick.At >= 0 ? pick.At : Mathf.Max(0, Ui.It.catalog.IndexOf(Progress.Last)), true); Seats(); }; pick.Chosen += i => pick.Show(i, true);
        for (int i = 0; i < seats.Length; i++) { int n = i + 2; seats[i].onClick.AddListener(() => { riders = n; Seats(); }); } go.onClick.AddListener(Open);
        join.Opening += () => Type(null); for (int i = 0; i < keys.Length; i++) { char c = RoomCode.Letters[i]; keys[i].onClick.AddListener(() => Type(code + c)); } erase.onClick.AddListener(() => Type(code.Length > 0 ? code[..^1] : "")); paste.onClick.AddListener(Paste); enterCode.onClick.AddListener(Enter);
        cancel.onClick.AddListener(Cancel); Net.Changed += Turn; Net.Failed += t => trouble = t; Net.Said += s => { if (s == Net.Ended) lobby.GetComponent<Lobby>().News(s); else Say(s); }; Net.Finished += () => Invoke(nameof(Over), .7f); lobby.GetComponent<Lobby>().Leave += () => AskLeave();
    }

    /// Only what is switched on, and the page as high as it needs to be.
    void Modes()
    {
        bool q = Net.QuickOffered, r = Net.RoomsOffered; float y = -76; nameRow.gameObject.SetActive(r); quickRow.gameObject.SetActive(q); roomRow.gameObject.SetActive(r);
        void Next(RectTransform t, float high) { t.anchoredPosition = new Vector2(0, y); y -= high; } if (r) Next(nameRow, 140); if (q) Next(quickRow, 162); if (r) Next(roomRow, 214); together.body.sizeDelta = new Vector2(800, 40 - y);
        open.image.sprite = q ? blue : on; open.label.color = open.icon.color = q ? enter.label.color : quick.label.color; open.label.fontSharedMaterial = q ? enter.label.fontSharedMaterial : flat;           // one golden button on a page
    }

    // ---------- open and join ----------
    public void StopSearch() { if (Net.It) Net.It.Leave(); ToMenu(); }
    void Named(string s) { RiderName.Mine = s; called.SetTextWithoutNotify(RiderName.Mine); }
    void Seats() { for (int i = 0; i < seats.Length; i++) { seats[i].image.sprite = riders == i + 2 ? on : off; seats[i].gameObject.SetActive(i + 2 <= RemoteConfigService.Now.seats); } }
    void Open() { joining = false; Net.Get().Create(riders, pick.At); }
    void Enter() { if (code.Length < RoomCode.Length) return; joining = true; Net.Get().Join(code); }

    /// null: only look again.
    void Type(string s)
    {
        if (s != null) code = RoomCode.Clean(s); bool full = code.Length == RoomCode.Length; for (int i = 0; i < boxes.Length; i++) { boxes[i].text = i < code.Length ? code[i].ToString() : ""; frames[i].sprite = i == code.Length ? chosen : plain; }
        enterCode.interactable = full; enterCode.image.sprite = full ? ready : waiting; hint.text = "Six letters and numbers, from your friend.";
    }

    void Paste() { string found = RoomCode.Find(Clipboard.Text); if (found == null) { hint.text = "There is no room code to paste."; return; } Type(found); }

    void Keys()                                                                                 // a real keyboard works too
    {
        if (Ui.Top != join) return; foreach (char c in Input.inputString) if (c == '\b') Type(code.Length > 0 ? code[..^1] : ""); else if (c is '\n' or '\r') Enter(); else if (RoomCode.Clean(c.ToString()) != "") Type(code + c);
        if ((Input.GetKey(KeyCode.LeftCommand) || Input.GetKey(KeyCode.LeftControl)) && Input.GetKeyDown(KeyCode.V)) Paste();
    }

    void Cancel() { bool back = Net.Now == Net.Phase.Back; Net.It.Leave(); if (back) ToMenu(); }

    // ---------- what the connection does ----------
    void Turn()
    {
        if (Net.Searching) { if (!InLevel && !Net.Riding && !Curtain.Busy && Ui.Top != search) ToLobby(); return; }                    // goes from room to room meanwhile
        if (Net.Now == Net.Phase.Connecting) Wait(joining ? "Looking for the room" : "Opening the room");
        else if (Net.Now == Net.Phase.Back) { if (InLevel || Net.Riding) Say("Connection lost. Reconnecting...", true); else Wait("Connection lost.\nLooking for the room"); }
        else if (Net.Now == Net.Phase.In) { if (Ui.Top == wait) Ui.Back(); if (!InLevel && !Net.Riding && !Curtain.Busy && Ui.Top != Hall) ToLobby(); if (sticky) { sticky = false; noteFor = 0; } }
        else { if (Ui.Top == wait) Ui.Back(); sticky = false; noteFor = 0; }
    }

    void Wait(string words) { waitWords.text = words + "..."; Ui.Show(wait); }
    public void ToLobby() { Ui.Clear(); Ui.Show(Ui.It.menu); Ui.Show(Hall); }
    static void ToMenu() { if (InLevel) return; Ui.Clear(); Ui.Show(Ui.It.menu); }

    /// Only the host can: it takes everybody back to the room.
    public void AskEnd() => Ui.Ask(Race.On ? "End the race?" : "End the ride?", "Everybody goes back to the room.", "End", "Ride on", () => { if (Room.It) Room.It.End(); });
    /// sure: the button "Leave" on the results of a public race needs no question; an accidental "back" during the vote does.
    public void AskLeave(bool sure = false)
    {
        void Go() { Net.It.Leave(); ToMenu(); } bool racing = Race.On && !Race.Settled; bool more = Link.All.Count > 1; if (Net.Public && !racing) { if (sure || !more || Race.VoteLeft < 0) Go(); else Ui.Ask("Leave the match?", "The others can race on without you.", "Leave", "Stay", Go); return; }
        if (racing) Ui.Ask("Leave the race?", !more ? "Nobody else is riding, so the race ends." : Net.Public ? "The others ride on without you." : "The others ride on. The room stays open for you.", "Leave", "Stay", Go);
        else Ui.Ask("Leave the room?", more || Net.Now == Net.Phase.Back ? "The others stay. You can come back with the same code." : "Nobody else is here, so the room will close.", "Leave", "Stay", Go);
    }

    void Over() { if (Net.Riding && LevelFlow.It && LevelFlow.It.rider.finished && !podiumShown) { LevelFlow.Resume(); Ui.Clear(); Ui.Show(Race.On ? watch : over); } }

    /// The results of a race, a moment after they are final, so that the finish itself can be seen.
    void Results(float dt)
    {
        if (!Race.On) { ended = 0; if (!Net.Riding) podiumShown = false; return; } if (Ui.Top == over) { Ui.Clear(); Ui.Show(watch); }
        if (!Race.Settled) { ended = 0; if (podiumShown) { podiumShown = false; if (Ui.Top == podium) Ui.Clear(); } return; }
        if (podiumShown || (ended += dt) < 1) return; podiumShown = true; Race.StopWatching(); LevelFlow.Resume(); Ui.Clear(); Ui.Show(podium);
    }

    // ---------- messages ----------
    /// stays: until something changes.
    public void Say(string s, bool stays = false) { if (sticky && !stays || !stays && Ui.Top && Ui.Top == Hall) return; noteWords.text = s; noteFor = 2.6f; sticky = stays; }

    public void Hush() { sticky = false; noteFor = 0; }

    void Update()
    {
        bool here = Net.Offered; if (entry.gameObject.activeSelf != here) entry.gameObject.SetActive(here); Keys(); float dt = Mathf.Min(Time.unscaledDeltaTime, .05f);
        if (!Curtain.Busy)
        {
            if (InLevel) Results(dt); else { podiumShown = false; ended = 0; }
            if (InLevel && LevelFlow.It.shared && !Net.Riding) LevelFlow.ToRoom();                              // out of the ride, for whatever reason
            else if (!InLevel && Net.Now == Net.Phase.Off && !Net.Searching && (Ui.Top == lobby || Ui.Top == search)) ToMenu();
            else if (trouble is { } t && !InLevel && Ui.Top)
            {
                trouble = null; bool again = t.why is "timeout" or "server_full" or "offline"; if (Ui.Top == wait) Ui.Back(); if (Ui.Top == lobby || Ui.Top == search) ToMenu();
                Ui.Tell(t.title, t.words, again ? "Try again" : null, () => { if (t.quick) Net.Get().Quick(); else if (t.code != null) { joining = true; Net.Get().Join(t.code); } else if (joining) Enter(); else Open(); });
            }
        }
        if (wait.Shown) { cheese.Rotate(0, 0, -(Controls.calm ? 60 : 190) * dt); }
        if (!sticky) noteFor -= dt; float a = Mathf.MoveTowards(note.alpha, noteFor > 0 && !Curtain.Busy && (!Ui.Top || Ui.Top == watch) ? 1 : 0, dt * 6); if (a != note.alpha) note.alpha = a;
    }
}
