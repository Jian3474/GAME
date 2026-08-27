using System.IO;
using Riftborn.Unity.Bootstrap;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Riftborn.Editor
{
    /// <summary>
    /// Builds the playable prototype scene.
    /// </summary>
    /// <remarks>
    /// The scene is generated rather than committed as a .unity file on purpose, for now.
    /// While the layout changes daily, a binary-ish scene asset is the worst thing to put in
    /// version control: it merges badly, hides its diff, and breaks whenever a script GUID
    /// changes. Everything the scene contains is built by <see cref="RiftbornGame"/> at runtime,
    /// so the scene itself only needs to hold a camera, an event system and one component.
    ///
    /// Once the layout settles, this graduates to a committed scene with authored prefabs.
    /// </remarks>
    public static class PrototypeSceneBuilder
    {
        private const string ScenePath = "Assets/Scenes/Prototype.unity";

        [MenuItem("Riftborn/Setup/Create Prototype Scene", false, 0)]
        public static void CreatePrototypeScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            UnityEngine.SceneManagement.Scene scene =
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var cameraObject = new GameObject("Main Camera", typeof(Camera));
            cameraObject.tag = "MainCamera";

            var camera = cameraObject.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Riftborn.Unity.Presentation.RiftbornPalette.VoidBlack;
            camera.orthographic = true;
            cameraObject.transform.position = new Vector3(0f, 0f, -10f);

            // The UI is screen-space overlay, but buttons still need an event system.
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

            var game = new GameObject("RiftbornGame");
            game.AddComponent<RiftbornGame>();

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath) ?? "Assets/Scenes");
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.Refresh();

            Debug.Log("[Riftborn] Prototype scene created at " + ScenePath + ". Press Play.");
        }

        [MenuItem("Riftborn/Setup/Open Prototype Scene", false, 1)]
        public static void OpenPrototypeScene()
        {
            if (!File.Exists(ScenePath))
            {
                CreatePrototypeScene();
                return;
            }

            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                EditorSceneManager.OpenScene(ScenePath);
            }
        }

        [MenuItem("Riftborn/Setup/Open Prototype Scene", true, 1)]
        private static bool OpenPrototypeSceneValidate()
        {
            return !Application.isPlaying;
        }
    }
}
