using System;
using System.Collections;
using System.Linq;
using Core.DI;
using Core.Services.SceneLoader;
using Core.Services.Windows;
using Game.Progress;
using Game.Scenes.Workshop;
using Game.UI.Windows.Workshop;
using Game.Workshop;
using Game.Workshop.Stages;
using NUnit.Framework;
using Toys.Model;
using Toys.View;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;
using PointerState = Game.Workshop.PointerState;

namespace Core.Tests
{
    /// <summary>Игрушка от раскроя до клейма: робот водит мышью и проходит все этапы.</summary>
    public class WorkshopTests
    {
        private const float FRAME = 1f / 60f;

        private WorkshopFlow _flow;
        private RobotPointer _robot;
        private RenderTexture _screen;

        /// <summary>Вызывается каждый кадр прохождения — для съёмки кадров вручную.</summary>
        internal static Action<WorkshopFlow> Observer;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.captureDeltaTime = 0f;
            if (_flow != null)
                _flow.Bench.Camera.targetTexture = null;
            if (_screen != null)
                Object.Destroy(_screen);
            yield return GameBoot.Await(Container.Resolve<SceneLoadService>().LoadScene(SceneName.MainMenu, false));
        }

        private IEnumerator Open(string blueprint = "monster")
        {
            yield return GameBoot.EnsureBooted();
            Container.Resolve<GameProgress>().StartNew();
            yield return LoadWorkshop();
            yield return GameBoot.WaitFor(() => Container.Resolve<WindowService>().IsOpened<HubWindow>(), "the hub");
            Object.FindAnyObjectByType<WorkshopEntryPoint>().StartWork(Container.Resolve<WorkshopCatalog>().GetBlueprint(blueprint), null);
            TakeControl();
        }

        private static IEnumerator LoadWorkshop() =>
            GameBoot.Await(Container.Resolve<SceneLoadService>().LoadScene(SceneName.Workshop, false));

        private void TakeControl()
        {
            _flow = Object.FindAnyObjectByType<WorkshopFlow>();
            if (_screen != null)
                Object.Destroy(_screen);
            // Размер экрана в batch-режиме произвольный — фиксируем.
            _screen = new RenderTexture(1600, 900, 24) { antiAliasing = 4 };
            _flow.Bench.Camera.targetTexture = _screen;
            _robot = new RobotPointer(_flow, 26f);
            _flow.Pointer = _robot;
            Time.captureDeltaTime = FRAME;
        }

        private IEnumerator Until(Func<bool> condition, string what, float gameSeconds)
        {
            float start = Time.time;
            while (!condition())
            {
                Observer?.Invoke(_flow);
                if (Time.time - start > gameSeconds)
                    Assert.Fail($"{what}: not finished in {gameSeconds}s of game time, stage '{_flow.Stage?.Id}', progress {_flow.Stage?.Progress:0.00}, hint '{_flow.Stage?.Hint}'.");
                yield return null;
            }
        }

