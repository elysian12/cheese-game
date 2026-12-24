using UnityEngine;
using UnityEngine.UI;

/// Coins that fly from where they were earned into a balance. A fixed handful of pictures on a canvas of their own. Reduced motion: no flight, the number simply runs.
public class CoinRain : MonoBehaviour
{
    public Canvas canvas; public Image[] coins;
    static CoinRain it; Vector3[] from; float[] at; int[] worth; CoinCount to; UiScreen page; int left, landed; Vector3 bend;
    const float Flight = .55f, Gap = .09f;

    void Awake() { it = this; from = new Vector3[coins.Length]; at = new float[coins.Length]; worth = new int[coins.Length]; canvas.enabled = false; foreach (var c in coins) c.enabled = false; }

    /// start: in the world of the interface (transform.position). Call it right after the wallet was paid. held: the balance has been told to leave them out already.
    public static void Fly(Vector3 start, CoinCount to, int amount, bool held = false)
    {
        if (!to || amount <= 0) return; if (!held) to.Hold(amount); if (!it || Controls.calm) { to.Arrive(amount); Sound.Play(Cue.CoinsIn); return; }
        it.Land(); it.to = to; it.page = to.GetComponentInParent<UiScreen>(true); it.landed = 0; float unit = it.transform.lossyScale.x; int n = it.left = Mathf.Min(amount, Controls.plain ? 4 : it.coins.Length); it.canvas.enabled = true; it.bend = new Vector3(0, 130 * unit, 0);
        for (int i = 0; i < n; i++) { it.worth[i] = (int)((long)amount * (i + 1) / n - (long)amount * i / n); it.at[i] = -i * Gap; it.from[i] = start + (Vector3)Random.insideUnitCircle * (Controls.plain ? 0 : 38 * unit); }
    }

    /// Whatever is still in the air is there at once.
    void Land() { for (int i = 0; i < coins.Length; i++) { if (worth[i] > 0 && to) to.Arrive(worth[i]); worth[i] = 0; coins[i].enabled = false; } left = 0; canvas.enabled = false; }

    void Update()
    {
        if (left == 0) return; if (!to || page && !page.Shown) { Land(); return; } float dt = Mathf.Min(Time.deltaTime, .05f); var end = to.coin.position;
        for (int i = 0; i < coins.Length; i++)
        {
            if (worth[i] == 0) continue; at[i] += dt; if (at[i] < 0) continue; float t = at[i] / Flight;
            if (t >= 1) { to.Arrive(worth[i]); worth[i] = 0; coins[i].enabled = false; Sound.Play(Cue.Coin, .8f, Mathf.Pow(2, landed++ / 12f)); if (--left == 0) { Sound.Play(Cue.CoinsIn); canvas.enabled = false; } continue; }
            if (!coins[i].enabled) coins[i].enabled = true; float u = t * t * (3 - 2 * t); coins[i].transform.position = Vector3.Lerp(from[i], end, u) + bend * Mathf.Sin(t * Mathf.PI); coins[i].transform.localScale = Vector3.one * Mathf.Lerp(Mathf.Min(1.15f, t * 6), .8f, u);
        }
    }
}
