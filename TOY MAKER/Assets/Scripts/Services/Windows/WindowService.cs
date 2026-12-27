using System;
using System.Collections.Generic;
using System.Linq;
using Core.DI.Dependency;
using Core.Services.Configurations.Windows;
using Core.UI.Windows.Base;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Core.Services.Windows
{
    public class WindowService : IDependency, IInitializable, IDisposable
    {
        [Inject(Optional = true)] private IBackButtonSource _backButton;
        [Inject] private WindowConfig _config;

        private WindowRegistry _registry;
        private WindowStackManager _stackManager;
        private WindowContextManager _contexts;
        private WindowFactory _factory;

        private int _backBlockers;

        public WindowStackManager StackManager => _stackManager;

        /// <summary>Кнопка «назад» сейчас не закрывает окна (например, идёт загрузка сцены).</summary>
        public bool IsBackBlocked => _backBlockers > 0;

        public void Initialize()
        {
            _registry = new WindowRegistry();
            _stackManager = new WindowStackManager();
            _contexts = new WindowContextManager(_config);
            _factory = new WindowFactory();

            _contexts.CreateGlobalContext();

            if (_backButton != null)
                _backButton.BackPressed += OnBack;

            SceneManager.sceneUnloaded += OnSceneUnloaded;
        }

        private void OnBack()
        {
            if (IsBackBlocked)
                return;

            _stackManager.HideTop().Forget();
        }

        // Окна сценового контекста уничтожаются вместе со сценой — убираем ссылки на них.
        private void OnSceneUnloaded(Scene scene)
        {
            _stackManager.RemoveDestroyed();
            _registry.RemoveDestroyed();
        }

        /// <summary>
        /// Запрещает кнопке «назад» закрывать окна, пока не будет вызван Dispose у результата.
        /// Блокировки складываются: кнопка оживает, когда сняты все.
        /// </summary>
        public IDisposable BlockBack()
        {
            _backBlockers++;
            return new BackBlock(this);
        }

        // ------------------------------ QUERY ------------------------------
        /// <summary>Окно этого типа уже создано (открыто или скрыто).</summary>
        public bool TryGetWindow<T>(out T window) where T : Window => _registry.TryGet(out window) && window != null;

        /// <summary>Окно этого типа сейчас открыто.</summary>
        public bool IsOpened<T>() where T : Window => TryGetWindow(out T window) && window.IsOpened;

        // ------------------------------ SHOW ------------------------------
        /// <summary>Показать окно и дождаться конца анимации.</summary>
        public UniTask Show<T>() where T : Window
        {
            T window = Prepare<T>();
            return window.Show();
        }

        /// <summary>Показать окно с аргументами (окно — наследник Window&lt;TArgs&gt;).</summary>
        public UniTask Show<TWindow, TArgs>(TArgs args) where TWindow : Window<TArgs>
        {
            TWindow window = Prepare<TWindow>();
            return window.Show(args);
        }

        private T Prepare<T>() where T : Window
        {
            var window = (T)_registry.GetOrCreate<T>(() =>
            {
                T prefab = _config.GetWindow<T>();
                WindowContext context = _contexts.Get(prefab.CurrentContextWindowType);
                return _factory.Create(prefab, context);
            });

            PlaceOnTop(window);
            _stackManager.RegisterOpen(window);
            return window;
        }

        // Попапы всегда над экранами своего канваса: новый экран встаёт под ними.
        private static void PlaceOnTop(Window window)
        {
            Transform parent = window.transform.parent;
            window.transform.SetAsLastSibling();

            if (window.Kind == WindowKind.Popup || parent == null)
                return;

            int index = window.transform.GetSiblingIndex();
            for (int i = 0; i < parent.childCount; i++)
            {
                Transform child = parent.GetChild(i);
                if (child != window.transform && child.TryGetComponent(out Window other) && other.Kind == WindowKind.Popup)
                {
                    index = i;
                    break;
                }
            }

            window.transform.SetSiblingIndex(index);
        }

        // ------------------------------ HIDE ------------------------------
        /// <summary>Закрывает окно и ждёт конца анимации. Из стека окно уходит само по OnClosedWindow.</summary>
        public async UniTask Hide<T>() where T : Window
        {
            if (_registry.TryGet<T>(out var window) && window != null)
                await window.Hide();
        }

        /// <summary>Закрывает все окна, кроме помеченных IgnoreHideAll, и ждёт конца анимаций.</summary>
        public async UniTask HideAll()
        {
            List<Window> toHide = _registry.All()
                .Where(w => !w.IgnoreHideAll)
                .ToList();

            foreach (Window w in toHide)
                _stackManager.Remove(w);

            _registry.RemoveDestroyed();

            await UniTask.WhenAll(toHide.Select(w => w.Hide()));
        }

        // ------------------------------ SESSION RESET ------------------------------
        public void ResetSession()
        {
            // Destroy срабатывает в конце кадра, поэтому из стека окна убираются заранее.
            foreach (Window w in _registry.All().Where(w => w.CurrentContextWindowType == ContextWindowType.Session))
                _stackManager.Remove(w);

            _contexts.DestroySessionContext();
            _registry.RemoveSessionWindows();
        }

        // ------------------------------ CLEANUP ------------------------------
        public void Dispose()
        {
            if (_backButton != null)
                _backButton.BackPressed -= OnBack;

            SceneManager.sceneUnloaded -= OnSceneUnloaded;

            foreach (var w in _registry.All())
                if (w != null)
                    UnityEngine.Object.Destroy(w.gameObject);

            _registry.Clear();
            _stackManager.Clear();
        }

        private sealed class BackBlock : IDisposable
        {
            private WindowService _owner;

            public BackBlock(WindowService owner) => _owner = owner;

            public void Dispose()
            {
                if (_owner == null)
                    return;

                _owner._backBlockers--;
                _owner = null;
            }
        }
    }
}
