using System;
using UnityEngine;

/// All levels in the order they unlock.
public class LevelCatalog : ScriptableObject
{
    public LevelData[] levels;
    public int IndexOf(string scene) => Array.FindIndex(levels, l => l.Scene == scene);
}
