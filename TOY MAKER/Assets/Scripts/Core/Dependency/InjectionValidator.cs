using System;
using System.Collections.Generic;

namespace Core.DI.Dependency
{
    /// <summary>
    /// Проверка разметки без выполнения инъекции: какие обязательные [Inject]-точки типа
    /// не смогут получить значение. Используется валидатором в редакторе.
    /// </summary>
    public static class InjectionValidator
    {
        /// <summary>Есть ли у типа хоть одна [Inject]-точка.</summary>
        public static bool HasInjectionPoints(Type type) => !InjectionProfile.Get(type).IsEmpty;

        /// <summary>Описания обязательных точек, для которых canResolve вернул false.</summary>
        public static List<string> FindMissing(Type type, Func<Type, bool> canResolve)
        {
            var missing = new List<string>();
            InjectionProfile profile = InjectionProfile.Get(type);

            foreach (InjectionMember member in profile.Members)
            {
                if (!member.Optional && !canResolve(member.ValueType))
                    missing.Add($"{type.Name}.{member.Name} needs '{member.ValueType.Name}'");
            }

            foreach (InjectionMethod method in profile.Methods)
            foreach (InjectionParameter parameter in method.Parameters)
            {
                if (!parameter.Optional && !canResolve(parameter.Type))
                    missing.Add($"{type.Name}.{method.Name}({parameter.Name}) needs '{parameter.Type.Name}'");
            }

            return missing;
        }
    }
}
