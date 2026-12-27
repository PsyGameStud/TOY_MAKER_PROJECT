using System;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace Core.DI.DependencyRegistrators
{
    [DefaultExecutionOrder(-4000)]
    public abstract class ComponentRegistrator : DependencyRegistrator
    {
        protected void RegisterMonoServiceFromInstance<T>(object instance, bool reparent = false)
        {
            RegisterMonoServiceFromInstance(instance, reparent, typeof(T));
        }

        protected void RegisterMonoServiceFromInstance(object instance, bool reparent = false, params Type[] contractTypes)
        {
            RegisteredTypes.AddRange(Scope.RegisterService(instance, contractTypes));

            if (reparent)
            {
                if (instance is MonoBehaviour monoBehaviour && monoBehaviour.transform.parent != transform)
                    monoBehaviour.transform.SetParent(transform);
            }
        }

        protected void RegisterMonoServiceFromPrefab<T>(Component prefab)
        {
            RegisterMonoServiceFromPrefab(prefab, typeof(T));
        }

        protected void RegisterMonoServiceFromPrefab(Component prefab, params Type[] contractTypes)
        {
            Component component = Instantiate(prefab, transform);
            RegisteredTypes.AddRange(Scope.RegisterService(component, contractTypes));
        }

        protected void RegisterNonMonoService<T>(object instance)
        {
            RegisterNonMonoService(instance, typeof(T));
        }

        protected void RegisterNonMonoService(object instance, params Type[] contractTypes)
        {
            RegisteredTypes.AddRange(Scope.RegisterService(instance, contractTypes));
        }

        protected sealed override void UnregisterDependency()
        {
            Scope.UnregisterAsync(RegisteredTypes.ToArray()).Forget(exception => Debug.LogException(exception));
        }
    }
}
