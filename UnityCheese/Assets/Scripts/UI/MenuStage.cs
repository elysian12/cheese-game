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
    public static bool toMap, toRoom;                      // coming back from a level: straight on to the map, or to the room
    MouseAnimator mouse; bool leaving; float t, aside; int mask;
    public void Cheer() => mouse.Cheer();
    /// What the wardrobe shows: hats from close by, trails from the side.
    [System.NonSerialized] public Cosmetics.Slot focus; Vector3 view, viewV;                               // x farther, y higher, z further round
    /// The middle of the mouse on the screen, in pixels.
    public Vector2 Spot => cam.WorldToScreenPoint(rider.transform.position + Vector3.up * .75f);

    void Awake()
    {
        rider.hold = true; mouse = rider.GetComponent<MouseAnimator>(); mask = cam.cullingMask;
        if (LevelFlow.start == "") return;
        leaving = true; string to = LevelFlow.start; LevelFlow.start = ""; SceneManager.LoadScene(to);          // started for one level: tests, or "-level 4"
    }

    void Start()
    {
        if (leaving || LevelFlow.automated || !Ui.It) return;
        Cosmetics.Dress(rider); RemoteConfigService.Apply(); Ui.Clear(true); Ui.Show(Ui.It.menu); if (toMap) Ui.Show(Ui.It.map); if (toRoom && (Net.In || Net.Searching)) Ui.Show(Ui.It.rooms.Hall); toMap = toRoom = false; Look();
    }

    void Update()
    {
        if (!Input.GetMouseButtonDown(0) || Ui.Top != Ui.It.menu && Ui.Top != Ui.It.wardrobe || EventSystem.current && EventSystem.current.IsPointerOverGameObject(Input.touchCount > 0 ? Input.GetTouch(0).fingerId : -1)) return;
        Vector3 at = cam.WorldToScreenPoint(rider.transform.position + Vector3.up * .5f); if (((Vector2)at - (Vector2)Input.mousePosition).magnitude < Screen.height * .32f) { mouse.Cheer(); Sound.Play(Cue.Jump, .8f, 1.15f); }
    }

    void LateUpdate() { t += Time.deltaTime; view = Vector3.SmoothDamp(view, focus switch { Cosmetics.Slot.Hat => new Vector3(-2, .68f, 0), Cosmetics.Slot.Trail => new Vector3(.5f, 0, 42), _ => default }, ref viewV, .22f); rider.balance.Lean = Mathf.Sin(t * .9f) * .045f + Mathf.Sin(t * 1.7f) * .02f; Look(); }

    void Look()
    {
        cam.cullingMask = Ui.It && Ui.It.map.Ready ? 0 : mask;                                               // the map covers everything: draw nothing behind it
        float calm = Controls.calm ? .25f : 1, yaw = around + view.z + Mathf.Sin(t * .11f) * 7 * calm, up = height + Mathf.Sin(t * .17f) * .16f * calm;
        Vector3 middle = rider.transform.position + Vector3.up * (.42f + view.y), eye = rider.transform.position + Quaternion.Euler(0, rider.transform.eulerAngles.y + yaw, 0) * new Vector3(0, up + view.y * .4f, distance + view.x);
        bool shop = Ui.It && Ui.It.wardrobe.Shown; aside = Mathf.MoveTowards(aside, shop ? 1 : 0, Time.deltaTime * 4); float free = shop || aside > 0 ? (Ui.It.wardrobe.body.position.x + Ui.It.wardrobe.body.rect.width * Ui.It.transform.lossyScale.x) / Screen.width + .01f : 0;      // the wardrobe covers the left: stand in the middle of what is left
        cam.fieldOfView = lens; float side = Mathf.Atan((Mathf.Lerp(place, (1 + free) / 2, aside * aside * (3 - 2 * aside)) * 2 - 1) * Mathf.Tan(lens * Mathf.Deg2Rad / 2) * cam.aspect) * Mathf.Rad2Deg;
        cam.transform.position = eye; var look = Quaternion.LookRotation(middle - eye).eulerAngles; cam.transform.rotation = Quaternion.Euler(look.x - 1.5f, look.y - side, 0);
    }
}
