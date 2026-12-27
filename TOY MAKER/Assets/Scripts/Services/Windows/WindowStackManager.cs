using System;
using System.Collections.Generic;
using Core.UI.Windows.Base;
using Cysharp.Threading.Tasks;

namespace Core.Services.Windows
{
    /// <summary>
    /// Стек окон, которые закрываются кнопкой «назад».
    /// Окно попадает в стек при показе и само уходит из него, когда закрылось (OnClosedWindow).
    /// Уничтоженные окна (например, вместе со сценой) вычищаются при каждом обращении.
    /// «Назад» закрывает сначала последний открытый попап, и только если попапов нет — последний экран.
    /// </summary>
    public class WindowStackManager
    {
        private readonly List<Window> _stack = new();
        private readonly Dictionary<Window, Action> _handlers = new();

        public IReadOnlyList<Window> Stack => _stack;

        /// <summary>Окно, которое закроет «назад»: последний попап, иначе последний экран.</summary>
        public Window Top
        {
            get
            {
                for (int i = _stack.Count - 1; i >= 0; i--)
                {
                    if (_stack[i] != null && _stack[i].Kind == WindowKind.Popup)
                        return _stack[i];
                }

                return _stack.Count > 0 ? _stack[^1] : null;
            }
        }

        public void RegisterOpen(Window w)
        {
            RemoveDestroyed();

            if (!w.CanCloseFromButton) return;

            // Повторно открытое окно становится верхним.
            if (_stack.Remove(w))
            {
                _stack.Add(w);
                return;
            }

            Action handler = () => Remove(w);
            _handlers[w] = handler;
            w.OnClosedWindow += handler;
            _stack.Add(w);
        }

        /// <summary>Убирает окно из стека, не закрывая его.</summary>
        public void Remove(Window w)
        {
            _stack.Remove(w);
            TryUnsubscribe(w);
        }

        public async UniTask HideTop()
        {
            RemoveDestroyed();

            Window top = Top;
            if (top == null) return;

            await top.Hide();
        }

        /// <summary>Убирает из стека окна, уничтоженные без закрытия (выгрузка сцены).</summary>
        public void RemoveDestroyed()
        {
            for (int i = _stack.Count - 1; i >= 0; i--)
            {
                if (_stack[i] == null)
                    _stack.RemoveAt(i);
            }

            List<Window> dead = null;
            foreach (Window w in _handlers.Keys)
            {
                if (w == null)
                    (dead ??= new List<Window>()).Add(w);
            }

            if (dead == null) return;

            foreach (Window w in dead)
                _handlers.Remove(w);
        }

        private void TryUnsubscribe(Window w)
        {
            if (!_handlers.TryGetValue(w, out var handler)) return;

            if (w != null)
                w.OnClosedWindow -= handler;

            _handlers.Remove(w);
        }

        public void Clear()
        {
            foreach (var kv in _handlers)
            {
                if (kv.Key != null)
                    kv.Key.OnClosedWindow -= kv.Value;
            }

            _handlers.Clear();
            _stack.Clear();
        }
    }
}
