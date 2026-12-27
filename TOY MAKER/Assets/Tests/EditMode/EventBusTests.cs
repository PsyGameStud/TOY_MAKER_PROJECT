using System;
using System.Collections.Generic;
using Core.Services.EventBus;
using NUnit.Framework;

namespace Core.Tests
{
    public class EventBusTests
    {
        private struct Ping
        {
            public int Value;
        }

        private readonly List<string> _log = new();
        private readonly List<Exception> _exceptions = new();
        private EventBusService _bus;

        [SetUp]
        public void SetUp()
        {
            _log.Clear();
            _exceptions.Clear();
            _bus = new EventBusService(_exceptions.Add);
        }

        [Test]
        public void HigherPriorityFirst_EqualPriorityInSubscriptionOrder()
        {
            _bus.Subscribe<Ping>(_ => _log.Add("a0"));
            _bus.Subscribe<Ping>(_ => _log.Add("b5"), 5);
            _bus.Subscribe<Ping>(_ => _log.Add("c0"));
            _bus.Subscribe<Ping>(_ => _log.Add("d5"), 5);

            _bus.SendSignal(new Ping());

            Assert.That(_log, Is.EqualTo(new[] { "b5", "d5", "a0", "c0" }));
        }

        [Test]
        public void DisposingSubscription_Unsubscribes_AndIsIdempotent()
        {
            IDisposable subscription = _bus.Subscribe<Ping>(_ => _log.Add("x"));

            subscription.Dispose();
            subscription.Dispose();
            _bus.SendSignal(new Ping());

            Assert.That(_log, Is.Empty);
            Assert.That(_bus.SubscriberCount<Ping>(), Is.Zero);
        }

        [Test]
        public void UnsubscribeByDelegate_AndUnknownSignal_AreSafe()
        {
            Action<Ping> handler = _ => _log.Add("h");
            _bus.Subscribe(handler);

            _bus.Unsubscribe(handler);
            Assert.DoesNotThrow(() => _bus.Unsubscribe<string>(_ => { }));
            _bus.SendSignal(new Ping());

            Assert.That(_log, Is.Empty);
        }

        [Test]
        public void SubscriberException_IsIsolated()
        {
            _bus.Subscribe<Ping>(_ => throw new InvalidOperationException("boom"), 10);
            _bus.Subscribe<Ping>(_ => _log.Add("after"));

            _bus.SendSignal(new Ping());

            Assert.That(_log, Is.EqualTo(new[] { "after" }));
            Assert.That(_exceptions, Has.Count.EqualTo(1));
        }

        [Test]
        public void SubscribeDuringSend_IsCalledFromNextSend_WithPriority()
        {
            bool added = false;
            _bus.Subscribe<Ping>(_ =>
            {
                _log.Add("first");
                if (added)
                    return;

                added = true;
                _bus.Subscribe<Ping>(__ => _log.Add("late-high"), 100);
            });

            _bus.SendSignal(new Ping());
            Assert.That(_log, Is.EqualTo(new[] { "first" }));

            _log.Clear();
            _bus.SendSignal(new Ping());
            Assert.That(_log, Is.EqualTo(new[] { "late-high", "first" }));
        }

        [Test]
        public void UnsubscribeDuringSend_SkipsRemovedSubscriber()
        {
            IDisposable second = null;
            _bus.Subscribe<Ping>(_ =>
            {
                _log.Add("1");
                second.Dispose();
            }, 1);
            second = _bus.Subscribe<Ping>(_ => _log.Add("2"));

            _bus.SendSignal(new Ping());

            Assert.That(_log, Is.EqualTo(new[] { "1" }));
            Assert.That(_bus.SubscriberCount<Ping>(), Is.EqualTo(1));
        }

        [Test]
        public void NestedSend_IsDelivered()
        {
            _bus.Subscribe<Ping>(p =>
            {
                _log.Add("p" + p.Value);
                if (p.Value == 0)
                    _bus.SendSignal(new Ping { Value = 1 });
            });

            _bus.SendSignal(new Ping());

            Assert.That(_log, Is.EqualTo(new[] { "p0", "p1" }));
        }
    }
}