        [UnityTest, Timeout(170000)]
        public IEnumerator Robot_MakesWholeToy()
        {
            yield return Open();
            ToyBlueprint blueprint = _flow.Session.Blueprint;
            ToyState state = _flow.Session.State;
            float started = Time.time;

            yield return Until(() => _flow.Stage is PunchStage, "Cutting", 240f);
            Assert.That(state.Patterns.Count(pattern => !string.IsNullOrEmpty(pattern.Leather)), Is.EqualTo(blueprint.GetPatterns().Count));

            yield return Until(() => _flow.Stage is SewStage, "Punching", 240f);
            Assert.That(state.Patterns.All(pattern => pattern.Holes.Length > 0), Is.True);

            yield return Until(() => _flow.Stage is AssembleStage, "Sewing", 400f);
            Assert.That(state.Parts.Count(part => part.Seam.IsSewn), Is.EqualTo(blueprint.Parts.Count));

            yield return Until(() => _flow.Stage is FinishStage, "Assembling", 300f);
            Assert.That(state.Parts.Count(part => part.Attached), Is.EqualTo(blueprint.Parts.Count - 1));
            Assert.That(state.Parts.Where(part => part.Attached).All(part => part.Joint.Offsets.Length >= 6), Is.True, "Every joint must be sewn around.");

            var finish = (FinishStage)_flow.Stage;
            yield return Until(() => finish.Toy != null, "Toy", 5f);
            yield return Click(HeadPoint(finish, 0.28f, 0.1f));
            yield return Click(HeadPoint(finish, -0.28f, 0.1f));
            Assert.That(state.Accessories, Has.Count.EqualTo(2));

            finish.SelectTab(0);
            yield return Click(HeadPoint(finish, 0f, 0f));
            Assert.That(state.GetPart("Head").HasEdgeCells, Is.False, "The middle of the face is not an edge.");
            yield return BrushEdge(finish, "Head", 6);
            Assert.That(state.GetPart("Head").HasEdgeCells, Is.True, "A short stroke dyes only what is under the brush.");
            Assert.That(JsonUtility.FromJson<ToyState>(JsonUtility.ToJson(state)).GetPart("Head").EdgeCells, Is.EqualTo(state.GetPart("Head").EdgeCells));
            yield return BrushEdge(finish, "Head", EdgePaint.SIDE);
            Assert.That(state.GetPart("Head").EdgeDye, Is.Not.Empty);
            Assert.That(state.GetPart("Head").HasEdgeCells, Is.False);

            finish.SelectTab(2);
            yield return Click(HeadPoint(finish, 0f, -1.3f));
            yield return Until(() => state.Stamp.IsPlaced, "Stamp", 3f);
            Debug.Log($"[WorkshopTests] Toy made in {Time.time - started:0} s of game time, quality {state.Quality:0.00}.");

            // Состояние переживает сохранение.
            var restored = JsonUtility.FromJson<ToyState>(JsonUtility.ToJson(state));
            Assert.That(restored.Quality, Is.EqualTo(state.Quality).Within(0.001f));

            finish.Finish();
            yield return GameBoot.WaitFor(() => Container.Resolve<WindowService>().IsOpened<ResultWindow>(), "the result window");
            yield return Until(() => _flow.Stage == null, "Finish", 2f);
            float end = Time.time;
            yield return Until(() => Time.time - end > 2f, "Result", 3f);
        }

        /// <summary>На середине каждого этапа выходим из мастерской и возвращаемся: сделанное остаётся.</summary>
        [UnityTest, Timeout(170000)]
        public IEnumerator Work_ContinuesAfterReload()
        {
            yield return Open("ghost");
            var progress = Container.Resolve<GameProgress>();
            foreach (string stage in new[] { "cut", "punch", "sew", "assemble" })
            {
                yield return Until(() => _flow.Stage.Id == stage && _flow.Stage.Progress >= 0.45f, stage, 300f);
                float before = _flow.Stage.Progress;
                progress.Reload();
                yield return LoadWorkshop();
                yield return GameBoot.WaitFor(() => Object.FindAnyObjectByType<WorkshopFlow>()?.Stage != null, "the stage after loading");
                TakeControl();
                Assert.That(_flow.Stage.Id, Is.EqualTo(stage));
                Assert.That(_flow.Stage.Progress, Is.GreaterThan(0.2f), stage + ": finished pieces were lost, was " + before);
            }

            yield return Until(() => _flow.Stage is FinishStage, "Assembling", 300f);
            ToyState state = _flow.Session.State;
            Assert.That(state.Parts.Count(part => part.Seam.IsSewn), Is.EqualTo(_flow.Session.Blueprint.Parts.Count));
            Assert.That(state.Parts.Count(part => part.Attached), Is.EqualTo(_flow.Session.Blueprint.Parts.Count - 1));
        }

        /// <summary>Каждую выкройку можно сшить до конца.</summary>
        [UnityTest, Timeout(100000)]
        public IEnumerator Robot_SewsBlueprint([Values("ghost", "mushroom", "fish", "bunny", "cat", "bear", "owl", "moth", "dragon")] string blueprint)
        {
            yield return Open(blueprint);
            yield return Until(() => _flow.Stage is FinishStage, blueprint, 1500f);
            ToyState state = _flow.Session.State;
            string joints = string.Join(" ", state.Parts.Where(part => part.Attached).Select(part => part.Joint.Offsets.Length));
            Debug.Log($"[WorkshopTests] {blueprint}: quality {state.Quality:0.00}, stitches {state.Parts.Sum(part => part.Seam.Offsets.Length)}, joints {joints}.");
            Assert.That(state.Parts.Where(part => part.Attached).All(part => part.Joint.Offsets.Length >= 6), Is.True, "Every joint must be sewn around.");
        }

