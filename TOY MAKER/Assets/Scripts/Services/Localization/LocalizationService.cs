using System;
using System.Collections.Generic;
using Core.DI.Dependency;
using Core.Services.Configurations.Localization;
using UnityEngine;

namespace Core.Services.Localization
{
    /// <summary>
    /// Тексты игры по ключу. Язык при первом запуске — системный, если он есть в таблице, иначе английский;
    /// выбор игрока запоминается.
    /// </summary>
    public sealed class LocalizationService : IDependency, IInitializable
    {
        private const string FALLBACK = "en";
        private const string PREFS_KEY = "language";

        [Inject] private LocalizationConfig _config;

        private LocalizationTable _table;

        public event Action Changed;

        public string Language { get; private set; } = FALLBACK;
        public IReadOnlyList<string> Languages => _table.Languages;

        public void Initialize()
        {
            _table = LocalizationTable.Parse(_config.Table.text);
            string system = Application.systemLanguage == SystemLanguage.Russian ? "ru" : FALLBACK;
            string saved = PlayerPrefs.GetString(PREFS_KEY, system);
            Language = _table.HasLanguage(saved) ? saved : FALLBACK;
        }

        public void SetLanguage(string language)
        {
            if (language == Language || !_table.HasLanguage(language))
                return;

            Language = language;
            PlayerPrefs.SetString(PREFS_KEY, language);
            Changed?.Invoke();
        }

        /// <summary>Текст по ключу. Нет перевода — английский, нет ключа — сам ключ: пропажу видно на экране.</summary>
        public string Get(string key) => _table.Get(key, Language) ?? _table.Get(key, FALLBACK) ?? key;

        public string Get(string key, params object[] args) => string.Format(Get(key), args);

        public bool Has(string key) => _table.Get(key, FALLBACK) != null;
    }
}
