using TMPro;
using UnityEngine;

/// The coin balance on a page: a coin and a number that runs to what the wallet holds. Coins still on their way (Hold) are not counted yet. Gone while there is no economy.
public class CoinCount : MonoBehaviour
{
    public GameObject plate; public RectTransform coin; public TMP_Text number;
    UiScreen page; float shown = -1; int written = -1, held; float bump;

    void Awake() => page = GetComponentInParent<UiScreen>(true);

    /// Leaves these out until Arrive brings them.
    public void Hold(int coins) => held += coins;
    public void Arrive(int coins) { held = Mathf.Max(0, held - coins); bump = 1; }
    public void Release() => held = 0;

    void Update()
    {
        if (plate.activeSelf != Wallet.On) plate.SetActive(Wallet.On); if (!plate.activeSelf) return;
        float to = Mathf.Max(0, Wallet.Coins - held), dt = Mathf.Min(Time.deltaTime, .05f);
        shown = shown < 0 || !page || !page.Shown ? to : Mathf.MoveTowards(shown, to, Mathf.Max(60, Mathf.Abs(to - shown) * 6) * dt);
        int n = Mathf.RoundToInt(shown); if (n != written) { written = n; if (n < 1000) number.SetText("{0}", n); else number.SetText("{0},{1:000}", (float)(n / 1000), (float)(n % 1000)); }
        if (bump > 0) { bump = Mathf.Max(0, bump - dt * 6); coin.localScale = Vector3.one * (Controls.calm ? 1 : 1 + .25f * bump); }
    }
}
