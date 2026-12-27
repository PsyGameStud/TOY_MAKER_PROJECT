using System;

namespace Core.DI.Dependency
{
    /// <summary>
    /// Помечает точку внедрения зависимости из Container.
    /// Работает на любом классе — наследовать что-либо специальное не нужно.
    ///
    /// Применяется к:
    /// <list type="bullet">
    /// <item>полям (в том числе приватным и объявленным в базовом классе);</item>
    /// <item>свойствам (нужен сеттер, приватный подходит);</item>
    /// <item>методам — вызывается после заполнения полей и свойств,
    /// все параметры метода разрешаются из контейнера (аналог Construct в Zenject);</item>
    /// <item>отдельным параметрам [Inject]-метода — чтобы пометить конкретный аргумент необязательным.</item>
    /// </list>
    ///
    /// Порядок: базовый класс → производный, внутри типа: поля и свойства → методы.
    /// </summary>
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property | AttributeTargets.Method | AttributeTargets.Parameter)]
    public sealed class InjectAttribute : Attribute
    {
        /// <summary>
        /// Если true — отсутствие зависимости в контейнере не считается ошибкой:
        /// поле остаётся пустым, метод всё равно вызывается (пропущенный аргумент — null / default).
        /// </summary>
        public bool Optional { get; set; }
    }
}
