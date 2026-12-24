using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// The whole interface: one prefab (Resources/UI, made by Editor/UiBuilder) that stays through every scene. Pages lie on a pile; "back" takes the top one off.
public class Ui : MonoBehaviour
{
    public static Ui It { get; private set; }
    public Brand brand; public LevelCatalog catalog;
    public UiScreen menu, map, wardrobe, settings, credits, pause, victory, welcome, dialog, tasks, badges;
    public Hud hud; public Curtain curtain; public Rooms rooms;
    [Header("Dialog")] public TMP_Text question, detail; public UiButton yes, no; public Sprite red, gold, green, cream;
    [Header("Main menu")] public UiButton play, levels, looks, options, about, daily, medals; public TMP_Text where, total, dailyNew, medalsNew; public CoinCount coins;
    [Header("Pause")] public UiButton resume, restart, tune, leave; public TMP_Text place, paused;
    [Header("Closes a page")] public UiButton[] back;

    readonly List<UiScreen> pile = new();
    public static UiScreen Top => It && It.pile.Count > 0 ? It.pile[^1] : null;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Boot() { var p = Resources.Load<Ui>("UI"); if (!p) return; It = Instantiate(p); It.name = "UI"; DontDestroyOnLoad(It.gameObject); }

    void Start()
    {
        play.onClick.AddListener(Play); levels.onClick.AddListener(() => Show(map)); looks.onClick.AddListener(() => Show(wardrobe)); options.onClick.AddListener(() => Show(settings)); about.onClick.AddListener(() => Show(credits)); daily.onClick.AddListener(() => Show(tasks)); medals.onClick.AddListener(() => Show(badges));
        resume.onClick.AddListener(LevelFlow.Resume); restart.onClick.AddListener(() => { if (Net.Riding) { rooms.AskEnd(); } else LevelFlow.Restart(); }); tune.onClick.AddListener(() => Show(settings)); leave.onClick.AddListener(() => { if (Net.Riding) rooms.AskLeave(); else LevelFlow.ToMap(); });
        foreach (var b in back) b.onClick.AddListener(() => Back()); no.onClick.AddListener(() => { var act = stayed; Back(); act?.Invoke(); }); yes.onClick.AddListener(() => { var act = agreed; Back(); act?.Invoke(); });
        menu.Opening += () => { int i = Next; bool fresh = Progress.Last == "" && !Progress.Done(catalog.levels[0]); play.Say(fresh ? "Play" : "Continue"); where.text = $"Level {i + 1}  {catalog.levels[i].title}"; total.text = $"{Progress.Total(catalog)}/{catalog.levels.Length * 3}"; Signs(); };
        Challenges.Changed += Signs; Achievements.Earned += _ => Signs();
        pause.Opening += () =>
        {
            place.text = LevelFlow.It ? $"{LevelFlow.It.level.number}. {LevelFlow.It.level.title}" : ""; bool with = Net.Riding; if (!with && home == null) return;
            home ??= leave.icon.sprite; again ??= restart.icon.sprite; paused.text = with ? "Menu" : "Paused"; bool three = with && (Net.Public || !(Room.It && Room.It.Mine)); if (restart.gameObject.activeSelf == three) { restart.gameObject.SetActive(!three); float up = three ? 98 : -98; foreach (var b in new[] { tune, leave }) ((RectTransform)b.transform).anchoredPosition += Vector2.up * up; pause.body.sizeDelta -= Vector2.up * up; } restart.Say(with ? Race.On ? "End race for all" : "End ride for all" : "Restart", with ? rooms.cancel.icon.sprite : again); leave.Say(with ? Net.Public ? "Leave race" : "Leave room" : "Level map", with ? rooms.open.icon.sprite : home);          // the others ride on, so nothing is paused
            if (with) place.text = Race.On ? "The race goes on" : "The ride goes on";
        };
    }

