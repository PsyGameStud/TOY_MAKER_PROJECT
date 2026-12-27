using Core.Services.Configurations.Windows;
using Core.UI.Windows.Base;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Core.Services.Windows
{
    /// <summary>
    /// Канвасы контекстов окон. Разрешение, подгонка и порядок сортировки берутся из WindowConfig.
    /// </summary>
    public class WindowContextManager
    {
        private readonly WindowConfig _config;

        private WindowContext _global;
        private WindowContext _session;
        private WindowContext _scene;

        public WindowContextManager(WindowConfig config)
        {
            _config = config;
        }

        // ------------------------------ GLOBAL ------------------------------
        public void CreateGlobalContext()
        {
            if (_global != null) return;

            _global = Create(
                name: "[GLOBAL_CONTEXT]",
                sortingOrder: _config.GlobalSortingOrder,
                persistent: true
            );
        }

        // ------------------------------ GET ------------------------------
        public WindowContext Get(ContextWindowType type)
        {
            return type switch
            {
                ContextWindowType.Global => _global,
                ContextWindowType.Session => GetOrCreateSession(),
                ContextWindowType.Scene => GetOrCreateScene(),
                _ => _global
            };
        }

        private WindowContext GetOrCreateSession()
        {
            if (_session != null) return _session;
            _session = Create("[SESSION_CONTEXT]", _config.SessionSortingOrder, persistent: true);
            return _session;
        }

        private WindowContext GetOrCreateScene()
        {
            if (_scene != null) return _scene;

            _scene = Create("[SCENE_CONTEXT]", _config.SceneSortingOrder, persistent: false);
            SceneManager.MoveGameObjectToScene(_scene.gameObject, SceneManager.GetActiveScene());

            return _scene;
        }

        // ------------------------------ CREATE ------------------------------
        private WindowContext Create(string name, int sortingOrder, bool persistent)
        {
            var go = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = go.GetComponent<Canvas>();

            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.overrideSorting = true;
            canvas.sortingOrder = sortingOrder;

            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = _config.ReferenceResolution;
            scaler.matchWidthOrHeight = _config.MatchWidthOrHeight;

            if (persistent)
                Object.DontDestroyOnLoad(go);

            var ctx = go.AddComponent<WindowContext>();
            ctx.SetContainer(go.transform);

            return ctx;
        }

        // ------------------------------ DESTROY SESSION ------------------------------
        public void DestroySessionContext()
        {
            if (_session == null) return;

            Object.Destroy(_session.gameObject);
            _session = null;
        }
    }
}
