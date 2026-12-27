using Core.DI;
using UnityEngine;

namespace Core.Services.Configurations.Localization
{
    [CreateAssetMenu(menuName = "Create Config / Localization Config", fileName = "LocalizationConfig")]
    public class LocalizationConfig : Config
    {
        [Tooltip("Таблица с табуляцией: первая строка — key и коды языков, дальше по строке на текст. \\n — перенос.")]
        [SerializeField] private TextAsset _table;

        public TextAsset Table => _table;
    }
}
