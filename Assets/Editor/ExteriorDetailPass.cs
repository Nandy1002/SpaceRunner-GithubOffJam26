using System.IO;
using System.Linq;
using SpaceRunner.Campaign;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SpaceRunner.Editor
{
    // Offline art pass for the distant station: exterior modules and the transit hub landmark.
    // Meshes are rewritten in place (same asset GUIDs), so every saved scene picks them up
    // without regenerating levels. Captures go to Logs/ExteriorDetail/.
    public static partial class ExteriorDetailPass
    {
        const string Log = "Logs/ExteriorDetail/";
        static readonly string[] Modules = { "Exterior Habitat 18m", "Exterior Docking Hub 12m", "Exterior Radiator Wing 12m", "Exterior Truss 6m", "Transit Hub 64m" };

        public static void CaptureBefore() => CaptureAll("before");
        public static void CaptureAfter() => CaptureAll("after");
        public static void ApplyAndCapture() { Apply(); CaptureAfter(); }

        static void CaptureAll(string tag)
        {
            Directory.CreateDirectory(Log);
            foreach (var scene in new[] { "Level01_DockingApproach", "Level05_SecurityCrossfire" })
            {
                EditorSceneManager.OpenScene("Assets/_Scenes/Campaign/" + scene + ".unity");
                foreach (var cam in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None)) cam.enabled = false;
                var camera = new GameObject("Exterior Review Camera").AddComponent<Camera>();
                camera.nearClipPlane = .1f; camera.farClipPlane = 2000;
                foreach (var name in Modules)
                {
                    var filter = Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None)
                        .Where(f => f.sharedMesh != null && f.sharedMesh.name == name)
                        .OrderBy(f => Mathf.Abs(f.transform.position.z - 120)).FirstOrDefault();
                    if (filter == null) continue;
                    var bounds = filter.GetComponent<Renderer>().bounds;
                    float distance = bounds.extents.magnitude * 2.1f;
                    camera.fieldOfView = 40;
                    camera.transform.position = bounds.center + new Vector3(-.55f, .35f, -.75f).normalized * distance;
                    camera.transform.LookAt(bounds.center);
                    StationLightingPolish.Capture(camera, $"{Log}{tag}-{scene}-{name}.png", 1600, 900);
                    camera.fieldOfView = 25;
                    camera.transform.position = bounds.center + new Vector3(.4f, .15f, -.9f).normalized * distance * .55f;
                    camera.transform.LookAt(bounds.center);
                    StationLightingPolish.Capture(camera, $"{Log}{tag}-{scene}-{name}-close.png", 1600, 900);
                }
                // What the player sees: eye height on the route, looking out to the side.
                var level = Object.FindAnyObjectByType<CampaignLevel>();
                camera.fieldOfView = 80;
                foreach (float z in new[] { 60f, 240f })
                    foreach (int side in new[] { -1, 1 })
                    {
                        camera.transform.position = new Vector3(0, 3, z);
                        camera.transform.rotation = Quaternion.LookRotation(new Vector3(side, .05f, .9f));
                        StationLightingPolish.Capture(camera, $"{Log}{tag}-{scene}-route-z{z}-{(side < 0 ? "left" : "right")}.png", 1600, 900);
                    }
                Object.DestroyImmediate(camera.gameObject);
            }
            EditorSceneManager.OpenScene("Assets/_Scenes/Campaign/MainMenu.unity");
            Debug.Log("EXTERIOR_CAPTURE_COMPLETE " + tag);
        }
    }
}
