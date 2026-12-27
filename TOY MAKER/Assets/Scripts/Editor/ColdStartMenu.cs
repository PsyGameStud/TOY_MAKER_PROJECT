using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Core.Editor
{
    /// <summary>
    /// Меню «Core Engine → Cold Start».
    ///
    /// Включено: Play с любой сцены запускает игру как в билде — Boot-сцена (глобальные сервисы,
    /// конфиги, инициализация), затем First Scene из BootEntryPoint (главное меню).
    /// Открытая в редакторе сцена при этом не загружается.
    /// Выключено: Play запускает текущую сцену напрямую — быстрее, но без глобальных сервисов.
    ///
    /// Настройка живёт в EditorPrefs и действует на конкретную машину, а не на проект.
    /// </summary>
    [InitializeOnLoad]
    public static class ColdStartMenu
    {
        private const string MENU_PATH = "Core Engine/Cold Start";
        private const string BOOT_SCENE_NAME = "Boot";

        static ColdStartMenu()
        {
            EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;

            // AssetDatabase на момент [InitializeOnLoad] может быть ещё не готова.
            EditorApplication.delayCall += Apply;
        }

        private static bool Enabled
        {
            get => EditorPrefs.GetBool(PreferenceKey, true);
            set => EditorPrefs.SetBool(PreferenceKey, value);
        }

        // Ключ с именем проекта — чтобы настройка не «протекала» между проектами на одной машине.
        private static string PreferenceKey => $"CoreEngine.ColdStart.Enabled.{PlayerSettings.productName}";

        [MenuItem(MENU_PATH)]
        private static void Toggle()
        {
            Enabled = !Enabled;
            Apply();

            Debug.Log(Enabled
                ? "[ColdStart] ON — Play from any scene starts the game from the Boot scene (then the main menu)."
                : "[ColdStart] OFF — Play starts the current scene directly (no global services).");
        }

        [MenuItem(MENU_PATH, true)]
        private static bool ToggleValidate()
        {
            Menu.SetChecked(MENU_PATH, Enabled);
            return !EditorApplication.isPlayingOrWillChangePlaymode;
        }

        /// <summary>
        /// playModeStartScene — штатный механизм Unity: подменяет сцену, с которой стартует Play,
        /// не трогая то, что открыто в редакторе.
        /// </summary>
        private static void Apply()
        {
            if (!Enabled)
            {
                EditorSceneManager.playModeStartScene = null;
                return;
            }

            string bootScenePath = FindBootScenePath();

            if (string.IsNullOrEmpty(bootScenePath))
            {
                Debug.LogError($"[ColdStart] Boot scene not found. Add '{BOOT_SCENE_NAME}' to Build Settings or turn off '{MENU_PATH}'.");
                EditorSceneManager.playModeStartScene = null;
                return;
            }

            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(bootScenePath);
        }

        private static void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            switch (state)
            {
                // PlayMode-тесты стартуют со своей сцены (InitTestScene<guid>) и сами решают, что грузить.
                case PlayModeStateChange.ExitingEditMode when SceneManager.GetActiveScene().name.StartsWith("InitTestScene"):
                    EditorSceneManager.playModeStartScene = null;
                    break;

                case PlayModeStateChange.ExitingEditMode when !Enabled && SceneManager.GetActiveScene().path != FindBootScenePath():
                    Debug.LogWarning($"[ColdStart] OFF — starting from '{SceneManager.GetActiveScene().name}': global services are not registered. Enable '{MENU_PATH}' to boot through the Boot scene.");
                    break;

                case PlayModeStateChange.EnteredEditMode:
                    Apply();
                    break;
            }
        }

        private static string FindBootScenePath()
        {
            // Boot — первая включённая сцена в Build Settings (SceneName.Boot = 0).
            foreach (EditorBuildSettingsScene scene in EditorBuildSettings.scenes)
            {
                if (scene.enabled)
                    return scene.path;
            }

            // Запасной вариант, если Build Settings пуст.
            foreach (string guid in AssetDatabase.FindAssets($"t:SceneAsset {BOOT_SCENE_NAME}"))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (Path.GetFileNameWithoutExtension(path) == BOOT_SCENE_NAME)
                    return path;
            }

            return null;
        }
    }
}
