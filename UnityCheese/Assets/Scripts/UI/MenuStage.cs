using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

/// The live picture behind the main menu: the mouse on its cheese in Sky Meadows, a camera that never quite stands still. Tap the mouse and it answers.
[DefaultExecutionOrder(-50)]
public class MenuStage : MonoBehaviour
{
    public CheeseRider rider; public Camera cam; public int music;
    [Tooltip("Metres and degrees")] public float distance = 5.2f, height = 1.15f, around = 24, lens = 34;
    [Tooltip("Where the mouse stands on the screen, 0 left to 1 right")] public float place = .7f;
    public static bool toMap;                              // coming back from a level: straight on to the map
    MouseAnimator mouse; bool leaving; float t, sway; int mask;

    void Awake()
    {
        rider.hold = true; mouse = rider.GetComponent<MouseAnimator>(); mask = cam.cullingMask;
        if (LevelFlow.start == "") return;
        leaving = true; string to = LevelFlow.start; LevelFlow.start = ""; SceneManager.LoadScene(to);          // started for one level: tests, or "-level 4"
    }

    void Start()
    {
        if (leaving || LevelFlow.automated || !Ui.It) return;
        Ui.Clear(true); Ui.Show(Ui.It.menu); if (toMap) Ui.Show(Ui.It.map); toMap = false; Look();
    }

    void Update()
    {
        if (!Input.GetMouseButtonDown(0) || Ui.Top != Ui.It.menu || EventSystem.current && EventSystem.current.IsPointerOverGameObject(Input.touchCount > 0 ? Input.GetTouch(0).fingerId : -1)) return;
        Vector3 at = cam.WorldToScreenPoint(rider.transform.position + Vector3.up * .5f); if (((Vector2)at - (Vector2)Input.mousePosition).magnitude < Screen.height * .32f) { mouse.Cheer(); Sound.Play(Cue.Jump, .8f, 1.15f); }
    }

    void LateUpdate() { t += Time.deltaTime; rider.balance.Lean = Mathf.Sin(t * .9f) * .045f + Mathf.Sin(t * 1.7f) * .02f; Look(); }

    void Look()
    {
        cam.cullingMask = Ui.It && Ui.It.map.Ready ? 0 : mask;                                               // the map covers everything: draw nothing behind it
        float calm = Controls.calm ? .25f : 1, yaw = around + Mathf.Sin(t * .11f) * 7 * calm, up = height + Mathf.Sin(t * .17f) * .16f * calm;
        Vector3 middle = rider.transform.position + Vector3.up * .42f, eye = rider.transform.position + Quaternion.Euler(0, rider.transform.eulerAngles.y + yaw, 0) * new Vector3(0, up, distance);
        cam.fieldOfView = lens; float side = Mathf.Atan((place * 2 - 1) * Mathf.Tan(lens * Mathf.Deg2Rad / 2) * cam.aspect) * Mathf.Rad2Deg;
        cam.transform.position = eye; var look = Quaternion.LookRotation(middle - eye).eulerAngles; cam.transform.rotation = Quaternion.Euler(look.x - 1.5f, look.y - side, 0);
    }
}
