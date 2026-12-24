using UnityEngine;
using UnityEngine.UI;

/// The very first start: how do you want to steer? One question, then straight into level 1, where the tips take over.
public class Welcome : MonoBehaviour
{
    public UiButton[] ways; public Image[] cards, ticks; public UiButton rightHand, leftHand, go; public Sprite plain, chosen, on, off; public GameObject touch, keys;

    public static bool Needed(LevelCatalog c) => PlayerPrefs.GetInt("welcomed", 0) == 0 && !Progress.Done(c.levels[0]);     // whoever has played before knows how

    void Start()
    {
        for (int i = 0; i < ways.Length; i++) { int k = i; ways[i].onClick.AddListener(() => { Controls.scheme = (Scheme)k; Controls.calibrated = false; Mark(); }); }
        rightHand.onClick.AddListener(() => { Controls.left = false; Mark(); }); leftHand.onClick.AddListener(() => { Controls.left = true; Mark(); });
        go.onClick.AddListener(() => { PlayerPrefs.SetInt("welcomed", 1); Controls.Save(); AnalyticsService.TutorialBegun(); LevelFlow.Play(0); });
        GetComponent<UiScreen>().Opening += () => { touch.SetActive(TouchInput.Shown); keys.SetActive(!TouchInput.Shown); Mark(); };
    }

    void Mark()
    {
        for (int i = 0; i < cards.Length; i++) { bool me = (int)Controls.scheme == i; cards[i].sprite = me ? chosen : plain; ticks[i].gameObject.SetActive(me); }
        rightHand.image.sprite = Controls.left ? off : on; leftHand.image.sprite = Controls.left ? on : off;
    }
}
