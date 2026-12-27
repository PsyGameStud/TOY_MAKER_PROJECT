using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Core.DI.Dependency;
using Core.DI.Scopes;
using Cysharp.Threading.Tasks;
using NUnit.Framework;

namespace Core.Tests
{
    public class DependencyScopeTests
    {
        private static readonly List<string> Events = new();
        private readonly List<string> _errors = new();
        private Action<string> _previousLog;
        private bool _previousFailFast;

        // ------------------------------ fixtures ------------------------------

        private class A : IInitializable, IPostInitializable, IDisposable
        {
            public void Initialize() => Events.Add("init A");
            public void PostInitialize() => Events.Add("post A");
            public void Dispose() => Events.Add("dispose A");
        }

        private class B : IInitializable, IDisposable
        {
            [Inject] public A A;

            public void Initialize()
            {
                if (A == null)
                    throw new InvalidOperationException("A missing");
                Events.Add("init B");
            }

            public void Dispose() => Events.Add("dispose B");
        }

        private class C : IAsyncInitializable, IAsyncDisposable
        {
            public B B;

            [Inject] private void Construct(B b) => B = b;

            public UniTask Initialize()
            {
                Events.Add("init C");
                return UniTask.CompletedTask;
            }

            public ValueTask DisposeAsync()
            {
                Events.Add("disposeAsync C");
                return default;
            }
        }

        private class Cycle1 : IInitializable
        {
            [Inject] public Cycle2 Other;
            public void Initialize() => Events.Add("init Cycle1");
        }

        private class Cycle2 : IInitializable
        {
            [Inject] public Cycle1 Other;
            public void Initialize() => Events.Add("init Cycle2");
        }

        private class Broken : IInitializable
        {
            public void Initialize() => throw new InvalidOperationException("boom");
        }

        private class NeedsMissing
        {
            [Inject] public A A;
            [Inject] public B Missing;
        }

        private class NeedsOptional
        {
            [Inject(Optional = true)] public B Missing;
        }

        private interface IService { }
        private class GlobalService : IService { }
        private class SceneService : IService { }
        private class Settings { }

        private class Gate : IAsyncInitializable
        {
            public readonly UniTaskCompletionSource Source = new();
            public UniTask Initialize() => Source.Task;
        }

        // ------------------------------ setup ------------------------------

        [SetUp]
        public void SetUp()
        {
            Events.Clear();
            _errors.Clear();
            _previousLog = DependencyScope.LogError;
            _previousFailFast = DependencyScope.FailFast;
            DependencyScope.LogError = _errors.Add;
            DependencyScope.FailFast = false;
        }

        [TearDown]
        public void TearDown()
        {
            DependencyScope.LogError = _previousLog;
            DependencyScope.FailFast = _previousFailFast;
        }

        // ------------------------------ tests ------------------------------

        [Test]
        public void Initialize_FollowsDependencies_NotRegistrationOrder()
        {
            var scope = new DependencyScope("Test");
            var c = new C();
            var b = new B();
            var a = new A();
            scope.RegisterService(c);
            scope.RegisterService(b);
            scope.RegisterService(a);

            Assert.That(scope.State, Is.EqualTo(ScopeState.Registering));
            Assert.That(scope.IsBusy, Is.True);

            Sync.Wait(scope.InitializePendingAsync());

            Assert.That(Events, Is.EqualTo(new[] { "init A", "init B", "init C", "post A" }));
            Assert.That(scope.State, Is.EqualTo(ScopeState.Ready));
            Assert.That(scope.IsBusy, Is.False);
            Assert.That(scope.Progress, Is.EqualTo(1f));
            Assert.That(c.B, Is.SameAs(b));
            Assert.That(b.A, Is.SameAs(a));
        }

        [Test]
        public void Dispose_RunsInReverseInitOrder_IncludingAsyncDisposable()
        {
            var scope = new DependencyScope("Test");
            scope.RegisterService(new C());
            scope.RegisterService(new B());
            scope.RegisterService(new A());
            Sync.Wait(scope.InitializePendingAsync());
            Events.Clear();

            Sync.Wait(scope.DisposeAsync());

            Assert.That(Events, Is.EqualTo(new[] { "disposeAsync C", "dispose B", "dispose A" }));
            Assert.That(scope.State, Is.EqualTo(ScopeState.Disposed));
        }

        [Test]
        public void Cycle_IsReported_AndBothServicesStillInitialize()
        {
            var scope = new DependencyScope("Test");
            scope.RegisterService(new Cycle1());
            scope.RegisterService(new Cycle2());

            Sync.Wait(scope.InitializePendingAsync());

            Assert.That(_errors, Has.Some.Contains("Dependency cycle").And.Contains("Cycle1").And.Contains("Cycle2"));
            Assert.That(Events, Has.Count.EqualTo(2));
        }

