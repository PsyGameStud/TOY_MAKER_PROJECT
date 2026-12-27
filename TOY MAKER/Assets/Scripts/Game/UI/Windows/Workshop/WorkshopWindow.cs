using System;
using System.Collections.Generic;
using Core.DI.Dependency;
using Core.Services.Audio;
using Core.Services.Configurations.Audio;
using Core.Services.Localization;
using Core.UI.Windows.Base;
using Game.Clients;
using Game.Workshop;
using Game.Workshop.Stages;
using TMPro;
using Toys.Model;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI.Windows.Workshop
{
    public readonly struct WorkshopArgs
    {
        public readonly WorkshopFlow Flow;
        public readonly Action OpenMenu;

        public WorkshopArgs(WorkshopFlow flow, Action openMenu)
        {
            Flow = flow;
            OpenMenu = openMenu;
        }
    }

    /// <summary>Интерфейс стола: этапы, заказ, подсказка, выбор материалов, «Распороть» и «Готово».</summary>
    public class WorkshopWindow : Window<WorkshopArgs>
    {
        [Header("Stages")]
        [SerializeField] private Transform _stagesRoot;
        [SerializeField] private TabButton _stagePrefab;
        [SerializeField] private Image _progress;

        [Header("Hint")]
        [SerializeField] private TMP_Text _hint;

        [Header("Supplies")]
        [SerializeField] private GameObject _choicesPanel;
        [SerializeField] private Transform _choicesRoot;
        [SerializeField] private ChoiceButton _choicePrefab;
        [SerializeField] private Transform _tabsRoot;
        [SerializeField] private TabButton _tabPrefab;

        [Header("Order")]
        [SerializeField] private GameObject _orderPanel;
        [SerializeField] private TMP_Text _order;

        [Header("Buttons")]
        [SerializeField] private Button _unpickButton;
        [SerializeField] private Button _finishButton;
        [SerializeField] private Button _menuButton;

        [Inject] private LocalizationService _localization;
        [Inject] private AudioService _audio;

        private readonly List<TabButton> _stages = new();
        private readonly List<TabButton> _tabs = new();
        private readonly List<ChoiceButton> _choices = new();
        private WorkshopFlow _flow;
        private CraftStage _stage;

        public override void Setup()
        {
            _unpickButton.onClick.AddListener(() => _stage?.Unpick());
            _finishButton.onClick.AddListener(() =>
            {
                _audio.PlaySfx(SfxId.UI_Click);
                _stage?.Finish();
            });
            _menuButton.onClick.AddListener(() => Args.OpenMenu?.Invoke());
            _localization.Changed += Refresh;
        }

        protected override void OnDestroy()
        {
            if (_localization != null)
                _localization.Changed -= Refresh;
            Unbind();
            base.OnDestroy();
        }

        protected override void Bind(WorkshopArgs args)
        {
            Unbind();
            _flow = args.Flow;
            _flow.StageChanged += OnStageChanged;
            OnStageChanged();
        }

        private void Unbind()
        {
            if (_flow != null)
                _flow.StageChanged -= OnStageChanged;
            if (_stage != null)
                _stage.Changed -= Refresh;
            _flow = null;
            _stage = null;
        }

        private void OnStageChanged()
        {
            if (_stage != null)
                _stage.Changed -= Refresh;
            _stage = _flow.Stage;
            if (_stage != null)
                _stage.Changed += Refresh;
            Refresh();
        }

        private void Update()
        {
            if (_stage != null)
                _progress.fillAmount = Mathf.Lerp(_progress.fillAmount, _stage.Progress, 1f - Mathf.Exp(-8f * Time.deltaTime));
        }

        private void Refresh()
        {
            if (_stage == null)
                return;

            _hint.text = string.IsNullOrEmpty(_stage.Hint) ? string.Empty : _localization.Get(_stage.Hint);
            _unpickButton.gameObject.SetActive(_stage.CanUnpick);
            CraftSession session = _flow.Session;
            _orderPanel.SetActive(session.Order is { Conditions: { Count: > 0 } });
            if (_orderPanel.activeSelf)
                _order.text = OrderText.List(session.Order, _localization, session.State, session.Blueprint);
            _finishButton.gameObject.SetActive(_stage.CanFinish);

            Fill(_stages, _flow.Stages.Count, _stagePrefab, _stagesRoot, null);
            for (int i = 0; i < _flow.Stages.Count; i++)
                _stages[i].Show(_localization.Get("stage." + _flow.Stages[i].Id), i == _flow.StageIndex);

            Fill(_tabs, _stage.Tabs.Count, _tabPrefab, _tabsRoot, SelectTab);
            for (int i = 0; i < _stage.Tabs.Count; i++)
                _tabs[i].Show(_localization.Get(_stage.Tabs[i]), i == _stage.Tab);

            IReadOnlyList<SupplyDefinition> choices = _stage.Choices;
            _choicesPanel.SetActive(choices.Count > 0 || _stage.Tabs.Count > 0);
            while (_choices.Count < choices.Count)
            {
                int index = _choices.Count;
                ChoiceButton button = Instantiate(_choicePrefab, _choicesRoot);
                button.Clicked += () => Choose(index);
                _choices.Add(button);
            }

            for (int i = 0; i < _choices.Count; i++)
            {
                _choices[i].gameObject.SetActive(i < choices.Count);
                if (i < choices.Count)
                    _choices[i].Show(choices[i], _localization.Get(choices[i].NameKey), choices[i] == _stage.Choice);
            }
        }

        private void Choose(int index)
        {
            _audio.PlaySfx(SfxId.UI_Select);
            _stage.Choose(_stage.Choices[index]);
        }

        private void SelectTab(int index)
        {
            _audio.PlaySfx(SfxId.UI_Click);
            _stage.SelectTab(index);
        }

        private static void Fill(List<TabButton> buttons, int count, TabButton prefab, Transform root, Action<int> clicked)
        {
            while (buttons.Count < count)
            {
                int index = buttons.Count;
                TabButton button = Instantiate(prefab, root);
                if (clicked != null)
                    button.Clicked += () => clicked(index);
                buttons.Add(button);
            }

            for (int i = 0; i < buttons.Count; i++)
                buttons[i].gameObject.SetActive(i < count);
        }
    }
}
