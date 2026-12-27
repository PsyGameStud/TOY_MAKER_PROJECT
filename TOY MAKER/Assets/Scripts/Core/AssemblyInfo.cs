using System.Runtime.CompilerServices;

// Injector и InjectionProfile — internal; тестам ядра (этап 5 плана) нужен доступ к ним.
[assembly: InternalsVisibleTo("Core.Tests.EditMode")]
