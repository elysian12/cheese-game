using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// QA only: builds Build/QaView.app, where everything drawn also has its exact shape as a collider on layer 30, so QaProbe "view" can measure what the camera sees.
public static class QaView
{
    public static void Build()
    {
        EditorSceneManager.OpenScene("Assets/Sky.unity"); int n = 0;
        foreach (var g in Object.FindObjectsByType<LODGroup>())
            foreach (var x in g.GetLODs()[0].renderers.OfType<MeshRenderer>())
            {
                if (x.GetComponentInParent<CheeseRider>() || x.name.StartsWith("Cloud") || g.name.Contains("Cloud")) continue;
                var from = x.GetComponent<MeshFilter>().sharedMesh; var m = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32, vertices = from.vertices, triangles = from.triangles };
                var o = new GameObject("Drawn") { layer = 30 }; o.transform.SetParent(x.transform, false); o.AddComponent<MeshCollider>().sharedMesh = m; n++;
            }
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), "Assets/QaView.unity");
        var r = BuildPipeline.BuildPlayer(new[] { "Assets/QaView.unity" }, "Build/QaView.app", BuildTarget.StandaloneOSX, BuildOptions.None);
        AssetDatabase.DeleteAsset("Assets/QaView.unity");
        if (r.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded) throw new System.Exception("build " + r.summary.result);
        Debug.Log($"QAVIEW {n} meshes");
    }
}