        [Test]
        public void FailingService_MarksScopeFailed_OthersInitialize()
        {
            var scope = new DependencyScope("Test");
            scope.RegisterService(new Broken());
            scope.RegisterService(new A());

            Sync.Wait(scope.InitializePendingAsync());

            Assert.That(scope.State, Is.EqualTo(ScopeState.Failed));
            Assert.That(scope.HasFailedServices, Is.True);
            Assert.That(scope.DescribeFailed(), Is.EqualTo("Broken"));
            Assert.That(Events, Does.Contain("init A"));
        }

        [Test]
        public void FailFast_ThrowsInjectionException_WithReadableText()
        {
            var scope = new DependencyScope("Test");
            scope.RegisterService(new A());
            DependencyScope.FailFast = true;

            var exception = Assert.Throws<InjectionException>(() => scope.Inject(new NeedsMissing()));

            Assert.That(exception.Problems, Has.Count.EqualTo(1));
            Assert.That(exception.Message, Does.Contain("'B'"));
        }

        [Test]
        public void OptionalDependency_IsNotAnError()
        {
            var scope = new DependencyScope("Test");
            DependencyScope.FailFast = true;

            Assert.DoesNotThrow(() => scope.Inject(new NeedsOptional()));
        }

        [Test]
        public void WithoutFailFast_MissingDependencyIsLogged_RestIsInjected()
        {
            var scope = new DependencyScope("Test");
            scope.RegisterService(new A());
            var target = new NeedsMissing();

            scope.Inject(target);

            Assert.That(target.A, Is.Not.Null);
            Assert.That(_errors, Has.Count.EqualTo(1));
        }

        [Test]
        public void FailFast_DuringInitialization_MarksServiceFailed()
        {
            DependencyScope.FailFast = true;
            var scope = new DependencyScope("Test");
            scope.RegisterService(new B());

            Sync.Wait(scope.InitializePendingAsync());

            Assert.That(scope.State, Is.EqualTo(ScopeState.Failed));
            Assert.That(scope.DescribeFailed(), Is.EqualTo("B"));
        }

        [Test]
        public void ChildScope_OverridesParent_AndFallsBackToIt()
        {
            var global = new DependencyScope("Global");
            var globalService = new GlobalService();
            var settings = new Settings();
            global.RegisterService(globalService, typeof(IService));
            global.RegisterConfig(typeof(Settings), settings);

            var scene = new DependencyScope("Scene", global);
            Assert.That(scene.TryResolve(typeof(IService), out object fromParent), Is.True);
            Assert.That(fromParent, Is.SameAs(globalService));

            var sceneService = new SceneService();
            scene.RegisterService(sceneService, typeof(IService));

            Assert.That(scene.TryResolve(typeof(IService), out object overridden), Is.True);
            Assert.That(overridden, Is.SameAs(sceneService));
            Assert.That(global.TryResolve(typeof(IService), out object parentValue), Is.True);
            Assert.That(parentValue, Is.SameAs(globalService));
            Assert.That(scene.TryResolve(typeof(Settings), out object config), Is.True);
            Assert.That(config, Is.SameAs(settings));
        }

        [Test]
        public void Unregister_DisposesOnlyAfterLastContract()
        {
            var scope = new DependencyScope("Test");
            scope.RegisterService(new A(), typeof(A), typeof(IInitializable));
            Sync.Wait(scope.InitializePendingAsync());

            Sync.Wait(scope.UnregisterAsync(new[] { typeof(A) }));
            Assert.That(Events, Does.Not.Contain("dispose A"));

            Sync.Wait(scope.UnregisterAsync(new[] { typeof(IInitializable) }));
            Assert.That(Events, Does.Contain("dispose A"));
        }

        [Test]
        public void LateRegistration_WaitsForRunningPass()
        {
            var scope = new DependencyScope("Test");
            var gate = new Gate();
            scope.RegisterService(gate);

            UniTask first = scope.InitializePendingAsync();
            Assert.That(scope.State, Is.EqualTo(ScopeState.Initializing));
            Assert.That(scope.IsBusy, Is.True);

            scope.RegisterService(new A());
            UniTask second = scope.InitializePendingAsync();
            Assert.That(Events, Does.Not.Contain("init A"));

            gate.Source.TrySetResult();
            Sync.Wait(first);
            Sync.Wait(second);

            Assert.That(Events, Does.Contain("init A"));
            Assert.That(scope.State, Is.EqualTo(ScopeState.Ready));
        }

        [Test]
        public void DuplicateContract_IsRejected()
        {
            var scope = new DependencyScope("Test");
            scope.RegisterService(new A());

            Assert.That(scope.RegisterService(new A()), Is.Empty);
            Assert.That(_errors, Has.Count.EqualTo(1));
        }

        [Test]
        public void Register_AfterDispose_Throws()
        {
            var scope = new DependencyScope("Test");
            Sync.Wait(scope.DisposeAsync());

            Assert.Throws<ObjectDisposedException>(() => scope.RegisterService(new A()));
        }
    }
}
