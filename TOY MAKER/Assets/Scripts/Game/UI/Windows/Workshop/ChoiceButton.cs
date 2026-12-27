using System;
using TMPro;
using Toys.Model;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI.Windows.Workshop
{
    /// <summary>Кнопка материала: цвет или картинка и рамка выбранного.</summary>
    public class ChoiceButton : MonoBehaviour
    {
        [SerializeField] private Button _button;
        [SerializeField] private Image _swatch;
        [SerializeField] private Image _icon;
        [SerializeField] private GameObject _selected;
        [SerializeField] private TMP_Text _label;

        public event Action Clicked;

        private void Awake() => _button.onClick.AddListener(() => Clicked?.Invoke());

        public void Show(SupplyDefinition supply, string label, bool selected)
        {
            Sprite icon = (supply as AccessoryDefinition)?.Icon;
            _swatch.color = icon != null ? new Color(1f, 0.96f, 0.88f) : supply.Swatch;
            _icon.sprite = icon;
            _icon.enabled = icon != null;
            _selected.SetActive(selected);
            _label.text = label;
        }
    }
}
