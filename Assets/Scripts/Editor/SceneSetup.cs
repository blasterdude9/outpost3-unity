#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

namespace Outpost3
{
    public static class SceneSetup
    {
        [MenuItem("Outpost3/Setup Scene %#s")]
        public static void Setup()
        {
            // Stop play mode if running
            if (UnityEngine.Application.isPlaying)
            {
                EditorUtility.DisplayDialog("Stop Play Mode First",
                    "Please stop Play mode before running Setup Scene.", "OK");
                return;
            }

            // Clear ALL old Outpost3 objects
            foreach (var name in new[]{"GameController","UICanvas","EventSystem","Terrain","DontDestroyOnLoad"})
            {
                var existing = GameObject.Find(name);
                if (existing) Object.DestroyImmediate(existing);
            }
            // Also remove any objects with missing scripts
            var allObjects = Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None);
            foreach (var go in allObjects)
            {
                var components = go.GetComponents<Component>();
                foreach (var comp in components)
                    if (comp == null) { Object.DestroyImmediate(go); break; }
            }

            // ── GameController ────────────────────────────────────────────────
            var gc = new GameObject("GameController");
            var gm = gc.AddComponent<GameManager>();
            gc.AddComponent<MapRenderer>();
            var input = gc.AddComponent<InputController>();
            var ai    = gc.AddComponent<AIController>();

            // Wire AI to AI player after game starts via a small helper
            gc.AddComponent<AIStarter>();

            // ── Camera ────────────────────────────────────────────────────────
            var camGO = GameObject.Find("Main Camera") ?? new GameObject("Main Camera");
            camGO.tag="MainCamera";
            var cam = camGO.GetComponent<Camera>() ?? camGO.AddComponent<Camera>();
            cam.fieldOfView=60f;
            cam.nearClipPlane=0.1f; cam.farClipPlane=500f;
            camGO.GetComponent<RTSCamera>()?.GetType();
            if(!camGO.GetComponent<RTSCamera>()) camGO.AddComponent<RTSCamera>();

            // ── Directional Light ─────────────────────────────────────────────
            var lightGO = GameObject.Find("Directional Light");
            if (lightGO)
            {
                lightGO.transform.rotation = Quaternion.Euler(50,-30,0);
                var l = lightGO.GetComponent<Light>();
                if(l){l.intensity=1.2f; l.color=new Color(1f,.95f,.85f);}
            }

            // ── UI Canvas ─────────────────────────────────────────────────────
            var canvasGO = new GameObject("UICanvas");
            var ui = canvasGO.AddComponent<UIManager>();

            // ── EventSystem ───────────────────────────────────────────────────
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            // Use new Input System UI module if available
            var isUI = es.AddComponent<InputSystemUIInputModule>();

            // Mark dirty (only in edit mode)
            if (!UnityEngine.Application.isPlaying)
                UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
                    UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene());

            EditorUtility.DisplayDialog("✅ Outpost 3 Ready!",
                "Scene is set up!\n\nPress ▶ Play to start.\n\n" +
                "Controls:\n" +
                "WASD / Arrows = Pan camera\n" +
                "Scroll = Zoom\n" +
                "Q / E = Rotate\n" +
                "Left Click = Select unit\n" +
                "Right Click = Move / Attack order\n" +
                "B = Build menu\n" +
                "Escape = Deselect",
                "Play!");
        }
    }

    // Wires AI to the AI player after GameManager.Start() runs
    public class AIStarter : MonoBehaviour
    {
        void Start()
        {
            var ai = GetComponent<AIController>();
            if (ai && GameManager.Instance?.AIPlayer != null)
                ai.Init(GameManager.Instance.AIPlayer);
            // Hook mark tick
            if (GameManager.Instance != null)
                GameManager.Instance.OnMark += _ => ai?.Tick();
        }
    }
}
#endif
