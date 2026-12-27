using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;
using Object = UnityEngine.Object;

namespace Core.DI.Pool
{
    /// <summary>
    /// Пул компонентов поверх <see cref="ObjectPool{T}"/>.
    ///
    /// - Новые экземпляры создаются через <see cref="Container.Instantiate{T}"/> — [Inject] в них работает.
    /// - Повторный Release того же объекта не портит пул: в редакторе и dev-билде это ошибка в консоли,
    ///   объект второй раз не добавляется.
    /// - maxSize — сколько неактивных объектов хранить; лишние при Release уничтожаются.
    /// - Объект, уничтоженный снаружи, пропускается при Get.
    /// </summary>
    public sealed class ComponentPool<T> : IDisposable where T : Component
    {
        private readonly T _prefab;
        private readonly Transform _parent;
        private readonly ObjectPool<T> _pool;
        private readonly HashSet<T> _inPool = new();

        public ComponentPool(T prefab, Transform parent = null, int prewarm = 0, int maxSize = 100)
        {
            if (prefab == null)
                throw new ArgumentNullException(nameof(prefab));

            _prefab = prefab;
            _parent = parent;
            _pool = new ObjectPool<T>(Create, OnGet, OnRelease, OnDestroy, collectionCheck: false, defaultCapacity: Math.Max(prewarm, 1), maxSize: Math.Max(maxSize, 1));

            if (prewarm > 0)
                Prewarm(prewarm);
        }

        /// <summary>Сколько объектов выдано и ещё не возвращено.</summary>
        public int CountActive => _pool.CountActive;

        /// <summary>Сколько объектов ждут в пуле.</summary>
        public int CountInactive => _pool.CountInactive;

        /// <summary>Взять объект. beforeActivate вызывается до SetActive(true) — удобно выставить позицию и данные.</summary>
        public T Get(Action<T> beforeActivate = null)
        {
            T item;

            // Объект могли уничтожить, пока он лежал в пуле (например, вместе с родителем).
            do
            {
                item = _pool.Get();
            }
            while (item == null);

            _inPool.Remove(item);

            beforeActivate?.Invoke(item);
            item.gameObject.SetActive(true);
            return item;
        }

        public void Release(T item)
        {
            if (item == null)
                return;

            if (_inPool.Contains(item))
            {
                ReportDoubleRelease(item);
                return;
            }

            _pool.Release(item);
        }

        /// <summary>Уничтожить все объекты, лежащие в пуле (выданные остаются у владельцев).</summary>
        public void Clear()
        {
            _pool.Clear();
            _inPool.Clear();
        }

        public void Dispose()
        {
            _pool.Dispose();
            _inPool.Clear();
        }

        private void Prewarm(int count)
        {
            var items = new T[count];
            for (int i = 0; i < count; i++)
                items[i] = _pool.Get();
            foreach (T item in items)
                Release(item);
        }

        private T Create()
        {
            T item = Container.Instantiate(_prefab, _parent);
            item.gameObject.SetActive(false);
            return item;
        }

        private static void OnGet(T item)
        {
            // Активирует Get(), после beforeActivate.
        }

        private void OnRelease(T item)
        {
            _inPool.Add(item);
            if (item != null)
                item.gameObject.SetActive(false);
        }

        private void OnDestroy(T item)
        {
            _inPool.Remove(item);
            if (item != null)
                Object.Destroy(item.gameObject);
        }

        [System.Diagnostics.Conditional("UNITY_EDITOR")]
        [System.Diagnostics.Conditional("DEVELOPMENT_BUILD")]
        private static void ReportDoubleRelease(T item)
        {
            Debug.LogError($"[ComponentPool] '{item.name}' is already in the pool — double Release ignored.", item);
        }
    }
}
