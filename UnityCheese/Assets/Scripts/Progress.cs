using UnityEngine;

/// What the player has done, kept on the device. ponytail: PlayerPrefs, move to a save file with a checksum if progress ever has to survive a reinstall or be worth cheating for.
public static class Progress
{
    public static float Best(LevelData l) => PlayerPrefs.GetFloat("best." + l.id, 0);          // 0: never finished
    public static bool Done(LevelData l) => Best(l) > 0;
    public static bool AllOpen { get => PlayerPrefs.GetInt("dev.allopen", 0) == 1; set { PlayerPrefs.SetInt("dev.allopen", value ? 1 : 0); PlayerPrefs.Save(); } }
    public static bool Open(LevelCatalog c, int i) => i == 0 || AllOpen || i > 0 && i < c.levels.Length && Done(c.levels[i - 1]);
    public static string Last { get => PlayerPrefs.GetString("last", ""); set { PlayerPrefs.SetString("last", value); PlayerPrefs.Save(); } }

    /// Returns true for a new best time.
    public static bool Finish(LevelData l, float time)
    {
        float best = Best(l); if (best > 0 && time >= best) return false;
        PlayerPrefs.SetFloat("best." + l.id, time); PlayerPrefs.Save(); return true;
    }

    public static void Reset(LevelCatalog c)
    {
        foreach (var l in c.levels) PlayerPrefs.DeleteKey("best." + l.id);
        PlayerPrefs.DeleteKey("last"); PlayerPrefs.DeleteKey("dev.allopen"); PlayerPrefs.Save();
    }
}
