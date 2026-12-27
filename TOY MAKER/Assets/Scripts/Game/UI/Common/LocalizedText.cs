using Core.DI.Dependency;
using Core.Services.Localization;
using TMPro;
using UnityEngine;

namespace Game.UI.Common
{
    /// <summary>Подпись, текст которой берётся из таблицы и меняется вместе с языком.</summary>
    [RequireComponent(typeof(TMP_Text))]
    public class LocalizedText : MonoBehaviour
    {
        [SerializeField] private string _key;

        [Inject] private LocalizationService _localization;

        private TMP_Text _text;

        public string Key
        {
            get => _key;
            set
            {
                _key = value;
                Refresh();
            }
        }

        private void OnEnable()
        {
            if (_localization != null)
                _localization.Changed += Refresh;
            Refresh();
        }

        private void OnDisable()
        {
            if (_localization != null)
                _localization.Changed -= Refresh;
        }

        private void Refresh()
        {
            if (_localization == null || string.IsNullOrEmpty(_key))
                return;
            if (_text == null)
                _text = GetComponent<TMP_Text>();
            _text.text = _localization.Get(_key);
        }
    }
}
