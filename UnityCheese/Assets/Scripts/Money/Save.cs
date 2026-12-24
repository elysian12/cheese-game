using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

/// Everything the player owns, in one file: coins, their history, looks, challenges, badges. One file means one write: a look and its price change together or not at all.
/// Written beside, flushed, swapped in; the one before stays as a backup. The checksum finds damage, it does not stop anybody who wants to cheat.
public static class Save
{
    public const int Version = 1;
    [Serializable] public class Entry { public string key; public int amount, balance; public long at; }            // at: seconds since 1970, by this device's clock
    [Serializable] public class Count { public string id; public int n; }
    [Serializable] public class Data
    {
        public int version = Version, coins, earned, spent; public List<Entry> ledger = new(); public List<string> paid = new(), owned = new(), worn = new(), badges = new(), seen = new(); public List<Count> counts = new();
        public int day, repeats, ads; public List<string> tasks = new(); public List<int> done = new(); public List<bool> claimed = new();
        public int floor, leap = 1;                                                                        // floor: nothing dated up to this day is ever paid again. leap: the day before the clock last jumped ahead, 0: it did not (see Challenges.Turn)
    }

    const string Head = "cheese-save "; static string folder; static Data d; static int depth; static bool dirty; static readonly Queue<Action> after = new();
    /// This device's clock. Tests bring their own.
    public static Func<DateTime> Clock = () => DateTime.Now;
    /// For tests: writing breaks off here. 1 half the new file, 2 the whole new file, 3 the old backup is gone, 4 the last file is the backup, 5 all done; 0 never.
    public static int breakAt;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Clear() { Use(null); Clock = () => DateTime.Now; breakAt = 0; }
    /// Forgets what is in memory and reads again, as at a start. null: the player's own folder; "": memory only, nothing is written. For tests.
    public static void Use(string where) { folder = where; d = null; depth = 0; dirty = false; after.Clear(); }

    public static Data D => d ??= Load();
    static string At(string end) => Path.Combine(folder ??= Application.persistentDataPath, "save" + end);
    static string Main => At(".json"); static string Fresh => At(".new"); static string Backup => At(".old");

    /// Change D inside, then it is written once. Nested calls write once at the end.
    public static void Commit(Action change)
    {
        _ = D; depth++; try { change(); } finally { depth--; }
        if (depth > 0) return; dirty = true; Flush(); while (depth == 0 && after.Count > 0) Tell(after.Dequeue());
    }
    /// Once everything is written, or at once when nothing is being changed: for whoever wants to hear about it.
    public static void Then(Action tell) { if (depth > 0) after.Enqueue(tell); else Tell(tell); }
    static void Tell(Action a) { try { a(); } catch (Exception e) { Debug.LogException(e); } }              // a page that fails must not take the finish of a ride with it

    /// Writes what could not be written before (a full disk). True when nothing is left to write.
    public static bool Flush()
    {
        if (!dirty) return true; if (folder == "") { dirty = false; return true; }
        try
        {
            string body = JsonUtility.ToJson(d); var bytes = Encoding.UTF8.GetBytes(Head + Sum(body) + "\n" + body); int half = bytes.Length / 2;
            using (var f = new FileStream(Fresh, FileMode.Create, FileAccess.Write)) { f.Write(bytes, 0, half); Step(1); f.Write(bytes, half, bytes.Length - half); f.Flush(true); }
            Step(2); if (File.Exists(Main)) { File.Delete(Backup); Step(3); File.Move(Main, Backup); }     // at every moment one whole file is there
            Step(4); File.Move(Fresh, Main); dirty = false; Step(5); return true;
        }
        catch (Exception e) { Debug.LogWarning($"SAVE not written, kept in memory: {e.GetType().Name}"); return !dirty; }
    }
    static void Step(int n) { if (n == breakAt) throw new IOException("on purpose"); }

    static Data Load()
    {
        foreach (string path in folder == "" ? Array.Empty<string>() : new[] { Main, Fresh, Backup })       // a whole new file is newer than the backup
        {
            string text; try { if (!File.Exists(path)) continue; text = File.ReadAllText(path); } catch (Exception e) { Debug.LogWarning($"SAVE cannot read: {e.GetType().Name}"); continue; }
            var got = Read(text); if (got == null) { Debug.LogWarning("SAVE damaged: " + Path.GetFileName(path)); if (path != Fresh) Aside(path, "damaged", true); continue; }
            if (got.version > Version) { Aside(path, "v" + got.version, false); got.version = Version; }        // an older game after a newer one: what we do not know stays in the copy
            if (path != Main) dirty = true; return got;
        }
        dirty = true; return Migrate();
    }

    /// Kept for whoever wants to look, never deleted.
    static void Aside(string path, string why, bool move)
    {
        try { string to = At($".{why}-{DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}" + Path.GetExtension(path)); if (move) File.Move(path, to); else File.Copy(path, to); } catch (Exception e) { Debug.LogWarning($"SAVE cannot be put aside: {e.GetType().Name}"); }
    }

    static Data Read(string text)
    {
        int line = text.IndexOf('\n'); if (line < 0 || !text.StartsWith(Head, StringComparison.Ordinal)) return null; string body = text[(line + 1)..]; if (text[Head.Length..line] != Sum(body)) return null;
        try
        {
            var x = JsonUtility.FromJson<Data>(body); if (x == null || x.version < 1) return null; x.ledger ??= new(); x.paid ??= new(); x.owned ??= new(); x.worn ??= new(); x.badges ??= new(); x.seen ??= new(); x.counts ??= new(); x.tasks ??= new(); x.done ??= new(); x.claimed ??= new();
            x.coins = Math.Max(0, x.coins); if (x.done.Count != x.tasks.Count || x.claimed.Count != x.tasks.Count) { x.tasks.Clear(); x.done.Clear(); x.claimed.Clear(); } return x;
        }
        catch (Exception) { return null; }
    }

    static string Sum(string s) { ulong h = 14695981039346656037; foreach (char c in s) h = unchecked((h ^ c) * 1099511628211); return h.ToString("x16"); }      // FNV-1a

    /// From the game as it was up to Phase 14: looks won and worn. The old keys stay. Levels and stars stay where they are; Wallet.Settle pays for them.
    static Data Migrate()
    {
        var x = new Data(); foreach (var i in Cosmetics.All) if (!i.Free && PlayerPrefs.GetInt("own." + i.id, 0) == 1) x.owned.Add(i.id);
        foreach (Cosmetics.Slot s in Enum.GetValues(typeof(Cosmetics.Slot))) { string id = PlayerPrefs.GetString("wear." + s, ""); if (x.owned.Contains(id)) x.worn.Add(id); }
        return x;
    }

    /// For tests: gone, as after installing anew.
    public static void Forget() { if (folder != "") foreach (string p in new[] { Main, Fresh, Backup }) File.Delete(p); Use(folder); }
}
