using Core.Services.Windows;
using Core.UI.Windows.Base;
using NUnit.Framework;
using UnityEngine;

namespace Core.Tests
{
    /// <summary>Стек «назад» на окнах, созданных прямо в тесте (без префабов и анимаций).</summary>
    public class WindowStackManagerTests
    {
        private GameObject _root;
        private WindowStackManager _stack;

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("WindowStackManagerTests");
            _stack = new WindowStackManager();
        }

        [TearDown]
        public void TearDown()
        {
            _stack.Clear();
            Object.DestroyImmediate(_root);
        }

        private TestWindow Create(string name, WindowKind kind, bool closable = true)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_root.transform);
            return go.AddComponent<TestWindow>().Configure(kind, closable);
        }

        [Test]
        public void WindowThatCannotBeClosedByButton_IsNotInStack()
        {
            TestWindow window = Create("Menu", WindowKind.Screen, closable: false);

            _stack.RegisterOpen(window);

            Assert.That(_stack.Stack, Is.Empty);
            Assert.That(_stack.Top, Is.Null);
        }

        [Test]
        public void Top_IsLastPopup_EvenIfScreenOpenedLater()
        {
            TestWindow popup = Create("Popup", WindowKind.Popup);
            TestWindow screen = Create("Screen", WindowKind.Screen);

            _stack.RegisterOpen(popup);
            _stack.RegisterOpen(screen);

            Assert.That(_stack.Top, Is.SameAs(popup));
        }

        [Test]
        public void Top_IsLastScreen_WhenNoPopups()
        {
            TestWindow first = Create("First", WindowKind.Screen);
            TestWindow second = Create("Second", WindowKind.Screen);

            _stack.RegisterOpen(first);
            _stack.RegisterOpen(second);

            Assert.That(_stack.Top, Is.SameAs(second));
        }

        [Test]
        public void ReopenedWindow_MovesToTop_WithoutDuplicates()
        {
            TestWindow first = Create("First", WindowKind.Popup);
            TestWindow second = Create("Second", WindowKind.Popup);
            _stack.RegisterOpen(first);
            _stack.RegisterOpen(second);

            _stack.RegisterOpen(first);

            Assert.That(_stack.Stack, Is.EqualTo(new Window[] { second, first }));
            Assert.That(_stack.Top, Is.SameAs(first));
        }

        [Test]
        public void DestroyedWindow_IsRemoved()
        {
            TestWindow dead = Create("Dead", WindowKind.Popup);
            TestWindow alive = Create("Alive", WindowKind.Screen);
            _stack.RegisterOpen(alive);
            _stack.RegisterOpen(dead);

            Object.DestroyImmediate(dead.gameObject);
            _stack.RemoveDestroyed();

            Assert.That(_stack.Stack, Has.Count.EqualTo(1));
            Assert.That(_stack.Top, Is.SameAs(alive));
        }

        [Test]
        public void Remove_TakesWindowOutWithoutClosingIt()
        {
            TestWindow window = Create("Popup", WindowKind.Popup);
            _stack.RegisterOpen(window);

            _stack.Remove(window);

            Assert.That(_stack.Stack, Is.Empty);
        }
    }
}
