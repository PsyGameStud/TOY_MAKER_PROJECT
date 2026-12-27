namespace Core.DI.Scopes
{
    /// <summary>Фаза жизни scope. Видна снаружи, чтобы не гадать по счётчикам, готовы ли сервисы.</summary>
    public enum ScopeState
    {
        /// <summary>Есть зарегистрированные, но ещё не проинициализированные сервисы.</summary>
        Registering,

        /// <summary>Идёт инъекция и Initialize / PostInitialize.</summary>
        Initializing,

        /// <summary>Все сервисы готовы.</summary>
        Ready,

        /// <summary>Инициализация завершилась, но часть сервисов упала (см. DescribeFailed).</summary>
        Failed,

        /// <summary>Scope освобождён, пользоваться им нельзя.</summary>
        Disposed
    }
}
