using System;
using System.Collections.Generic;

namespace Core.Services.Localization
{
    /// <summary>Разобранная таблица текстов: ключ → перевод на каждый язык.</summary>
    public sealed class LocalizationTable
    {
        private readonly List<string> _languages = new();
        private readonly Dictionary<string, string[]> _rows = new();

        public IReadOnlyList<string> Languages => _languages;
        public IEnumerable<string> Keys => _rows.Keys;

        public static LocalizationTable Parse(string text)
        {
            var table = new LocalizationTable();
            string[] lines = text.TrimStart('\uFEFF').Split('\n');
            string[] header = lines[0].TrimEnd('\r').Split('\t');
            for (int i = 1; i < header.Length; i++)
                table._languages.Add(header[i].Trim());

            for (int n = 1; n < lines.Length; n++)
            {
                string line = lines[n].TrimEnd('\r');
                if (line.Length == 0 || line[0] == '#')
                    continue;

                string[] cells = line.Split('\t');
                var values = new string[table._languages.Count];
                for (int i = 0; i < values.Length && i + 1 < cells.Length; i++)
                    values[i] = cells[i + 1].Length > 0 ? cells[i + 1].Replace("\\n", "\n") : null;

                if (!table._rows.TryAdd(cells[0], values))
                    throw new FormatException($"[Localization] Key '{cells[0]}' is repeated on line {n + 1}.");
            }

            return table;
        }

        public bool HasLanguage(string language) => _languages.Contains(language);

        /// <summary>null — нет ключа или перевода.</summary>
        public string Get(string key, string language)
        {
            int index = _languages.IndexOf(language);
            return index >= 0 && key != null && _rows.TryGetValue(key, out string[] values) ? values[index] : null;
        }
    }
}
