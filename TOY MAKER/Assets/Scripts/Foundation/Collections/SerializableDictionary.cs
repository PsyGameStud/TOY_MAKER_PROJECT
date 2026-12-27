using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Core.Foundation.Collections
{
    /// <summary>
    /// Словарь, который Unity умеет сохранять и показывать в инспекторе (как список пар «ключ — значение»).
    /// Предназначен для данных конфигов: только чтение, в рантайме не меняется.
    ///
    /// Источник правды — сериализованный список; словарь для поиска строится при первом обращении.
    /// Пары с пустым или повторяющимся ключом пропускаются (первая побеждает), об этом пишется предупреждение.
    /// </summary>
    [Serializable]
    public class SerializableDictionary<TKey, TValue> : IReadOnlyDictionary<TKey, TValue>, ISerializationCallbackReceiver
    {
        [Serializable]
        public struct Entry
        {
            public TKey Key;
            public TValue Value;

            public Entry(TKey key, TValue value)
            {
                Key = key;
                Value = value;
            }
        }

        [SerializeField] private List<Entry> _entries = new();

        [NonSerialized] private Dictionary<TKey, TValue> _lookup;

        public SerializableDictionary() { }

        public SerializableDictionary(IEnumerable<KeyValuePair<TKey, TValue>> pairs)
        {
            foreach (KeyValuePair<TKey, TValue> pair in pairs)
                _entries.Add(new Entry(pair.Key, pair.Value));
        }

        /// <summary>Пары в том виде, в каком они лежат в ассете (включая пропущенные дубликаты).</summary>
        public IReadOnlyList<Entry> Entries => _entries;

        public int Count => Lookup.Count;
        public TValue this[TKey key] => Lookup[key];
        public IEnumerable<TKey> Keys => Lookup.Keys;
        public IEnumerable<TValue> Values => Lookup.Values;

        public bool ContainsKey(TKey key) => key != null && Lookup.ContainsKey(key);

        public bool TryGetValue(TKey key, out TValue value)
        {
            if (key == null)
            {
                value = default;
                return false;
            }

            return Lookup.TryGetValue(key, out value);
        }

        public IEnumerator<KeyValuePair<TKey, TValue>> GetEnumerator() => Lookup.GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        private Dictionary<TKey, TValue> Lookup => _lookup ??= Build();

        private Dictionary<TKey, TValue> Build()
        {
            var lookup = new Dictionary<TKey, TValue>(_entries.Count);

            for (int i = 0; i < _entries.Count; i++)
            {
                TKey key = _entries[i].Key;

                if (key == null || (key is string text && text.Length == 0))
                {
                    Debug.LogWarning($"[SerializableDictionary] Entry #{i} has an empty key and is ignored.");
                    continue;
                }

                if (!lookup.TryAdd(key, _entries[i].Value))
                    Debug.LogWarning($"[SerializableDictionary] Duplicate key '{key}' (entry #{i}) is ignored — the first one wins.");
            }

            return lookup;
        }

        void ISerializationCallbackReceiver.OnBeforeSerialize() { }

        // Список мог измениться (загрузка ассета, правка в инспекторе) — перестроим словарь при следующем обращении.
        void ISerializationCallbackReceiver.OnAfterDeserialize() => _lookup = null;
    }
}