        /// <summary>У каждой выкройки кистью можно окрасить торцы всех частей — иначе заказ «все края» невыполним.</summary>
        [UnityTest, Timeout(100000)]
        public IEnumerator Brush_DyesEveryPart([Values("monster", "ghost", "mushroom", "fish", "bunny", "cat", "bear", "owl", "moth", "dragon")] string blueprint)
        {
            yield return Open(blueprint);
            CraftSession session = _flow.Session;
            GameStoryTests.Fill(session.State, session.Blueprint, session.Leathers[0].Id);
            _flow.Begin(session, WorkshopFlow.STAGE_COUNT - 1);
            var finish = (FinishStage)_flow.Stage;
            finish.SelectTab(0);
            float start = Time.time;
            yield return Until(() => Time.time - start > 1.5f, "Camera", 3f);

            foreach (ToyPart part in session.Blueprint.Parts)
            {
                yield return BrushEdge(finish, part.Id, EdgePaint.SIDE);
                Assert.That(session.State.GetPart(part.Id).EdgeDye, Is.Not.Empty, part.Id);
            }

            Debug.Log($"[WorkshopTests] {blueprint}: {session.Blueprint.Parts.Count} parts dyed in {Time.time - start:0} s of game time.");
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator Unpick_StartsSeamAgain()
        {
            yield return Open();
            CraftSession session = _flow.Session;
            foreach (string pattern in session.Blueprint.GetPatterns())
                session.State.GetPattern(pattern).Leather = session.Leathers[0].Id;
            _flow.Begin(session, new SewStage(new() { "Horn_R", "Horn_L" }));

            var sew = (SewStage)_flow.Stage;
            Assert.That(sew.CanUnpick, Is.False);
            yield return Until(() => session.State.GetPart("Horn_R").Seam.IsSewn, "First horn", 40f);
            Assert.That(sew.CanUnpick, Is.True);
            sew.Unpick();
            Assert.That(session.State.GetPart("Horn_R").Seam.IsSewn, Is.False);
            yield return Until(() => _flow.Stage == null, "Both horns again", 80f);
            Assert.That(session.State.GetPart("Horn_L").Seam.IsSewn, Is.True);
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator Tools_GiveThreadAndStitchToEachPart()
        {
            yield return Open();
            WorkshopCatalog catalog = Container.Resolve<WorkshopCatalog>();

            // Без инструментов выбирают только нить, одну на всю игрушку.
            CraftSession plain = Session(catalog, null);
            _flow.Begin(plain, new SewStage(new() { "Horn_R", "Horn_L" }));
            Assert.That(_flow.Stage.Tabs.Count, Is.EqualTo(0));
            _flow.Stage.Choose(catalog.GetThread("black"));
            Assert.That(plain.State.Thread, Is.EqualTo("black"));

            CraftSession session = Session(catalog, _ => true);
            _flow.Begin(session, new SewStage(new() { "Horn_R", "Horn_L" }));
            Assert.That(_flow.Stage.Tabs.Count, Is.EqualTo(2));
            _flow.Stage.SelectTab(1);
            _flow.Stage.Choose(catalog.GetThread("red"));
            string[] horns = session.Blueprint.Parts.Select(part => part.Id).Where(id => id.StartsWith("Horn")).ToArray();
            yield return Until(() => session.State.GetPart(horns[0]).Seam.IsSewn, "First horn", 60f);
            yield return Until(() => _flow.Stage.Choices.Count > 0, "Second horn on the table", 10f);

            PartState first = session.State.GetPart(horns[0]), second = session.State.GetPart(horns[1]);
            Assert.That(second.Cross, Is.True, "The next part goes on with the same stitch.");
            Assert.That(second.Thread, Is.EqualTo("red"));
            _flow.Stage.SelectTab(0);
            _flow.Stage.Choose(catalog.GetThread("gold"));
            yield return Until(() => _flow.Stage == null, "Second horn", 60f);
            Assert.That(first.Thread, Is.EqualTo("red"));
            Assert.That(first.Cross, Is.True);
            Assert.That(second.Thread, Is.EqualTo("gold"));
            Assert.That(second.Cross, Is.False);
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator ShakyHand_StillFinishes_ButSeamIsWorse()
        {
            yield return Open();
            CraftSession session = OneSeam("Horn_R");
            yield return Until(() => _flow.Stage == null, "Steady seam", 40f);
            float steady = session.State.GetPart("Horn_R").Seam.Evenness;

            session = OneSeam("Horn_R");
            _robot.Shake = 120f;
            yield return Until(() => _flow.Stage == null, "Shaky seam", 60f);
            float shaky = session.State.GetPart("Horn_R").Seam.Evenness;
            Debug.Log($"[WorkshopTests] Evenness: steady {steady:0.00}, shaky {shaky:0.00}.");
            Assert.That(shaky, Is.LessThan(steady - 0.05f));
        }

        /// <summary>Тот же шов, но через настоящую мышь Input System, а не через подмену ввода.</summary>
        [UnityTest, Timeout(60000)]
        public IEnumerator RealMouse_SewsSeam()
        {
            yield return Open();
            _flow.Bench.Camera.targetTexture = null;
            InputSettings.BackgroundBehavior behavior = InputSystem.settings.backgroundBehavior;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            // Без фокуса на Game View редактор забирает ввод себе.
            InputSettings.EditorInputBehaviorInPlayMode editorBehavior = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            var mouse = InputSystem.AddDevice<Mouse>("Robot Mouse");
            try
            {
                _flow.Pointer = new MousePointer();
                CraftSession session = OneSeam("Horn_R");
                PointerState hand = default;
                yield return Until(() =>
                {
                    if (_flow.Stage != null && _flow.Stage.Guide(hand, out PointerState next))
                        hand = new PointerState { Position = Vector2.MoveTowards(hand.Position, next.Position, 12f), Pressed = next.Pressed };
                    else
                        hand.Pressed = false;
                    mouse.MakeCurrent();
                    InputSystem.QueueStateEvent(mouse, new MouseState { position = hand.Position }.WithButton(MouseButton.Left, hand.Pressed));
                    return _flow.Stage == null;
                }, "Seam by mouse", 60f);
                Assert.That(session.State.GetPart("Horn_R").Seam.IsSewn, Is.True);
            }
            finally
            {
                InputSystem.RemoveDevice(mouse);
                InputSystem.settings.backgroundBehavior = behavior;
                InputSystem.settings.editorInputBehaviorInPlayMode = editorBehavior;
            }
        }

        private static CraftSession Session(WorkshopCatalog catalog, Func<SupplyDefinition, bool> isAvailable)
        {
            var session = new CraftSession(catalog.GetBlueprint("monster"), catalog, isAvailable);
            foreach (string pattern in session.Blueprint.GetPatterns())
                session.State.GetPattern(pattern).Leather = session.Leathers[0].Id;
            return session;
        }

        private CraftSession OneSeam(string part)
        {
            CraftSession session = Session(Container.Resolve<WorkshopCatalog>(), null);
            _flow.Begin(session, new SewStage(new() { part }));
            return session;
        }

        private Vector2 HeadPoint(FinishStage finish, float x, float y)
        {
            // Лицо фигуры повёрнуто к камере: +X головы — слева на экране.
            Transform head = finish.Toy.Parts["Head"].transform;
            return _flow.Bench.ToScreen(head.TransformPoint(new Vector3(x, y, 0.5f)));
        }

        // Ведёт кистью вдоль края от макушки; если спереди видно не всё, поворачивает игрушку и продолжает.
        private IEnumerator BrushEdge(FinishStage finish, string part, int cells)
        {
            PartState state = finish.Toy.State.GetPart(part);
            for (int turn = 0; turn < 8 && string.IsNullOrEmpty(state.EdgeDye); turn++)
            {
                int cell = 0;
                _robot.Override = current =>
                {
                    Vector2 at = _flow.Bench.ToScreen(finish.Toy.Parts[part].EdgePoint(cell, out _));
                    bool near = Vector2.Distance(current.Position, at) < 1f;
                    if (near && current.Pressed)
                        cell++;
                    return new PointerState { Position = at, Pressed = near || cell > 0 };
                };
                yield return Until(() => cell >= cells || !string.IsNullOrEmpty(state.EdgeDye), "Stroke", 30f);
                if (cells < EdgePaint.SIDE)
                    break;

                float turned = 0f;
                _robot.Override = current =>
                {
                    turned += 20f;
                    return new PointerState { Position = current.Position + Vector2.right * 20f, Orbit = true };
                };
                yield return Until(() => turned >= 120f, "Turn", 5f);
            }

            _robot.Override = null;
        }

        private IEnumerator Click(Vector2 at)
        {
            int phase = 0;
            _robot.Override = current =>
            {
                var next = new PointerState { Position = at };
                if (phase == 0 && Vector2.Distance(current.Position, at) < 1f)
                    phase = 1;
                else if (phase is 1 or 2)
                {
                    next.Pressed = phase == 1;
                    phase++;
                }

                return next;
            };
            yield return Until(() => phase >= 3, "Click", 10f);
            _robot.Override = null;
        }
    }
}
