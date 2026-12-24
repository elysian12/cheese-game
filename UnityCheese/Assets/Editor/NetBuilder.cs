using System.IO;
using Fusion;
using UnityEditor;
using UnityEngine;

/// The two things that exist in a room: the room itself and one link for each player. No pictures, only shared values.
public static class NetBuilder
{
    [MenuItem("Cheese/Rebuild network objects")]
    public static void Build() { Directory.CreateDirectory("Assets/Resources/Net"); Make<Room>("Room"); Make<Link>("Link"); AssetDatabase.SaveAssets(); Debug.Log("CHEESE network objects built"); }

    static void Make<T>(string name) where T : NetworkBehaviour
    {
        string path = $"Assets/Resources/Net/{name}.prefab"; if (File.Exists(path)) return;
        var o = new GameObject(name, typeof(NetworkObject), typeof(T)); PrefabUtility.SaveAsPrefabAsset(o, path); Object.DestroyImmediate(o);
    }
}
