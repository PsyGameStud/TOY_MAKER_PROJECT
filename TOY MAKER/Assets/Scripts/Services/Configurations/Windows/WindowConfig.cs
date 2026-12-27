using System;
using System.Collections.Generic;
using Core.DI;
using Core.UI.Windows.Base;
using UnityEngine;

namespace Core.Services.Configurations.Windows
{
    [CreateAssetMenu(menuName = "Create Config / Window Config", fileName = "WindowConfig")]
    public class WindowConfig : Config
    {
        [SerializeField] private List<Window> _windows;

        [Header("Canvas")]
        [Tooltip("Разрешение, под которое свёрстаны окна (CanvasScaler.referenceResolution).")]
        [SerializeField] private Vector2 _referenceResolution = new(1920, 1080);
        [Tooltip("0 — подгонять по ширине, 1 — по высоте.")]
        [SerializeField, Range(0f, 1f)] private float _matchWidthOrHeight = 0.5f;
        [Tooltip("Порядок сортировки канвасов контекстов: сцена < сессия < глобальный.")]
        [SerializeField] private int _sceneSortingOrder;
        [SerializeField] private int _sessionSortingOrder = 1;
        [SerializeField] private int _globalSortingOrder = 2;

        [NonSerialized] private Dictionary<Type, Window> _lookup;

        public Vector2 ReferenceResolution => _referenceResolution;
        public float MatchWidthOrHeight => _matchWidthOrHeight;
        public int SceneSortingOrder => _sceneSortingOrder;
        public int SessionSortingOrder => _sessionSortingOrder;
        public int GlobalSortingOrder => _globalSortingOrder;

        public T GetWindow<T>() where T : Window
        {
            _lookup ??= BuildLookup();

            if (_lookup.TryGetValue(typeof(T), out Window window))
                return (T)window;

            throw new KeyNotFoundException($"[WindowConfig] Window '{typeof(T).Name}' is not in '{name}'. Add its prefab to the Windows list.");
        }

        private Dictionary<Type, Window> BuildLookup()
        {
            var lookup = new Dictionary<Type, Window>();

            foreach (Window window in _windows)
            {
                if (window == null)
                {
                    Debug.LogWarning($"[WindowConfig] '{name}' has an empty slot in the Windows list.", this);
                    continue;
                }

                if (!lookup.TryAdd(window.GetType(), window))
                    Debug.LogError($"[WindowConfig] '{window.GetType().Name}' is listed twice in '{name}' — the first prefab is used.", this);
            }

            return lookup;
        }

#if UNITY_EDITOR
        // Список правят в инспекторе во время игры — кеш должен это увидеть.
        private void OnValidate() => _lookup = null;
#endif
    }
}
