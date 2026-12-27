using Core.DI.Dependency;
using Core.Services.Scenes;
using Core.Services.Windows;
using Cysharp.Threading.Tasks;
using Game.UI.Windows.Workshop;
using Game.Workshop;
using Toys.View;
using UnityEngine;

namespace Game.Scenes.Workshop
{
    /// <summary>Сцена мастерской: шьём игрушку, показываем результат, начинаем следующую.</summary>
    public class WorkshopEntryPoint : SceneEntryPoint
    {
        private const float SPIN_SPEED = 28f;

        [SerializeField] private WorkshopFlow _flow;

        [Inject] private WindowService _windows;
        [Inject] private WorkshopCatalog _catalog;

        private ToyView _finished;

        protected override async UniTask Enter()
        {
            _flow.Finished += OnFinished;
            StartToy();
            await _windows.Show<WorkshopWindow, WorkshopFlow>(_flow);
        }

        protected override void OnDestroy()
        {
            _flow.Finished -= OnFinished;
            base.OnDestroy();
        }

        private void StartToy()
        {
            if (_finished != null)
                Destroy(_finished.gameObject);
            _flow.Begin(_catalog.Blueprints[0]);
        }

        private void OnFinished(CraftSession session)
        {
            _finished = ToyView.Create(_flow.Bench.Table, session.Blueprint, session.State, _catalog);
            _finished.transform.localPosition = new Vector3(0f, session.Blueprint.GroundOffset, 0f);
            _finished.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            _flow.Bench.LookAtFigure();

            _windows.Hide<WorkshopWindow>().Forget();
            _windows.Show<ResultWindow, ResultArgs>(new ResultArgs(session.State.Quality, StartNext)).Forget();
        }

        private void StartNext()
        {
            StartToy();
            _windows.Show<WorkshopWindow, WorkshopFlow>(_flow).Forget();
        }

        private void Update()
        {
            if (_finished != null)
                _finished.transform.Rotate(0f, SPIN_SPEED * Time.deltaTime, 0f, Space.Self);
        }
    }
}
