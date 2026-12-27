using System;

namespace Core.DI.Dependency
{
    /// <summary>Источник зависимостей для инъекции.</summary>
    internal delegate bool DependencyResolver(Type type, out object value);

    /// <summary>
    /// Выполняет инъекцию по профилю типа. Вынесен из Container и не зависит от UnityEngine,
    /// поэтому поведение атрибута проверяется обычными тестами.
    /// </summary>
    internal static class Injector
    {
        public static void Inject(object target, DependencyResolver resolve, Action<string> onError)
        {
            if (target == null)
                return;

            InjectionProfile profile = InjectionProfile.Get(target.GetType());
            if (profile.IsEmpty)
                return;

            string targetName = target.GetType().Name;

            foreach (InjectionMember member in profile.Members)
            {
                if (resolve(member.ValueType, out object value))
                    member.SetValue(target, value);
                else if (!member.Optional)
                    onError?.Invoke($"Cannot inject '{member.ValueType.Name}' into '{targetName}.{member.Name}' — nothing registered.");
            }

            foreach (InjectionMethod method in profile.Methods)
            {
                if (TryBuildArguments(method, targetName, resolve, onError, out object[] arguments))
                    method.Method.Invoke(target, arguments);
            }
        }

        private static bool TryBuildArguments(
            InjectionMethod method,
            string targetName,
            DependencyResolver resolve,
            Action<string> onError,
            out object[] arguments)
        {
            arguments = method.Parameters.Length == 0 ? Array.Empty<object>() : new object[method.Parameters.Length];

            for (int i = 0; i < method.Parameters.Length; i++)
            {
                InjectionParameter parameter = method.Parameters[i];

                if (resolve(parameter.Type, out object value))
                {
                    arguments[i] = value;
                    continue;
                }

                if (parameter.Optional)
                {
                    arguments[i] = parameter.FallbackValue;
                    continue;
                }

                onError?.Invoke($"Cannot inject '{parameter.Type.Name}' into '{targetName}.{method.Name}({parameter.Name})' — nothing registered. Method not called.");
                arguments = null;
                return false;
            }

            return true;
        }
    }
}
