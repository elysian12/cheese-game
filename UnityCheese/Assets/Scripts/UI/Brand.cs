using UnityEngine;

/// The game's name as players see it, in one place: Assets/UI/Brand.asset. A working title until the director decides.
[CreateAssetMenu(menuName = "Cheese Rider/Brand")]
public class Brand : ScriptableObject
{
    public string title = "Cheese Rider", tagline = "Roll, wobble, don't fall!";
    [Tooltip("A finished logo. Empty: the title is written on the wooden sign")] public Sprite logo;
}
