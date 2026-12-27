using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using Core.Foundation.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Core.Tests
{
    public class SerializableDictionaryTests
    {
        private static List<SerializableDictionary<string, int>.Entry> EntriesOf(SerializableDictionary<string, int> dictionary) =>
            (List<SerializableDictionary<string, int>.Entry>)typeof(SerializableDictionary<string, int>)
                .GetField("_entries", BindingFlags.Instance | BindingFlags.NonPublic)
                .GetValue(dictionary);

        // Так Unity восстанавливает словарь: правит сериализованный список и зовёт OnAfterDeserialize.
        private static SerializableDictionary<string, int> Deserialized(params (string Key, int Value)[] entries)
        {
            var dictionary = new SerializableDictionary<string, int>();
            EntriesOf(dictionary).AddRange(entries.Select(e => new SerializableDictionary<string, int>.Entry(e.Key, e.Value)));
            ((ISerializationCallbackReceiver)dictionary).OnAfterDeserialize();
            return dictionary;
        }

        [Test]
        public void Lookup_Works_ForPresentMissingAndNullKeys()
        {
            var dictionary = new SerializableDictionary<string, int>(new Dictionary<string, int> { ["a"] = 1, ["b"] = 2 });

            Assert.That(dictionary.Count, Is.EqualTo(2));
            Assert.That(dictionary["a"], Is.EqualTo(1));
            Assert.That(dictionary.TryGetValue("b", out int b) && b == 2, Is.True);
            Assert.That(dictionary.TryGetValue("x", out _), Is.False);
            Assert.That(dictionary.ContainsKey(null), Is.False);
            Assert.That(dictionary.TryGetValue(null, out _), Is.False);
            Assert.That(dictionary.Keys.OrderBy(k => k), Is.EqualTo(new[] { "a", "b" }));
        }

        [Test]
        public void IsReadOnlyDictionary()
        {
            IReadOnlyDictionary<string, int> dictionary = Deserialized(("a", 1), ("b", 2));

            Assert.That(dictionary.Sum(pair => pair.Value), Is.EqualTo(3));
        }

        [Test]
        public void Deserialize_RebuildsLookup()
        {
            var dictionary = Deserialized(("a", 1));
            EntriesOf(dictionary).Add(new SerializableDictionary<string, int>.Entry("c", 3));

            ((ISerializationCallbackReceiver)dictionary).OnAfterDeserialize();

            Assert.That(dictionary.Count, Is.EqualTo(2));
            Assert.That(dictionary["c"], Is.EqualTo(3));
            Assert.That(dictionary.Entries, Has.Count.EqualTo(2));
        }

        [Test]
        public void DuplicateKey_FirstWins_WithWarning()
        {
            LogAssert.Expect(LogType.Warning, new Regex("Duplicate key 'a'"));

            var dictionary = Deserialized(("a", 1), ("a", 2));

            Assert.That(dictionary.Count, Is.EqualTo(1));
            Assert.That(dictionary["a"], Is.EqualTo(1));
            Assert.That(dictionary.Entries, Has.Count.EqualTo(2), "Entries are kept so the inspector can show the duplicate.");
        }

        [Test]
        public void EmptyKey_IsSkipped_WithWarning()
        {
            LogAssert.Expect(LogType.Warning, new Regex("empty key"));

            var dictionary = Deserialized((null, 1), ("b", 2));

            Assert.That(dictionary.Count, Is.EqualTo(1));
            Assert.That(dictionary.ContainsKey("b"), Is.True);
        }
    }
}
