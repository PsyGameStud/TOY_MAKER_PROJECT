using System;
using Core.DI.Dependency;

namespace Core.Services.Windows
{
    /// <summary>
    /// Источник нажатий «назад» (Esc, Back на геймпаде), по которым WindowService закрывает верхнее окно.
    /// Интерфейс принадлежит окнам, а реализует его сервис ввода — так окна не зависят от системы ввода.
    /// </summary>
    public interface IBackButtonSource : IDependency
    {
        event Action BackPressed;
    }
}