    /// How many finished challenges and new badges wait. Without challenges the badges have the row to themselves.
    void Signs()
    {
        static void Sign(TMP_Text t, int n) { t.transform.parent.gameObject.SetActive(n > 0); if (n > 0) t.text = n.ToString(); } bool on = Challenges.On; Sign(dailyNew, on ? Challenges.Waiting : 0); Sign(medalsNew, Badges.Fresh);
        if (daily.gameObject.activeSelf == on) return; daily.gameObject.SetActive(on); var t = (RectTransform)medals.transform; float w = ((RectTransform)daily.transform).sizeDelta.x + 8; t.sizeDelta += new Vector2(on ? -w : w, 0); t.anchoredPosition += new Vector2((on ? w : -w) / 2, 0);
    }

    /// Where "continue" leads: the level played last, or the one after it if that is still to be done.
    int Next { get { int i = Mathf.Max(0, catalog.IndexOf(Progress.Last)); return Progress.Done(catalog.levels[i]) && i + 1 < catalog.levels.Length && !Progress.Done(catalog.levels[i + 1]) ? i + 1 : Progress.Open(catalog, i) ? i : 0; } }

    void Play() { if (Welcome.Needed(catalog)) Show(welcome); else LevelFlow.Play(Next); }

    public static void Show(UiScreen s) { if (!It || Top == s) return; if (Top && !s.overlay) Top.Close(); It.pile.Add(s); s.Open(); if (!s.overlay && It.pile.Count > 1) Sound.Play(Cue.Open); }

    /// Takes the top page off. False when it was the last one.
    public static bool Back()
    {
        if (!It || It.pile.Count < 2) return false; var s = Top; It.pile.RemoveAt(It.pile.Count - 1); s.Close(); if (!Top.Shown) Top.Open(); Sound.Play(Cue.Close); return true;
    }

    public static void Clear(bool now = false) { if (!It) return; foreach (var s in It.pile) s.Close(now); It.pile.Clear(); }

    Sprite home, again; Action agreed, stayed;
    /// gain: the yes brings something (green), instead of ending something (red).
    public static void Ask(string what, string more, string yes, string no, Action then, Action otherwise = null, bool gain = false) { It.yes.image.sprite = gain ? It.green : It.red; It.no.image.sprite = gain ? It.cream : It.gold; It.yes.gameObject.SetActive(yes != null); ((RectTransform)It.no.transform).anchoredPosition = new Vector2(yes != null ? 112 : 0, ((RectTransform)It.no.transform).anchoredPosition.y); float extra = Mathf.Max(0, It.detail.GetPreferredValues(more, 440, 0).y - 50); It.dialog.body.sizeDelta = new Vector2(540, 300 + extra); It.detail.rectTransform.sizeDelta = new Vector2(440, 50 + extra); It.question.text = what; It.detail.text = more; It.yes.Say(yes); It.no.Say(no); It.agreed = then; It.stayed = otherwise; Sound.Play(Cue.Open); Show(It.dialog); }

    /// Something to know, and perhaps to try again.
    public static void Tell(string what, string more, string again, Action then) => Ask(what, more, again == null ? null : "Close", again ?? "OK", null, again == null ? null : then);

    void Update() { if (Input.GetKeyDown(KeyCode.Escape)) Escape(); }

    /// Escape, and Android's back button or gesture: always exactly one step back.
    public static void Escape()
    {
        if (!It || Curtain.Busy) return; if (Top == It.rooms.wait) { It.rooms.cancel.onClick.Invoke(); return; } if (Top == It.rooms.lobby) { It.rooms.AskLeave(); return; } if (Top == It.rooms.search) { It.rooms.StopSearch(); return; } if (Top && (Top == It.rooms.watch || Top == It.rooms.podium && Net.Public)) { It.rooms.AskLeave(); return; } if (Top && (Top == It.rooms.over || Top == It.rooms.podium)) { Net.It.ToLobby(); return; } if (Back()) return;
        if (Top == It.menu) Ask("Leave the game?", "Your progress is saved.", "Leave", "Stay", Application.Quit);
        else if (Top == It.pause) { Sound.Play(Cue.Click); LevelFlow.Resume(); }
        else if (Top == It.victory) { if (It.victory.Ready) LevelFlow.ToMap(); }
        else LevelFlow.Pause();
    }
}
