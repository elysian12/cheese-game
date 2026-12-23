using UnityEngine;

/// What the player has done, kept on the device. ponytail: PlayerPrefs, move to a save file with a checksum if progress ever has to survive a reinstall or be worth cheating for.
public static class Progress
{
    public const int FewFalls = 2;

    public static float Best(LevelData l) => PlayerPrefs.GetFloat("best." + l.id, 0);          // 0: never finished
    public static bool Done(LevelData l) => Best(l) > 0;
    public static bool AllOpen { get => PlayerPrefs.GetInt("dev.allopen", 0) == 1; set { PlayerPrefs.SetInt("dev.allopen", value ? 1 : 0); PlayerPrefs.Save(); } }
    public static bool Open(LevelCatalog c, int i) => i == 0 || AllOpen || i > 0 && i < c.levels.Length && Done(c.levels[i - 1]);
    public static string Last { get => PlayerPrefs.GetString("last", ""); set { PlayerPrefs.SetString("last", value); PlayerPrefs.Save(); } }

    /// One star for arriving, one for at most two falls, one for the time. They open nothing.
    public static int Rate(LevelData l, float time, int falls) => 1 + (falls <= FewFalls ? 1 : 0) + (time <= l.par ? 1 : 0);
    /// The most stars earned in one ride. Saves from before there were stars know the best time only, and get what that proves.
    public static int Stars(LevelData l) => !Done(l) ? 0 : PlayerPrefs.GetInt("stars." + l.id, Best(l) <= l.par ? 2 : 1);
    public static int Total(LevelCatalog c) { int n = 0; foreach (var l in c.levels) n += Stars(l); return n; }

    /// Returns true for a new best time.
    public static bool Finish(LevelData l, float time, int falls)
    {
        float best = Best(l); int stars = Mathf.Max(Stars(l), Rate(l, time, falls)); bool better = best <= 0 || time < best;
        PlayerPrefs.SetInt("stars." + l.id, stars); if (better) PlayerPrefs.SetFloat("best." + l.id, time); PlayerPrefs.Save(); return better;
    }

    public static void Reset(LevelCatalog c)
    {
        foreach (var l in c.levels) { PlayerPrefs.DeleteKey("best." + l.id); PlayerPrefs.DeleteKey("stars." + l.id); }
        PlayerPrefs.DeleteKey("last"); PlayerPrefs.DeleteKey("dev.allopen"); PlayerPrefs.Save();
    }
}
