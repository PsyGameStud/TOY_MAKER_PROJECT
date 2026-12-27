using System;
using System.Collections.Generic;

namespace Core.DI.Dependency
{
    /// <summary>
    /// Обязательная [Inject]-зависимость не нашлась. Бросается в редакторе и dev-билде
    /// (см. DependencyScope.FailFast) — чтобы ошибка всплыла там, где её причина, а не NRE через десять кадров.
    /// </summary>
    public sealed class InjectionException : Exception
    {
        public Type TargetType { get; }
        public IReadOnlyList<string> Problems { get; }

        public InjectionException(Type targetType, IReadOnlyList<string> problems)
            : base($"Injection into '{targetType?.Name}' failed:\n - {string.Join("\n - ", problems)}")
        {
            TargetType = targetType;
            Problems = problems;
        }
    }
}
