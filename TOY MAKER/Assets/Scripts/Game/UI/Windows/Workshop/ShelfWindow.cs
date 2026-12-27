using System;
using Core.DI.Dependency;
using Core.Services.Localization;
using Core.Services.Windows;
using Core.UI.Windows.Base;
using Cysharp.Threading.Tasks;
using Game.Progress;
using Game.UI.Windows.Common;
using Game.Workshop;
using Game.Workshop.Room;
using TMPro;
using Toys.Model;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI.Windows.Workshop
{
    public readonly struct ShelfArgs
    {
        public readonly ToyShelf Shelf;
        public readonly Camera Camera;
        public readonly Action Closed;

        public ShelfArgs(ToyShelf shelf, Camera camera, Action closed)
        {
            Shelf = shelf;
            Camera = camera;
            Closed = closed;
        }
    }

    /// <summary>Полка вблизи: разглядеть игрушку или убрать её.</summary>
    public class ShelfWindow : Window<ShelfArgs>
    {
        [SerializeField] private TMP_Text _hint;
        [SerializeField] private Button _removeButton;
        [SerializeField] private Button _closeButton;

        [Inject] private GameProgress _progress;
        [Inject] private WorkshopCatalog _catalog;
        [Inject] private LocalizationService _localization;
        [Inject] private WindowService _windows;

        private readonly MousePointer _pointer = new();
        private ToyState _selected;

        public override void Setup()
        {
            _removeButton.onClick.AddListener(() => _windows.Show<ConfirmWindow, ConfirmArgs>(new ConfirmArgs("shelf.remove_question", Remove)).Forget());
            _closeButton.onClick.AddListener(CloseWindow);
            OnClosedWindow += () => Args.Closed?.Invoke();
        }

        protected override void Bind(ShelfArgs args) => Select(null);

        private void Update()
        {
            PointerState pointer = _pointer.Read();
            if (pointer.Down && !_windows.IsOpened<ConfirmWindow>())
                Select(Args.Shelf.Raycast(Args.Camera.ScreenPointToRay(pointer.Position), out ToyState toy) ? toy : null);
        }

        public void Select(ToyState toy)
        {
            _selected = toy;
            _removeButton.gameObject.SetActive(toy != null);
            ToyBlueprint blueprint = toy != null ? _catalog.GetBlueprint(toy.Blueprint) : null;
            _hint.text = blueprint != null
                ? $"{_localization.Get(blueprint.NameKey)}. {_localization.Get(ResultWindow.CommentKey(toy.Quality))}"
                : _localization.Get(_progress.Data.Shelf.Count == 0 ? "shelf.empty" : "shelf.hint");
        }

        private void Remove()
        {
            _progress.RemoveFromShelf(_selected);
            Args.Shelf.Refresh().Forget();
            Select(null);
        }
    }
}
