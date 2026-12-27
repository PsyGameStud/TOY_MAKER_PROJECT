using System;
using Core.DI.Dependency;
using Core.Services.Localization;
using Core.UI.Windows.Base;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI.Windows.Workshop
{
    public readonly struct ResultArgs
    {
        public readonly float Quality;
        public readonly Action Again;

        public ResultArgs(float quality, Action again)
        {
            Quality = quality;
            Again = again;
        }
    }

    /// <summary>Игрушка готова: короткий отзыв о работе без баллов.</summary>
    public class ResultWindow : Window<ResultArgs>
    {
        [SerializeField] private TMP_Text _comment;
        [SerializeField] private Button _againButton;

        [Inject] private LocalizationService _localization;

        public override void Setup() => _againButton.onClick.AddListener(() =>
        {
            CloseWindow();
            Args.Again?.Invoke();
        });

        protected override void Bind(ResultArgs args) => _comment.text = _localization.Get(CommentKey(args.Quality));

        public static string CommentKey(float quality) =>
            quality >= 0.8f ? "result.great" : quality >= 0.55f ? "result.good" : "result.rough";
    }
}
