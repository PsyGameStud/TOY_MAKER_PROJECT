using System;
using Core.DI.Dependency;
using Core.Services.Audio;
using Core.Services.Configurations.Audio;
using Core.Services.Localization;
using Core.Services.SceneLoader;
using Core.Services.Scenes;
using Core.Services.Windows;
using Cysharp.Threading.Tasks;
using Game.Clients;
using Game.Progress;
using Game.UI.Windows.Common;
using Game.UI.Windows.Shop;
using Game.UI.Windows.Workshop;
using Game.Workshop;
using Game.Workshop.Room;
using Toys.Model;
using Toys.View;
using UnityEngine;

namespace Game.Scenes.Workshop
{
    /// <summary>
    /// Сцена мастерской: между заказами — комната с клиентом, магазином и полкой; затем пошив и выдача игрушки.
    /// </summary>
    public class WorkshopEntryPoint : SceneEntryPoint
    {
        private const float SPIN_SPEED = 28f;

        [SerializeField] private WorkshopFlow _flow;
        [SerializeField] private ToyShelf _shelf;
        [SerializeField] private WorkshopDecor _decor;

        [Inject] private WindowService _windows;
        [Inject] private WorkshopCatalog _catalog;
        [Inject] private GameProgress _progress;
        [Inject] private LocalizationService _texts;
        [Inject] private SceneLoadService _scenes;
        [Inject] private AudioService _audio;
        [Inject] private IBackButtonSource _back;

        private ClientQueue _queue;
        private ClientTalk _talk;
        private CraftSession _session;
        private ToyView _finished;
        private SfxHandle _fire;
        private bool _isRoom;

        /// <summary>Клиент за дверью; null — заказов больше нет.</summary>
        public ClientDefinition WaitingClient => _queue?.Current;

        protected override async UniTask Enter()
        {
            _queue = new ClientQueue(_catalog.Clients, _progress);
            _talk = new ClientTalk(_windows, _texts, _progress);
            _flow.Finished += OnFinished;
            _flow.StageChanged += OnStageChanged;
            _flow.Checkpoint += _progress.Save;
            _back.BackPressed += OnBack;
            _fire = _audio.PlaySfx(SfxId.Ambient_Fire);
            _decor.Show();
            _shelf.Refresh().Forget();

            WorkRecord work = _progress.Data.Work;
            if (work.Active && _catalog.GetBlueprint(work.Toy.Blueprint) != null)
                Continue(work);
            else
                await ShowRoom();
        }

        public override UniTask Exit()
        {
            // Всё, что сделано на столе, уже лежит в сохранении — остаётся записать его на диск.
            _progress.Save();
            return UniTask.CompletedTask;
        }

        protected override void OnDestroy()
        {
            _flow.Finished -= OnFinished;
            _flow.StageChanged -= OnStageChanged;
            if (_progress != null)
                _flow.Checkpoint -= _progress.Save;
            if (_back != null)
                _back.BackPressed -= OnBack;
            if (_audio != null)
                _audio.StopSfx(_fire);
            base.OnDestroy();
        }

        private void OnApplicationQuit()
        {
            if (IsEntered)
                _progress.Save();
        }

        private void Update()
        {
            if (_finished != null)
                _finished.transform.Rotate(0f, SPIN_SPEED * Time.deltaTime, 0f, Space.Self);
        }

        // --------------------------------------------------------------------
        #region Room

        private UniTask ShowRoom()
        {
            ClearFinished();
            _isRoom = true;
            _flow.Bench.LookAtRoom();
            return _windows.Show<HubWindow, HubArgs>(new HubArgs
            {
                Client = WaitingClient,
                Receive = () => Receive().Forget(),
                CallNext = _queue.HasOther ? CallNext : null,
                SewForSelf = SewForSelf,
                OpenShop = OpenShop,
                OpenShelf = OpenShelf,
                OpenMenu = OpenMenu,
            });
        }

        private void LeaveRoom()
        {
            _isRoom = false;
            _windows.Hide<HubWindow>().Forget();
        }

        public async UniTask Receive()
        {
            ClientDefinition client = WaitingClient;
            if (client == null)
                return;

            VisitDefinition visit = _queue.GetVisit(client);
            LeaveRoom();
            _audio.PlaySfx(SfxId.UI_Door);
            if (!await _talk.TakeOrder(client, visit))
            {
                await ShowRoom();
                return;
            }

            if (visit.Blueprint == null)
            {
                PickBlueprint(blueprint => StartWork(blueprint, client), () => ShowRoom().Forget());
                return;
            }

            _progress.Grant(visit.Blueprint);
            StartWork(visit.Blueprint, client);
        }

        // Этот подождёт, пусть зайдёт следующий.
        private void CallNext()
        {
            _queue.Postpone(WaitingClient);
            _audio.PlaySfx(SfxId.UI_Door);
            ShowRoom().Forget();
        }

        private void SewForSelf()
        {
            if (_progress.IsShelfFull)
            {
                Tell("shelf.full");
                return;
            }

            LeaveRoom();
            PickBlueprint(blueprint => StartWork(blueprint, null), () => ShowRoom().Forget());
        }

