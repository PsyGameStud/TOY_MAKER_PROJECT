using System;
using Core.DI.Dependency;
using Core.Services.Localization;
using Core.UI.Windows.Base;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI.Windows.Common
{
    public readonly struct ConfirmArgs
    {
        public readonly string Text;
        public readonly Action Confirmed;

        /// <param name="text">Ключ вопроса или сообщения.</param>
        /// <param name="confirmed">null — это сообщение, хватит одной кнопки.</param>
        public ConfirmArgs(string text, Action confirmed = null)
        {
            Text = text;
            Confirmed = confirmed;
        }
    }

    /// <summary>Вопрос «да или нет» либо сообщение.</summary>
    public class ConfirmWindow : Window<ConfirmArgs>
    {
        [SerializeField] private TMP_Text _text;
        [SerializeField] private Button _yesButton;
        [SerializeField] private Button _noButton;

        [Inject] private LocalizationService _localization;

        public override void Setup()
        {
            _noButton.onClick.AddListener(CloseWindow);
            _yesButton.onClick.AddListener(() =>
            {
                CloseWindow();
                Args.Confirmed?.Invoke();
            });
        }

        protected override void Bind(ConfirmArgs args)
        {
            _text.text = _localization.Get(args.Text);
            _noButton.gameObject.SetActive(args.Confirmed != null);
        }
    }
}
