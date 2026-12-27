using System;
using System.Collections.Generic;
using Core.DI.Dependency;
using NUnit.Framework;

namespace Core.Tests
{
    public class InjectorTests
    {
        private class Dep { }
        private class OtherDep { }

        private class Base
        {
            public readonly List<string> Calls = new();

            [Inject] public Dep BaseField;

            [Inject] protected virtual void Construct(Dep dep) => Calls.Add("base");
        }

        private class Derived : Base
        {
            [Inject] public OtherDep DerivedField;

            // Без атрибута: override всё равно точка внедрения, вызывается один раз и только он.
            protected override void Construct(Dep dep) => Calls.Add("derived:" + (BaseField != null && DerivedField != null));
        }

        private class WithProperty
        {
            [Inject] public Dep Dep { get; private set; }
        }

        private class WithReadonly
        {
#pragma warning disable CS0649
            [Inject] public readonly Dep Dep;
#pragma warning restore CS0649
        }

        private class WithOptional
        {
            [Inject(Optional = true)] public OtherDep OptionalField;
            public int Number = -1;
            public OtherDep FromParameter;

            [Inject] private void Construct(Dep dep, OtherDep other = null, int number = 7)
            {
                FromParameter = other;
                Number = number;
            }
        }

        private class WithMissingParameter
        {
            public bool Called;

            [Inject] private void Construct(OtherDep other) => Called = true;
        }

        private class Plain { }

        private readonly List<string> _errors = new();
        private readonly List<string> _diagnostics = new();
        private Action<string> _previousDiagnostics;

        [SetUp]
        public void SetUp()
        {
            _errors.Clear();
            _diagnostics.Clear();
            _previousDiagnostics = InjectionProfile.Diagnostics;
            InjectionProfile.Diagnostics = _diagnostics.Add;
            InjectionProfile.ClearCache();
        }

        [TearDown]
        public void TearDown()
        {
            InjectionProfile.Diagnostics = _previousDiagnostics;
            InjectionProfile.ClearCache();
        }

        private static DependencyResolver Resolver(params object[] values) => (Type type, out object value) =>
        {
            foreach (object candidate in values)
            {
                if (type.IsInstanceOfType(candidate))
                {
                    value = candidate;
                    return true;
                }
            }

            value = null;
            return false;
        };

        [Test]
        public void Inheritance_FillsBaseAndDerivedFields_BeforeMethods()
        {
            var target = new Derived();

            Injector.Inject(target, Resolver(new Dep(), new OtherDep()), _errors.Add);

            Assert.That(target.BaseField, Is.Not.Null);
            Assert.That(target.DerivedField, Is.Not.Null);
            Assert.That(_errors, Is.Empty);
        }

        [Test]
        public void OverriddenMethod_IsCalledOnce_MostDerivedImplementation()
        {
            var target = new Derived();

            Injector.Inject(target, Resolver(new Dep(), new OtherDep()), _errors.Add);

            Assert.That(target.Calls, Is.EqualTo(new[] { "derived:True" }));
        }

        [Test]
        public void PropertyWithPrivateSetter_IsInjected()
        {
            var target = new WithProperty();

            Injector.Inject(target, Resolver(new Dep()), _errors.Add);

            Assert.That(target.Dep, Is.Not.Null);
        }

        [Test]
        public void ReadonlyField_IsReportedAndSkipped()
        {
            InjectionProfile profile = InjectionProfile.Get(typeof(WithReadonly));

            Assert.That(profile.IsEmpty, Is.True);
            Assert.That(_diagnostics, Has.Count.EqualTo(1).And.Some.Contains("readonly"));
        }

        [Test]
        public void OptionalMembersAndDefaultParameters_UseFallbacks()
        {
            var target = new WithOptional();

            Injector.Inject(target, Resolver(new Dep()), _errors.Add);

            Assert.That(_errors, Is.Empty);
            Assert.That(target.OptionalField, Is.Null);
            Assert.That(target.FromParameter, Is.Null);
            Assert.That(target.Number, Is.EqualTo(7));
        }

        [Test]
        public void MissingRequiredParameter_MethodIsNotCalled_ErrorReported()
        {
            var target = new WithMissingParameter();

            Injector.Inject(target, Resolver(), _errors.Add);

            Assert.That(target.Called, Is.False);
            Assert.That(_errors, Has.Count.EqualTo(1).And.Some.Contains("OtherDep"));
        }

        [Test]
        public void Profile_IsCached_AndEmptyForPlainTypes()
        {
            Assert.That(InjectionProfile.Get(typeof(Derived)), Is.SameAs(InjectionProfile.Get(typeof(Derived))));
            Assert.That(InjectionProfile.Get(typeof(Plain)), Is.SameAs(InjectionProfile.Empty));
        }
    }
}
