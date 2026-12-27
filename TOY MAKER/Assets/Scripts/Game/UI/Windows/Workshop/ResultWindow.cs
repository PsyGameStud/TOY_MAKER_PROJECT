using System;
using Core.DI.Dependency;
using Core.Services.Localization;
using Core.UI.Windows.Base;
using Game.Clients;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI.Windows.Workshop
{
    public sealed class ResultArgs
    {
        public readonly float Quality;
        public readonly int Pay;
        /// <summary>Условия заказа с отметками; пусто — игрушка для себя.</summary>
        public readonly string Details;
        public Action Closed;

        public ResultArgs(float quality, int pay = 0, string details = null)
        {
            Quality = quality;
            Pay = pay;
            Details = details;
        }
    }

    /// <summary>Игрушка готова: короткий отзыв о работе без баллов, плата и подробности заказа.</summary>
    public class ResultWindow : Window<ResultArgs>
    {
        [SerializeField] private TMP_Text _comment;
        [SerializeField] private TMP_Text _pay;
        [SerializeField] private TMP_Text _details;
        [SerializeField] private Button _closeButton;

        [Inject] private LocalizationService _localization;

        public override void Setup() => _closeButton.onClick.AddListener(() =>
        {
            CloseWindow();
            Args.Closed?.Invoke();
        });

        protected override void Bind(ResultArgs args)
        {
            _comment.text = _localization.Get(CommentKey(args.Quality));
            _pay.text = args.Pay > 0 ? _localization.Get("result.pay", args.Pay) : _localization.Get("result.shelf");
            _details.gameObject.SetActive(!string.IsNullOrEmpty(args.Details));
            _details.text = args.Details;
        }

        public static string CommentKey(float quality) =>
            quality >= OrderJudge.NEAT_QUALITY ? "result.great" : quality >= OrderJudge.ROUGH_QUALITY ? "result.good" : "result.rough";
    }
}
