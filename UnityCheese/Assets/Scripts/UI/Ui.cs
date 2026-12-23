using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// The whole interface: one prefab (Resources/UI, made by Editor/UiBuilder) that stays through every scene. Pages lie on a pile; "back" takes the top one off.
public class Ui : MonoBehaviour
{
    public static Ui It { get; private set; }
    public Brand brand; public LevelCatalog catalog;
    public UiScreen menu, map, wardrobe, settings, credits, pause, victory, welcome, dialog;
    public Hud hud; public Curtain curtain;
    [Header("Dialog")] public TMP_Text question, detail; public UiButton yes, no;
    [Header("Main menu")] public UiButton play, levels, looks, options, about; public TMP_Text where, total;
    [Header("Pause")] public UiButton resume, restart, tune, leave; public TMP_Text place;
    [Header("Closes a page")] public UiButton[] back;

    readonly List<UiScreen> pile = new();
    public static UiScreen Top => It && It.pile.Count > 0 ? It.pile[^1] : null;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Boot() { var p = Resources.Load<Ui>("UI"); if (!p) return; It = Instantiate(p); It.name = "UI"; DontDestroyOnLoad(It.gameObject); }

    void Start()
    {
        play.onClick.AddListener(Play); levels.onClick.AddListener(() => Show(map)); looks.onClick.AddListener(() => Show(wardrobe)); options.onClick.AddListener(() => Show(settings)); about.onClick.AddListener(() => Show(credits));
        resume.onClick.AddListener(LevelFlow.Resume); restart.onClick.AddListener(LevelFlow.Restart); tune.onClick.AddListener(() => Show(settings)); leave.onClick.AddListener(LevelFlow.ToMap);
        foreach (var b in back) b.onClick.AddListener(() => Back()); no.onClick.AddListener(() => Back()); yes.onClick.AddListener(() => { var act = agreed; Back(); act?.Invoke(); });
        menu.Opening += () => { int i = Next; bool fresh = Progress.Last == "" && !Progress.Done(catalog.levels[0]); play.Say(fresh ? "Play" : "Continue"); where.text = $"Level {i + 1}  {catalog.levels[i].title}"; total.text = $"{Progress.Total(catalog)}/{catalog.levels.Length * 3}"; };
        pause.Opening += () => place.text = LevelFlow.It ? $"{LevelFlow.It.level.number}. {LevelFlow.It.level.title}" : "";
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

    Action agreed;
    public static void Ask(string what, string more, string yes, string no, Action then) { It.question.text = what; It.detail.text = more; It.yes.Say(yes); It.no.Say(no); It.agreed = then; Sound.Play(Cue.Open); Show(It.dialog); }

    void Update() { if (Input.GetKeyDown(KeyCode.Escape)) Escape(); }

    /// Escape, and Android's back button or gesture: always exactly one step back.
    public static void Escape()
    {
        if (!It || Curtain.Busy || Back()) return;
        if (Top == It.menu) Ask("Leave the game?", "Your progress is saved.", "Leave", "Stay", Application.Quit);
        else if (Top == It.pause) { Sound.Play(Cue.Click); LevelFlow.Resume(); }
        else if (Top == It.victory) { if (It.victory.Ready) LevelFlow.ToMap(); }
        else LevelFlow.Pause();
    }
}
