using System;
using TMPro;
using Toys.Model;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI.Windows.Shop
{
    /// <summary>Карточка товара: картинка или цвет, название и цена.</summary>
    public class GoodsCard : MonoBehaviour
    {
        [SerializeField] private Button _button;
        [SerializeField] private Image _swatch;
        [SerializeField] private Image _icon;
        [SerializeField] private TMP_Text _name;
        [SerializeField] private TMP_Text _price;
        [SerializeField] private CanvasGroup _group;

        public event Action Clicked;

        private void Awake() => _button.onClick.AddListener(() => Clicked?.Invoke());

        /// <param name="price">Готовая подпись внизу.</param>
        public void Show(IGoods goods, string title, string price, Color priceColor, bool faded)
        {
            _swatch.color = goods.Icon != null ? new Color(1f, 0.96f, 0.88f) : goods.Swatch;
            _icon.sprite = goods.Icon;
            _icon.enabled = goods.Icon != null;
            _name.text = title;
            _price.text = price;
            _price.color = priceColor;
            _group.alpha = faded ? 0.55f : 1f;
        }
    }
}
