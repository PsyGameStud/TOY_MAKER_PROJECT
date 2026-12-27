using System;
using System.Collections.Generic;
using Core.DI;
using Core.DI.Dependency;
using Core.DI.Scopes;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Core.Editor
{
    /// <summary>
    /// Меню «Core Engine → Validate Injection».
    ///
    /// Регистрация сервисов — это код регистраторов, статически её не узнать, поэтому проверка
    /// идёт в Play Mode по живому контейнеру: после загрузки игры проходит по объектам загруженных
    /// сцен и по всем префабам проекта и находит обязательные [Inject], которым нечего выдать.
    /// Префабы проверяются против scope активной сцены (+ глобального) — так же их инъецирует WindowFactory.
    /// </summary>
    public static class InjectionValidationMenu
    {
        private const string MENU_PATH = "Core Engine/Validate Injection";

        [MenuItem(MENU_PATH)]
        private static void Validate()
        {
            if (!EditorApplication.isPlaying)
            {
                EditorUtility.DisplayDialog("Validate Injection",
                    "Проверка работает в Play Mode: список зарегистрированных сервисов известен только после запуска регистраторов.\n\nЗапустите игру (лучше с Cold Start), дождитесь загрузки и повторите.",
                    "OK");
                return;
            }

            int checkedCount = 0;
            int problemCount = 0;

            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene scene = SceneManager.GetSceneAt(i);
                if (!scene.isLoaded)
                    continue;

                DependencyScope scope = Container.ScopeFor(scene);
                foreach (GameObject root in scene.GetRootGameObjects())
                    CheckObject(root, scope.CanResolve, $"scene '{scene.name}'", ref checkedCount, ref problemCount);
            }

            DependencyScope prefabScope = Container.Current;
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab != null)
                    CheckObject(prefab, prefabScope.CanResolve, path, ref checkedCount, ref problemCount);
            }

            if (problemCount == 0)
                Debug.Log($"[Validate Injection] OK — {checkedCount} components with [Inject] checked, nothing missing.");
            else
                Debug.LogError($"[Validate Injection] {problemCount} missing dependencies in {checkedCount} checked components — see errors above (click to select the object).");
        }

        private static void CheckObject(GameObject root, Func<Type, bool> canResolve, string location, ref int checkedCount, ref int problemCount)
        {
            foreach (MonoBehaviour behaviour in root.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (behaviour == null)
                    continue;

                Type type = behaviour.GetType();
                if (!InjectionValidator.HasInjectionPoints(type))
                    continue;

                checkedCount++;
                List<string> missing = InjectionValidator.FindMissing(type, canResolve);

                foreach (string problem in missing)
                {
                    problemCount++;
                    Debug.LogError($"[Validate Injection] {problem} — not registered ({location}, object '{behaviour.name}').", behaviour);
                }
            }
        }
    }
}
