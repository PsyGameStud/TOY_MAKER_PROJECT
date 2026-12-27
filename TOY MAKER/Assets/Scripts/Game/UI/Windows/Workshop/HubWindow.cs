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
    public sealed class HubArgs
    {
        /// <summary>null — за дверью никого.</summary>
        public ClientDefinition Client;
        public Action Receive;
        /// <summary>Позвать другого; null — больше никого нет.</summary>
        public Action CallNext;
        public Action SewForSelf;
        public Action OpenShop;
        public Action OpenShelf;
        public Action OpenMenu;
    }

    /// <summary>Мастерская между заказами: кто пришёл и чем заняться.</summary>
    public class HubWindow : Window<HubArgs>
    {
        [SerializeField] private Button _clientButton;
        [SerializeField] private Image _clientPortrait;
        [SerializeField] private TMP_Text _clientName;
        [SerializeField] private Button _nextClientButton;
        [SerializeField] private GameObject _nobody;
        [SerializeField] private Button _sewButton;
        [SerializeField] private Button _shopButton;
        [SerializeField] private Button _shelfButton;
        [SerializeField] private Button _menuButton;

        [Inject] private LocalizationService _localization;

        public override void Setup()
        {
            _clientButton.onClick.AddListener(() => Args.Receive());
            _nextClientButton.onClick.AddListener(() => Args.CallNext?.Invoke());
            _sewButton.onClick.AddListener(() => Args.SewForSelf());
            _shopButton.onClick.AddListener(() => Args.OpenShop());
            _shelfButton.onClick.AddListener(() => Args.OpenShelf());
            _menuButton.onClick.AddListener(() => Args.OpenMenu());
            _localization.Changed += Refresh;
        }

        protected override void OnDestroy()
        {
            if (_localization != null)
                _localization.Changed -= Refresh;
            base.OnDestroy();
        }

        protected override void Bind(HubArgs args) => Refresh();

        private void Refresh()
        {
            ClientDefinition client = Args?.Client;
            _clientButton.gameObject.SetActive(client != null);
            _nobody.SetActive(client == null);
            _nextClientButton.gameObject.SetActive(Args?.CallNext != null);
            if (client == null)
                return;
            _clientPortrait.sprite = client.GetPortrait(Mood.Neutral);
            _clientName.text = _localization.Get(client.NameKey);
        }
    }
}
