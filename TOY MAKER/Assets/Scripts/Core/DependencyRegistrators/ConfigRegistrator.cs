using System;
using UnityEngine;

namespace Core.DI.DependencyRegistrators
{
    [DefaultExecutionOrder(-5000)]
    public abstract class ConfigRegistrator : DependencyRegistrator
    {
        protected void RegisterConfig<T>(object config)
        {
            if (Scope.RegisterConfig(typeof(T), config))
                RegisteredTypes.Add(typeof(T));
        }

        protected sealed override void UnregisterDependency()
        {
            foreach (Type registeredType in RegisteredTypes)
                Scope.UnregisterConfig(registeredType);
        }
    }
}
