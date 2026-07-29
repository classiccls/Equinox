#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Equinox.Planning.Editor
{
    [InitializeOnLoad]
    public static class PlanningPrototypeEditorMenu
    {
        public const string PlanningScenePath =
            "Assets/Equinox/Scenes/PlanningPrototype.unity";

        static PlanningPrototypeEditorMenu()
        {
            EditorApplication.delayCall += EnsureSceneInBuildSettings;
        }

        [MenuItem("Equinox/Open Planning Prototype", priority = 10)]
        public static void OpenPlanningPrototype()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            EditorSceneManager.OpenScene(PlanningScenePath);
        }

        [MenuItem("Equinox/Play Planning Prototype", priority = 11)]
        public static void PlayPlanningPrototype()
        {
            OpenPlanningPrototype();
            if (!EditorApplication.isPlayingOrWillChangePlaymode)
                EditorApplication.isPlaying = true;
        }

        [MenuItem("Equinox/Reset Planning Prototype Data", priority = 30)]
        public static void ExplainReset()
        {
            EditorUtility.DisplayDialog(
                "Equinox Planning Prototype",
                "Prototype data resets automatically whenever Play Mode starts. No project assets need to be deleted.",
                "OK");
        }

        private static void EnsureSceneInBuildSettings()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(PlanningScenePath) == null)
                return;

            List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (scenes.Exists(scene => scene.path == PlanningScenePath))
                return;

            scenes.Insert(
                0,
                new EditorBuildSettingsScene(PlanningScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
            Debug.Log("[Equinox] Planning Prototype scene added to Build Settings.");
        }
    }
}
#endif
