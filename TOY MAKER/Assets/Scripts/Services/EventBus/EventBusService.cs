using System;
using System.Collections.Generic;
using Core.DI.Dependency;
using UnityEngine;

namespace Core.Services.EventBus
{
    /// <summary>
    /// Шина сигналов: отправитель и получатели не знают друг о друге.
    ///
    /// <code>
    /// // подписка живёт, пока жив компонент
    /// _bus.Subscribe&lt;PlayerDied&gt;(OnPlayerDied, owner: this);
    /// // или вручную
    /// IDisposable subscription = _bus.Subscribe&lt;PlayerDied&gt;(OnPlayerDied);
    /// subscription.Dispose();
    ///
    /// _bus.SendSignal(new PlayerDied(...));
    /// </code>
    ///
    /// Сигналы-структуры не боксятся. Исключение одного подписчика логируется и не мешает остальным.
    /// Подписаться и отписаться можно прямо из обработчика: изменения вступают в силу со следующей отправки.
    /// </summary>
    public sealed class EventBusService : IDependency
    {
        private readonly Dictionary<Type, ISubscriberList> _subscribers = new();
        private readonly Action<Exception> _onSubscriberException;

        public EventBusService() : this(Debug.LogException) { }

        /// <param name="onSubscriberException">Куда отдавать исключения подписчиков (по умолчанию — в консоль).</param>
        public EventBusService(Action<Exception> onSubscriberException)
        {
            _onSubscriberException = onSubscriberException ?? (_ => { });
        }

        /// <summary>
        /// Подписка на сигнал T. Больший priority вызывается раньше; при равном — в порядке подписки.
        /// Возвращает токен: его Dispose отписывает (повторный Dispose безопасен).
        /// </summary>
        public IDisposable Subscribe<T>(Action<T> callback, int priority = 0)
        {
            if (callback == null)
                throw new ArgumentNullException(nameof(callback));

            return GetList<T>().Add(callback, priority);
        }

        /// <summary>
        /// Подписка, которая снимается сама при уничтожении owner — подписки уничтоженных объектов не утекают.
        /// </summary>
        public IDisposable Subscribe<T>(Action<T> callback, MonoBehaviour owner, int priority = 0)
        {
            if (owner == null)
                throw new ArgumentNullException(nameof(owner));

            IDisposable subscription = Subscribe(callback, priority);
            owner.destroyCancellationToken.Register(subscription.Dispose);
            return subscription;
        }

        /// <summary>Отписка по делегату (первое совпадение). Неизвестный сигнал или делегат — не ошибка.</summary>
        public void Unsubscribe<T>(Action<T> callback)
        {
            if (_subscribers.TryGetValue(typeof(T), out ISubscriberList list))
                ((SubscriberList<T>)list).Remove(callback);
        }

        public void SendSignal<T>(T signal)
        {
            if (_subscribers.TryGetValue(typeof(T), out ISubscriberList list))
                ((SubscriberList<T>)list).Send(signal, _onSubscriberException);
        }

        /// <summary>Сколько активных подписчиков на сигнал T.</summary>
        public int SubscriberCount<T>() =>
            _subscribers.TryGetValue(typeof(T), out ISubscriberList list) ? list.Count : 0;

        private SubscriberList<T> GetList<T>()
        {
            if (!_subscribers.TryGetValue(typeof(T), out ISubscriberList list))
            {
                list = new SubscriberList<T>();
                _subscribers.Add(typeof(T), list);
            }

            return (SubscriberList<T>)list;
        }

        private interface ISubscriberList
        {
            int Count { get; }
        }

        private sealed class SubscriberList<T> : ISubscriberList
        {
            private readonly List<Subscription> _items = new();
            private int _sending;
            private bool _hasRemoved;

            public int Count
            {
                get
                {
                    int count = 0;
                    foreach (Subscription item in _items)
                    {
                        if (!item.Removed)
                            count++;
                    }

                    return count;
                }
            }

            public Subscription Add(Action<T> callback, int priority)
            {
                var subscription = new Subscription(this, callback, priority);

                // После последнего с таким же или большим приоритетом — порядок подписки сохраняется.
                int index = _items.FindIndex(item => item.Priority < priority);
                if (index < 0 || _sending > 0)
                    _items.Add(subscription); // во время отправки — в конец, отсортируем после
                else
                    _items.Insert(index, subscription);

                if (_sending > 0)
                    _needsSort = true;

                return subscription;
            }

            private bool _needsSort;

            public void Remove(Action<T> callback)
            {
                foreach (Subscription item in _items)
                {
                    if (!item.Removed && item.Callback == callback)
                    {
                        item.Dispose();
                        return;
                    }
                }
            }

            public void Send(T signal, Action<Exception> onException)
            {
                _sending++;
                int count = _items.Count; // подписавшиеся во время отправки ждут следующего сигнала

                try
                {
                    for (int i = 0; i < count; i++)
                    {
                        Subscription item = _items[i];
                        if (item.Removed)
                            continue;

                        try
                        {
                            item.Callback(signal);
                        }
                        catch (Exception exception)
                        {
                            onException(exception);
                        }
                    }
                }
                finally
                {
                    _sending--;
                    if (_sending == 0)
                        Compact();
                }
            }

            private void MarkRemoved()
            {
                _hasRemoved = true;
                if (_sending == 0)
                    Compact();
            }

            private void Compact()
            {
                if (_hasRemoved)
                {
                    _items.RemoveAll(item => item.Removed);
                    _hasRemoved = false;
                }

                if (_needsSort)
                {
                    // Устойчивая сортировка: при равном приоритете — порядок подписки.
                    var sorted = new List<Subscription>(_items);
                    _items.Clear();
                    foreach (Subscription item in sorted)
                    {
                        int index = _items.FindIndex(existing => existing.Priority < item.Priority);
                        if (index < 0)
                            _items.Add(item);
                        else
                            _items.Insert(index, item);
                    }

                    _needsSort = false;
                }
            }

            public sealed class Subscription : IDisposable
            {
                private readonly SubscriberList<T> _owner;
                public readonly Action<T> Callback;
                public readonly int Priority;

                public Subscription(SubscriberList<T> owner, Action<T> callback, int priority)
                {
                    _owner = owner;
                    Callback = callback;
                    Priority = priority;
                }

                public bool Removed { get; private set; }

                public void Dispose()
                {
                    if (Removed)
                        return;

                    Removed = true;
                    _owner.MarkRemoved();
                }
            }
        }
    }
}
