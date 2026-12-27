using System;
using System.Collections.Generic;
using Core.DI.Dependency;
using Core.Services.Audio;
using Core.Services.Configurations.Audio;
using Core.Services.Localization;
using Core.UI.Windows.Base;
using Game.Progress;
using Game.UI.Windows.Workshop;
using Game.Workshop;
using TMPro;
using Toys.Model;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI.Windows.Shop
{
    public readonly struct ShopArgs
    {
        /// <summary>null — это магазин; иначе выбираем одну из своих выкроек.</summary>
        public readonly Action<IGoods> Picked;
        public readonly Action Closed;

        private ShopArgs(Action<IGoods> picked, Action closed)
        {
            Picked = picked;
            Closed = closed;
        }

        public static ShopArgs Shop(Action closed) => new(null, closed);
        public static ShopArgs Pick(Action<IGoods> picked, Action cancelled) => new(picked, cancelled);
    }

    /// <summary>Магазин по разделам; в режиме выбора показывает только свои выкройки.</summary>
    public class ShopWindow : Window<ShopArgs>
    {
        private static readonly Color Affordable = new(0.96f, 0.92f, 0.82f);
        private static readonly Color Expensive = new(0.88f, 0.45f, 0.38f);
        private static readonly Color Owned = new(0.56f, 0.8f, 0.42f);

        [SerializeField] private TMP_Text _title;
        [SerializeField] private TMP_Text _note;
        [SerializeField] private GameObject _tabsPanel;
        [SerializeField] private Transform _tabsRoot;
        [SerializeField] private TabButton _tabPrefab;
        [SerializeField] private Transform _cardsRoot;
        [SerializeField] private GoodsCard _cardPrefab;
        [SerializeField] private Button _closeButton;

        [Inject] private GameProgress _progress;
        [Inject] private WorkshopCatalog _catalog;
        [Inject] private LocalizationService _localization;
        [Inject] private AudioService _audio;

        private readonly List<TabButton> _tabs = new();
        private readonly List<GoodsCard> _cards = new();
        private readonly List<IGoods> _goods = new();
        private GoodsKind _kind;
        private IGoods _picked;

        private bool IsPicking => Args.Picked != null;

        public override void Setup()
        {
            _closeButton.onClick.AddListener(CloseWindow);
            // Закрыть можно и кнопкой «назад», поэтому итог сообщаем, когда окно закрылось.
            OnClosedWindow += () =>
            {
                if (_picked != null)
                    Args.Picked(_picked);
                else
                    Args.Closed?.Invoke();
            };

            foreach (GoodsKind kind in Enum.GetValues(typeof(GoodsKind)))
            {
                TabButton tab = Instantiate(_tabPrefab, _tabsRoot);
                tab.Clicked += () => Select(kind);
                _tabs.Add(tab);
            }
        }

        protected override void Bind(ShopArgs args)
        {
            _tabsPanel.SetActive(!IsPicking);
            _title.text = _localization.Get(IsPicking ? "shop.pick" : "shop.title");
            _kind = GoodsKind.Blueprint;
            _picked = null;
            Refresh();
        }

        public void Select(GoodsKind kind)
        {
            _audio.PlaySfx(SfxId.UI_Click);
            _kind = kind;
            Refresh();
        }

        private void Refresh()
        {
            for (int i = 0; i < _tabs.Count; i++)
                _tabs[i].Show(_localization.Get("shop." + (GoodsKind)i), i == (int)_kind);

            string note = IsPicking ? string.Empty : "shop.note." + _kind;
            _note.text = _localization.Has(note) ? _localization.Get(note) : string.Empty;

            _goods.Clear();
            foreach (IGoods goods in _catalog.GetGoods(_kind))
            {
                if (!IsPicking || _progress.Owns(goods))
                    _goods.Add(goods);
            }

            while (_cards.Count < _goods.Count)
            {
                int index = _cards.Count;
                GoodsCard card = Instantiate(_cardPrefab, _cardsRoot);
                card.Clicked += () => Click(_goods[index]);
                _cards.Add(card);
            }

            for (int i = 0; i < _cards.Count; i++)
            {
                _cards[i].gameObject.SetActive(i < _goods.Count);
                if (i < _goods.Count)
                    Show(_cards[i], _goods[i]);
            }
        }

        private void Show(GoodsCard card, IGoods goods)
        {
            string title = _localization.Get(goods.NameKey);
            if (IsPicking)
                card.Show(goods, title, string.Empty, Affordable, false);
            else if (_progress.Owns(goods))
                card.Show(goods, title, _localization.Get("shop.owned"), Owned, true);
            else
                card.Show(goods, title, goods.Price.ToString(), _progress.CanBuy(goods) ? Affordable : Expensive, false);
        }

        private void Click(IGoods goods)
        {
            if (IsPicking)
            {
                _audio.PlaySfx(SfxId.UI_Select);
                _picked = goods;
                CloseWindow();
                return;
            }

            if (_progress.Owns(goods))
                return;

            _audio.PlaySfx(_progress.TryBuy(goods) ? SfxId.UI_Coins : SfxId.UI_Error);
            Refresh();
        }
    }
}
