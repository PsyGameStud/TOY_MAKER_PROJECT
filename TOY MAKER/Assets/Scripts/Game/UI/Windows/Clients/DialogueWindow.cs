using System.Collections.Generic;
using Core.DI.Dependency;
using Core.Services.Audio;
using Core.Services.Configurations.Audio;
using Core.Services.Localization;
using Core.UI.Windows.Base;
using Cysharp.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI.Windows.Clients
{
    public sealed class DialogueArgs
    {
        public string Name;
        public Sprite Portrait;
        /// <summary>Реплика; «|» делит её на страницы.</summary>
        public string Text;
        /// <summary>Ответы на последней странице; пусто — кнопка «Дальше».</summary>
        public List<string> Options;
        /// <summary>Карточка заказа; null — не показывать.</summary>
        public string Order;
        public string Wish;
        public string Toy;
        public string Missing;
        public int Pay;

        /// <summary>Номер выбранного ответа.</summary>
        public readonly UniTaskCompletionSource<int> Answer = new();
    }

    /// <summary>Разговор: портрет, реплика по буквам, ответы и карточка заказа.</summary>
    public class DialogueWindow : Window<DialogueArgs>
    {
        private const float LETTERS_PER_SECOND = 70f;

        [SerializeField] private Image _portrait;
        [SerializeField] private TMP_Text _name;
        [SerializeField] private TMP_Text _text;
        [SerializeField] private Button _nextButton;
        [SerializeField] private Button[] _options;

        [Header("Order")]
        [SerializeField] private GameObject _orderCard;
        [SerializeField] private TMP_Text _toy;
        [SerializeField] private TMP_Text _order;
        [SerializeField] private TMP_Text _wish;
        [SerializeField] private TMP_Text _pay;
        [SerializeField] private TMP_Text _missing;

        [Inject] private LocalizationService _localization;
        [Inject] private AudioService _audio;

        private string[] _pages;
        private int _page;
        private float _shown;

        private bool IsLastPage => _page >= _pages.Length - 1;
        private bool IsTyping => _text.maxVisibleCharacters < _text.textInfo.characterCount;

        public override void Setup()
        {
            _nextButton.onClick.AddListener(Next);
            for (int i = 0; i < _options.Length; i++)
            {
                int index = i;
                _options[i].onClick.AddListener(() => Answer(index));
            }
        }

        protected override void Bind(DialogueArgs args)
        {
            _name.text = args.Name;
            _portrait.sprite = args.Portrait;
            _pages = args.Text.Split('|');

            _orderCard.SetActive(args.Order != null);
            if (args.Order != null)
            {
                _toy.text = args.Toy;
                _order.text = args.Order;
                _wish.text = args.Wish;
                _pay.text = _localization.Get("order.pay", args.Pay);
                _missing.gameObject.SetActive(args.Missing.Length > 0);
                _missing.text = _localization.Get("order.missing", args.Missing);
            }

            ShowPage(0);
        }

        private void ShowPage(int page)
        {
            _page = page;
            _shown = 0f;
            _text.text = _pages[page].Trim();
            _text.maxVisibleCharacters = 0;
            _text.ForceMeshUpdate();

            bool answers = IsLastPage && Args.Options.Count > 0;
            _nextButton.gameObject.SetActive(!answers);
            for (int i = 0; i < _options.Length; i++)
            {
                bool used = answers && i < Args.Options.Count;
                _options[i].gameObject.SetActive(used);
                if (used)
                    _options[i].GetComponentInChildren<TMP_Text>().text = Args.Options[i];
            }
        }

        private void Update()
        {
            if (_pages == null || !IsTyping)
                return;
            _shown += Time.deltaTime * LETTERS_PER_SECOND;
            _text.maxVisibleCharacters = Mathf.FloorToInt(_shown);
        }

        // Первое нажатие дописывает реплику, второе — листает.
        private void Next()
        {
            if (IsTyping)
            {
                _text.maxVisibleCharacters = int.MaxValue;
                return;
            }

            if (IsLastPage)
            {
                Answer(0);
                return;
            }

            _audio.PlaySfx(SfxId.UI_Click);
            ShowPage(_page + 1);
        }

        private void Answer(int index)
        {
            _audio.PlaySfx(SfxId.UI_Click);
            Args.Answer.TrySetResult(index);
        }

        protected override void OnDestroy()
        {
            // Сцену закрыли посреди разговора: сценарий, который ждёт ответа, должен прерваться.
            Args?.Answer.TrySetCanceled();
            base.OnDestroy();
        }
    }
}
