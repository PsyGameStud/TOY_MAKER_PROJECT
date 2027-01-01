using System;
using System.Collections;
using System.Linq;
using Core.DI;
using Core.Services.SceneLoader;
using Core.Services.Windows;
using Core.UI.Windows.Base;
using Cysharp.Threading.Tasks;
using Game.Clients;
using Game.Progress;
using Game.Scenes.Workshop;
using Game.UI.Windows.Clients;
using Game.UI.Windows.Common;
using Game.UI.Windows.Shop;
using Game.UI.Windows.Workshop;
using Game.Workshop;
using Game.Workshop.Stages;
using NUnit.Framework;
using Toys.Model;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Core.Tests
{
    /// <summary>Игра вокруг пошива: клиенты, деньги, магазин, полка и финал. Сам пошив проверяет <see cref="WorkshopTests"/>.</summary>
    public class GameStoryTests
    {
        private WindowService _windows;
        private GameProgress _progress;
        private WorkshopCatalog _catalog;
        private WorkshopEntryPoint _workshop;
        private WorkshopFlow _flow;

        /// <summary>Вызывается в интересные моменты — для съёмки кадров вручную.</summary>
        internal static Action<WorkshopFlow, string> Observer;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f;
            Time.captureDeltaTime = 0f;
            yield return GameBoot.Await(Container.Resolve<SceneLoadService>().LoadScene(SceneName.MainMenu, false));
        }

        private IEnumerator Open(bool newGame = true)
        {
            yield return GameBoot.EnsureBooted();
            _windows = Container.Resolve<WindowService>();
            _progress = Container.Resolve<GameProgress>();
            _catalog = Container.Resolve<WorkshopCatalog>();
            if (newGame)
                _progress.StartNew();
            yield return GameBoot.Await(Container.Resolve<SceneLoadService>().LoadScene(SceneName.Workshop, false));
            _workshop = Object.FindAnyObjectByType<WorkshopEntryPoint>();
            _flow = Object.FindAnyObjectByType<WorkshopFlow>();
            Time.captureDeltaTime = 0.05f;
        }

        private IEnumerator WaitWindow<T>() where T : Window =>
            GameBoot.WaitFor(() => _windows.TryGetWindow(out T window) && window.IsOpened && !window.IsTransitioning, typeof(T).Name);

        private IEnumerator Snapshot(string name)
        {
            if (Observer == null)
                yield break;
            for (int i = 0; i < 40; i++)
                yield return null;
            Observer(_flow, name);
        }

        private void Press<T>(string button) where T : Window
        {
            Assert.That(_windows.TryGetWindow(out T window), Is.True, typeof(T).Name);
            Button found = window.GetComponentsInChildren<Button>().FirstOrDefault(item => item.name == button);
            Assert.That(found, Is.Not.Null, $"No active '{button}' in {typeof(T).Name}.");
            found.onClick.Invoke();
        }

        /// <summary>Листать реплики до выбора или до конца разговора, каждый раз отвечая answer.</summary>
        private IEnumerator Talk(int answer, string shot = null)
        {
            yield return WaitWindow<DialogueWindow>();
            _windows.TryGetWindow(out DialogueWindow window);
            int page = 0;
            for (int i = 0; i < 200 && window.IsOpened && !window.IsTransitioning; i++)
            {
                Button[] buttons = window.GetComponentsInChildren<Button>();
                Button option = buttons.FirstOrDefault(button => button.name == $"Option {answer + 1}") ?? buttons.FirstOrDefault(button => button.name == "Option 1");
                if (option != null || i == 0)
                {
                    if (shot != null)
                        yield return Snapshot($"{shot}_{page++}");
                }

                if (option != null)
                    option.onClick.Invoke();
                else
                    Press<DialogueWindow>("Next");
                yield return null;
            }

            yield return GameBoot.WaitFor(() => !window.IsOpened, "the talk to end");
        }

        // Сшить за секунду: состояние как после всех швов, по условиям заказа, и сразу отделка.
        private IEnumerator SewInstantly(bool byOrder)
        {
            CraftSession session = _flow.Session;
            ToyState state = session.State;
            Fill(state, session.Blueprint, session.Leathers[0].Id);
            if (byOrder)
                Obey(session.Order, state, session.Blueprint);

            _flow.Begin(session, WorkshopFlow.STAGE_COUNT - 1);
            yield return null;
            ((FinishStage)_flow.Stage).Finish();
            yield return null;
        }

        internal static void Fill(ToyState state, ToyBlueprint blueprint, string leather)
        {
            foreach (string pattern in blueprint.GetPatterns())
                state.GetPattern(pattern).Leather = leather;
            foreach (ToyPart part in blueprint.Parts)
            {
                PartState partState = state.GetPart(part.Id);
                partState.Seam.Offsets = new float[blueprint.GetGeometry(part).HoleCount];
                partState.Joint.Offsets = new float[string.IsNullOrEmpty(part.Parent) ? 0 : 60];
                partState.Attached = !string.IsNullOrEmpty(part.Parent);
            }
        }

        private static void Obey(VisitDefinition visit, ToyState state, ToyBlueprint blueprint)
        {
            foreach (OrderCondition condition in visit.Conditions)
            {
                switch (condition.Type)
                {
                    case OrderConditionType.Leather:
                        foreach (string pattern in blueprint.GetPatterns())
                        {
                            if (string.IsNullOrEmpty(condition.Pattern) || condition.Pattern == pattern)
                                state.GetPattern(pattern).Leather = condition.Supply.Id;
                        }

                        break;
                    case OrderConditionType.Thread:
                        state.Thread = condition.Supply.Id;
                        break;
                    case OrderConditionType.Accessory:
                        for (int i = 0; i < condition.Count; i++)
                            state.Accessories.Add(new AccessoryState { Id = condition.Supply.Id, Part = blueprint.Root.Id, Position = new Vector3(-0.3f + i * 0.3f, 0.1f, 0.55f) });
                        break;
                    case OrderConditionType.EdgeDye:
                        foreach (PartState part in state.Parts)
                            part.EdgeDye = condition.Supply.Id;
                        break;
                }
            }
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator Order_FromDoorToPay_AndSurvivesReload()
        {
            yield return Open();
            yield return WaitWindow<HubWindow>();
            yield return Snapshot("hub");
            Assert.That(_workshop.WaitingClient.Id, Is.EqualTo("agatha"));

            // «Кто ещё?» зовёт следующего, а отказ оставляет клиента у двери.
            Press<HubWindow>("Next Client");
            Assert.That(_workshop.WaitingClient.Id, Is.EqualTo("bruno"));
            yield return WaitWindow<HubWindow>();
            _workshop.Receive().Forget();
            yield return Talk(1);
            yield return WaitWindow<HubWindow>();
            Assert.That(_workshop.WaitingClient.Id, Is.EqualTo("bruno"));
            Assert.That(_progress.Data.Work.Active, Is.False);

            _workshop.Receive().Forget();
            yield return Talk(0, "talk");
            yield return WaitWindow<WorkshopWindow>();
            Assert.That(_flow.Session.Blueprint.Id, Is.EqualTo("fish"));
            Assert.That(_flow.Session.Order, Is.Not.Null);
            Assert.That(_progress.Owns(_flow.Session.Blueprint), Is.True, "The client brings the pattern.");

            yield return Snapshot("order");
            int money = _progress.Money;
            yield return SewInstantly(byOrder: true);
            yield return WaitWindow<DialogueWindow>();
            yield return Snapshot("handover");

            // Вышли посреди разговора: игрушка готова и ждёт, чтобы её отдали.
            _progress.Reload();
            yield return Open(newGame: false);
            yield return Talk(0);
            yield return WaitWindow<ResultWindow>();
            yield return Snapshot("result");
            VisitDefinition visit = _catalog.Clients.First(client => client.Id == "bruno").Visits[0];
            Assert.That(_progress.Money - money, Is.EqualTo(visit.Pay));
            Assert.That(_progress.GetClient("bruno").Visits, Is.EqualTo(1));
            Press<ResultWindow>("Close");
            yield return WaitWindow<HubWindow>();
        }

        /// <summary>Все заказы подряд до письма мастера и финала.</summary>
        [UnityTest, Timeout(170000)]
        public IEnumerator WholeStory_EndsWithLetter([Values(0, 1)] int answer)
        {
            yield return Open();
            int orders = _catalog.Clients.Sum(client => client.Visits.Count);
            for (int i = 0; i < orders; i++)
            {
                yield return WaitWindow<HubWindow>();
                ClientDefinition client = _workshop.WaitingClient;
                Assert.That(client, Is.Not.Null, $"Order {i} of {orders}.");
                Assert.That(client.IsFinale, Is.EqualTo(i == orders - 1));

                _workshop.Receive().Forget();
                yield return Talk(0, client.IsFinale ? "letter" : null);
                if (client.IsFinale)
                {
                    yield return WaitWindow<ShopWindow>();
                    yield return Snapshot("pick");
                    Press<ShopWindow>("GoodsCard(Clone)");
                }

                yield return WaitWindow<WorkshopWindow>();
                yield return SewInstantly(byOrder: i % 2 == 0);
                yield return Talk(answer);
                yield return WaitWindow<ResultWindow>();
                Press<ResultWindow>("Close");
            }

            yield return WaitWindow<HubWindow>();
            Assert.That(_workshop.WaitingClient, Is.Null);
            Assert.That(_progress.Data.Shelf, Has.Count.EqualTo(1), "The last toy stays with the master.");
            Assert.That(_catalog.Clients.Where(client => !client.IsFinale).All(client => _progress.GetClient(client.Id).Choice == answer), Is.True);
            Debug.Log($"[GameStoryTests] Earned {_progress.Money - GameProgress.START_MONEY} in {orders} orders.");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator Shop_Shelf_And_Pause()
        {
            yield return Open();
            yield return WaitWindow<HubWindow>();
            Press<HubWindow>("Shop");
            yield return WaitWindow<ShopWindow>();
            yield return Snapshot("shop");
            _windows.TryGetWindow(out ShopWindow shop);

            SupplyDefinition nose = _catalog.Accessories.First(item => item.Id == "nose");
            int price = nose.Price, money = _progress.Money;
            shop.Select(GoodsKind.Accessory);
            yield return Snapshot("shop_accessories");
            shop.GetComponentsInChildren<GoodsCard>()[_catalog.Accessories.ToList().IndexOf((AccessoryDefinition)nose)].GetComponent<Button>().onClick.Invoke();
            Assert.That(_progress.Owns(nose), Is.True);
            Assert.That(_progress.Money, Is.EqualTo(money - price));
            shop.Select(GoodsKind.Leather);
            yield return Snapshot("shop_leather");

            // Дорогое не продаётся в долг.
            LeatherDefinition violet = _catalog.Leathers.First(item => item.Id == "violet");
            Assert.That(_progress.TryBuy(violet), Is.False);

            foreach (DecorDefinition decor in _catalog.Decor)
                _progress.Grant(decor);
            for (int i = 0; i < GameProgress.SHELF_SIZE; i++)
            {
                ToyBlueprint blueprint = _catalog.Blueprints[i % _catalog.Blueprints.Count];
                var toy = new ToyState { Blueprint = blueprint.Id, Thread = _catalog.Threads[i % _catalog.Threads.Count].Id };
                Fill(toy, blueprint, _catalog.Leathers[i % _catalog.Leathers.Count].Id);
                _progress.Data.Shelf.Add(toy);
            }

            _progress.Save();
            Press<ShopWindow>("Close");
            yield return WaitWindow<HubWindow>();

            yield return Open(newGame: false);
            yield return WaitWindow<HubWindow>();
            for (int i = 0; i < 30; i++)
                yield return null;
            yield return Snapshot("hub_full");
            Assert.That(Object.FindObjectsByType<Toys.View.ToyView>().Length, Is.EqualTo(GameProgress.SHELF_SIZE));

            // Полка полна: для себя пока не шьём.
            Press<HubWindow>("Sew");
            yield return WaitWindow<ConfirmWindow>();
            Press<ConfirmWindow>("Yes");
            yield return GameBoot.WaitFor(() => !_windows.IsOpened<ConfirmWindow>(), "the message to close");

            Press<HubWindow>("Shelf");
            yield return WaitWindow<ShelfWindow>();
            _windows.TryGetWindow(out ShelfWindow shelf);
            shelf.Select(_progress.Data.Shelf[0]);
            yield return Snapshot("shelf");
            Press<ShelfWindow>("Remove");
            yield return WaitWindow<ConfirmWindow>();
            yield return Snapshot("confirm");
            Press<ConfirmWindow>("Yes");
            yield return null;
            Assert.That(_progress.Data.Shelf, Has.Count.EqualTo(GameProgress.SHELF_SIZE - 1));
            Press<ShelfWindow>("Close");
            yield return WaitWindow<HubWindow>();

            // Теперь место есть: игрушка для себя сразу попадает на полку.
            Press<HubWindow>("Sew");
            yield return WaitWindow<ShopWindow>();
            Press<ShopWindow>("GoodsCard(Clone)");
            yield return WaitWindow<WorkshopWindow>();
            Press<WorkshopWindow>("Menu");
            yield return WaitWindow<PauseWindow>();
            Assert.That(_flow.IsPaused, Is.True);
            yield return Snapshot("pause");
            Press<PauseWindow>("Settings");
            yield return WaitWindow<Game.UI.Windows.Settings.SettingsWindow>();
            yield return Snapshot("settings");
            Press<Game.UI.Windows.Settings.SettingsWindow>("Close");
            Press<PauseWindow>("Continue");
            yield return GameBoot.WaitFor(() => !_flow.IsPaused, "the pause to end");
            yield return SewInstantly(byOrder: false);
            yield return WaitWindow<ResultWindow>();
            Assert.That(_progress.Data.Shelf, Has.Count.EqualTo(GameProgress.SHELF_SIZE));
            Assert.That(_progress.Data.Work.Active, Is.False);
        }
    }
}