        private void PickBlueprint(Action<ToyBlueprint> picked, Action cancelled) =>
            _windows.Show<ShopWindow, ShopArgs>(ShopArgs.Pick(goods => picked((ToyBlueprint)goods), cancelled)).Forget();

        private void OpenShop()
        {
            LeaveRoom();
            _windows.Show<ShopWindow, ShopArgs>(ShopArgs.Shop(() => ShowRoom().Forget())).Forget();
        }

        private void OpenShelf()
        {
            LeaveRoom();
            _flow.Bench.LookAtShelf();
            _windows.Show<ShelfWindow, ShelfArgs>(new ShelfArgs(_shelf, _flow.Bench.Camera, () =>
            {
                _shelf.LookAway();
                ShowRoom().Forget();
            })).Forget();
        }

        private void Tell(string text) => _windows.Show<ConfirmWindow, ConfirmArgs>(new ConfirmArgs(text)).Forget();

        #endregion

        // --------------------------------------------------------------------
        #region Work

        /// <param name="client">null — для себя.</param>
        public void StartWork(ToyBlueprint blueprint, ClientDefinition client)
        {
            _isRoom = false;
            ClearFinished();
            _shelf.LookAway();
            _session = CreateSession(blueprint, client, null);
            _progress.StartWork(client != null ? client.Id : null, _session.State);
            _flow.Begin(_session);
            ShowBench();
        }

        private void Continue(WorkRecord work)
        {
            ClientDefinition client = FindClient(work.Client);
            _session = CreateSession(_catalog.GetBlueprint(work.Toy.Blueprint), client, work.Toy);
            if (work.Stage >= WorkshopFlow.STAGE_COUNT)
            {
                HandOver(client).Forget();
                return;
            }

            _flow.Begin(_session, work.Stage);
            ShowBench();
        }

        private CraftSession CreateSession(ToyBlueprint blueprint, ClientDefinition client, ToyState state) =>
            new(blueprint, _catalog, _progress.Owns, state) { Order = client != null ? _queue.GetVisit(client) : null };

        private void ShowBench() =>
            _windows.Show<WorkshopWindow, WorkshopArgs>(new WorkshopArgs(_flow, OpenMenu)).Forget();

        private ClientDefinition FindClient(string id)
        {
            foreach (ClientDefinition client in _catalog.Clients)
            {
                if (client.Id == id)
                    return client;
            }

            return null;
        }

        private void OnStageChanged()
        {
            if (_flow.Session == _session)
                _progress.SaveStage(_flow.StageIndex);
        }

        private void OnFinished(CraftSession session)
        {
            if (session != _session)
                return;

            _progress.SaveStage(WorkshopFlow.STAGE_COUNT);
            _windows.Hide<WorkshopWindow>().Forget();
            HandOver(FindClient(_progress.Data.Work.Client)).Forget();
        }

        private async UniTask HandOver(ClientDefinition client)
        {
            CraftSession session = _session;
            ShowFinished(session);

            if (client == null)
            {
                _progress.PutOnShelf();
                ShowResult(new ResultArgs(session.State.Quality));
                return;
            }

            VisitDefinition visit = _queue.GetVisit(client);
            OrderVerdict verdict = OrderJudge.Judge(visit, session.State, session.Blueprint);
            int choice = await _talk.HandOver(client, visit, verdict);

            // Последняя игрушка остаётся у мастера.
            if (client.IsFinale)
                _progress.PutOnShelf();
            _progress.CompleteVisit(client.Id, choice, verdict.Pay);
            if (verdict.Pay > 0)
                _audio.PlaySfx(SfxId.UI_Coins);
            ShowResult(new ResultArgs(verdict.Quality, verdict.Pay, OrderText.List(visit, _texts, session.State, session.Blueprint)));
        }

        private void ShowResult(ResultArgs args)
        {
            args.Closed = () =>
            {
                _shelf.Refresh().Forget();
                ShowRoom().Forget();
            };
            _windows.Show<ResultWindow, ResultArgs>(args).Forget();
        }

        private void ShowFinished(CraftSession session)
        {
            ClearFinished();
            _finished = ToyView.Create(_flow.Bench.Table, session.Blueprint, session.State, _catalog);
            _finished.transform.localPosition = new Vector3(0f, session.Blueprint.GroundOffset, 0f);
            _finished.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            _flow.Bench.LookAtFinished();
        }

        private void ClearFinished()
        {
            if (_finished != null)
                Destroy(_finished.gameObject);
            _finished = null;
        }

        #endregion

        // --------------------------------------------------------------------
        #region Menu

        private void OnBack()
        {
            if ((_isRoom || _flow.Stage != null) && !_flow.IsPaused && !_windows.IsOpened<ConfirmWindow>() && !_scenes.IsLoading)
                OpenMenu();
        }

        private void OpenMenu()
        {
            _flow.IsPaused = true;
            _windows.Show<PauseWindow, PauseArgs>(new PauseArgs(
                () => _flow.IsPaused = false,
                () => _scenes.LoadScene(SceneName.MainMenu).Forget())).Forget();
        }

        #endregion
    }
}
