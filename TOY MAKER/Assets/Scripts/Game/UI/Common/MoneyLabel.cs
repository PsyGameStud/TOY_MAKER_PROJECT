using Core.DI.Dependency;
using Game.Progress;
using TMPro;
using UnityEngine;

namespace Game.UI.Common
{
    /// <summary>Сколько у игрока денег. Сумма набегает, а не прыгает.</summary>
    [RequireComponent(typeof(TMP_Text))]
    public class MoneyLabel : MonoBehaviour
    {
        [Inject] private GameProgress _progress;

        private TMP_Text _text;
        private float _shown;
        private int _written = -1;

        private void OnEnable()
        {
            _text = GetComponent<TMP_Text>();
            _written = -1;
            if (_progress != null)
                _shown = _progress.Money;
        }

        private void Update()
        {
            if (_progress == null)
                return;

            _shown = Mathf.MoveTowards(_shown, _progress.Money, Mathf.Max(30f, Mathf.Abs(_progress.Money - _shown) * 5f) * Time.unscaledDeltaTime);
            int value = Mathf.RoundToInt(_shown);
            if (value == _written)
                return;
            _written = value;
            _text.text = value.ToString();
        }
    }
}
