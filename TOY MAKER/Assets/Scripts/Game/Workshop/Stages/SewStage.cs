using System.Collections.Generic;
using Core.Services.Audio;
using Core.Services.Configurations.Audio;
using Toys.Model;
using Toys.Sewing;
using Toys.View;
using UnityEngine;

namespace Game.Workshop.Stages
{
    /// <summary>
    /// Шов: провести иглу вдоль отверстий, затем потянуть нить — щель сходится, плоская деталь становится объёмной.
    /// </summary>
    public sealed class SewStage : CraftStage
    {
        private const float TOLERANCE = 0.34f;
        private const float STITCHES_PER_SECOND = 15f;
        private const float PULL_LENGTH = 0.42f;
        private const float FIT_SIZE = 2.7f;
        private const float DONE_PAUSE = 1.3f;

        private enum Phase
        {
            Arriving,
            Stitching,
            Pulling,
            Done,
        }

        private readonly List<string> _only;
        private List<ToyPart> _parts;
        private int _index;
        private PartView _piece;
        private Transform _pivot;
        private PathTracer _tracer;
        private ThreadPull _pull;
        private float[] _offsets;
        private Phase _phase;
        private float _timer;
        private float _yaw, _orbit;
        private Vector2 _pullStart;
        private float _guidePull;
        private Vector3 _needleTip;
        private SfxLoop _threadLoop;
        private float _threadSound;
        private float _lastTension;

        /// <param name="only">Шить только эти части; null — всю игрушку.</param>
        public SewStage(List<string> only = null) => _only = only;

        public override string Id => "sew";

        public override float Progress
        {
            get
            {
                if (_parts == null)
                    return 0f;
                float current = _phase switch
                {
                    Phase.Stitching => _tracer.Progress / _tracer.Count * 0.7f,
                    Phase.Pulling => 0.7f + _pull.Closure * 0.3f,
                    Phase.Done => 1f,
                    _ => 0f,
                };
                return (_index + (IsDone ? 0f : current)) / _parts.Count;
            }
        }

        private static readonly string[] StitchTabs = { "sew.whip", "sew.cross" };

        private bool IsStarting => _phase <= Phase.Stitching && _tracer is not { Progress: > 0f };
        private bool HasOwnThreads => Session.HasTool(ToolDefinition.NEEDLE_SET);
        private PartState State => Session.State.GetPart(_parts[Mathf.Min(_index, _parts.Count - 1)].Id);
        private ThreadDefinition Thread => Bench.Catalog.GetThread(string.IsNullOrEmpty(State.Thread) ? Session.State.Thread : State.Thread);

        public override IReadOnlyList<SupplyDefinition> Choices => IsStarting && (_index == 0 || HasOwnThreads) ? Session.Threads : base.Choices;
        public override SupplyDefinition Choice => Thread;

        /// <summary>Вид шва: через край или, если есть инструмент, крестом.</summary>
        public override IReadOnlyList<string> Tabs => IsStarting && Session.HasTool(ToolDefinition.CROSS_AWL) ? StitchTabs : base.Tabs;
        public override int Tab => State.Cross ? 1 : 0;

        public override void SelectTab(int index)
        {
            if (Tabs.Count == 0)
                return;
            State.Cross = index == 1;
            _piece.Cross = State.Cross;
            NotifyChanged();
        }

        public override bool CanUnpick => _tracer is { Progress: > 0f } || _index > 0;

        /// <summary>Часть, которую шьют сейчас.</summary>
        public PartView Piece => _piece;

        protected override void Enter()
        {
            _parts = new List<ToyPart>();
            foreach (ToyPart part in Session.Blueprint.Parts)
            {
                if (_only == null || _only.Contains(part.Id))
                    _parts.Add(part);
            }

            _threadLoop = Bench.CreateLoop(SfxId.Craft_ThreadPull);
            _pivot = new GameObject("Sewing Pivot").transform;
            _pivot.SetParent(Bench.Hand, false);
            Bench.LookAtHand();
            while (_index < _parts.Count && State.Seam.IsSewn)
                _index++;

            if (_index < _parts.Count)
                StartPart();
            else
                Complete();
        }

        protected override void Exit()
        {
            _threadLoop.Stop();
            Bench.HideThread();
            Bench.HideMarker();
            Bench.Hold(BenchTool.None);
            Object.Destroy(_pivot.gameObject);
        }

        public override void Choose(SupplyDefinition supply)
        {
            if (supply is not ThreadDefinition || Choices.Count == 0)
                return;
            if (_index == 0)
                Session.State.Thread = supply.Id;
            State.Thread = HasOwnThreads ? supply.Id : null;
            _piece.SetMaterials(ToyView.GetMaterials(_parts[_index], Session.State, Bench.Catalog));
            NotifyChanged();
        }

        /// <summary>Распороть: начатую часть — с начала, а если она ещё не начата — предыдущую.</summary>
        public override void Unpick()
        {
            if (!CanUnpick)
                return;

            if (_tracer is not { Progress: > 0f })
                _index--;
            Session.State.GetPart(_parts[_index].Id).Seam = new SeamRecord();
            Bench.Play(SfxId.Craft_Unpick);
            StartPart();
        }

        private void StartPart()
        {
            if (_piece != null)
                Object.Destroy(_piece.gameObject);

            // Новая часть продолжает ту же нить и тот же шов, пока игрок не выберет другие.
            if (_index > 0 && string.IsNullOrEmpty(State.Thread))
            {
                PartState previous = Session.State.GetPart(_parts[_index - 1].Id);
                State.Thread = previous.Thread;
                State.Cross = previous.Cross;
            }

            ToyPart part = _parts[_index];
            _piece = ToyView.CreatePart(_pivot, Session.Blueprint, part, Session.State, Bench.Catalog);
            _piece.Holes = _piece.Geometry.HoleCount;
            _offsets = Resize(Session.State.GetPattern(part.Pattern).Holes, _piece.Geometry.HoleCount);
            _piece.SetOffsets(_offsets);

            Bounds bounds = PunchStage.PartBounds(_piece);
            float scale = Mathf.Min(2f, FIT_SIZE / Mathf.Max(bounds.size.x, bounds.size.y));
            _piece.transform.localPosition = -bounds.center * scale;
            _piece.transform.localScale = Vector3.one * scale;

            _tracer = new PathTracer(_piece.Geometry.HoleCount, STITCHES_PER_SECOND);
            _pull = new ThreadPull();
            _phase = Phase.Arriving;
            _timer = 0f;
            _yaw = 0f;
            _orbit = 0f;
            _lastTension = 0f;
            _threadSound = 0f;
            _needleTip = Hole(0);
            Bench.Hold(BenchTool.Needle);
            Bench.HideThread();
            SetHint("hint.sew.stitch");
            NotifyChanged();
        }

        public override void Tick(in PointerState pointer, float deltaTime)
        {
            if (IsDone)
                return;

            if (pointer.Orbit)
                _orbit -= pointer.Delta.x * 0.4f;
            else if (_phase == Phase.Stitching)
                _orbit = Mathf.Lerp(_orbit, 0f, 1f - Mathf.Exp(-4f * deltaTime));

            _timer += deltaTime;
            switch (_phase)
            {
                case Phase.Arriving:
                    if (_timer >= 0.35f)
                        _phase = Phase.Stitching;
                    break;
                case Phase.Stitching:
                    Stitch(pointer, deltaTime);
                    break;
                case Phase.Pulling:
                    Pull(pointer, deltaTime);
                    break;
                case Phase.Done:
                    if (_timer >= DONE_PAUSE)
                        NextPart();
                    break;
            }

            // Пока стягиваем, деталь поворачивается боком: видно, как сходится щель и растёт объём.
            float targetYaw = _phase switch
            {
                Phase.Pulling => 42f,
                Phase.Done => 42f + 330f * Mathf.SmoothStep(0f, 1f, _timer / DONE_PAUSE),
                _ => 0f,
            };
            _yaw = Mathf.Lerp(_yaw, targetYaw, 1f - Mathf.Exp(-6f * deltaTime));
            float arrive = _phase == Phase.Arriving ? Mathf.SmoothStep(0f, 1f, _timer / 0.35f) : 1f;
            _pivot.localPosition = new Vector3(0f, (arrive - 1f) * 2.5f, 0f);
            _pivot.localRotation = Quaternion.Euler(0f, 180f + _yaw + _orbit, 0f);
        }

        // --------------------------------------------------------------------
        #region Stitching

        private void Stitch(in PointerState pointer, float deltaTime)
        {
            Vector3 current = PointAt(_tracer.Progress);
            int passed = 0;
            if (pointer.Pressed)
            {
                float tolerance = Bench.PixelsAt(current, TOLERANCE * Mathf.Max(1f, _piece.transform.localScale.x * 0.8f));
                passed = _tracer.Step(pointer.Position, i => Bench.ToScreen(Hole(i)), tolerance, deltaTime);
                current = PointAt(_tracer.Progress);
            }
            else
            {
                _tracer.Pause();
            }

            if (passed > 0)
                OnStitched(passed);
            _piece.Stitches = _tracer.Progress;

            // Игла ныряет в кожу у каждого отверстия.
            Vector3 toCamera = _pivot.forward;
            Vector3 normal = _pivot.forward;
            float dive = Mathf.Abs(Mathf.Sin(_tracer.Progress * Mathf.PI));
            Vector3 hand = Bench.OnPlane(pointer.Position, current, normal) + toCamera * 0.25f;
            Vector3 tip = pointer.Pressed ? current + toCamera * (dive * 0.22f - 0.05f) : Vector3.Lerp(current + toCamera * 0.2f, hand, 0.8f);
            _needleTip = Vector3.Lerp(_needleTip, tip, 1f - Mathf.Exp(-28f * deltaTime));

            Vector3 ahead = PointAt(_tracer.Progress + 0.5f) - current;
            Vector3 lean = (toCamera * 0.9f - ahead.normalized * 0.8f + Vector3.up * 0.15f).normalized;
            Bench.PlaceTool(BenchTool.Needle, _needleTip, Quaternion.LookRotation(lean, Vector3.up));
            ShowThread(_needleTip + lean * 0.95f, 0.22f);

            if (pointer.Pressed && passed == 0 && _tracer.Progress > 0f)
                Bench.HideMarker();
            else if (!pointer.Pressed)
                Bench.ShowMarker(current + toCamera * 0.03f, normal);

            if (_tracer.IsDone)
                StartPulling();
        }

        private void OnStitched(int passed)
        {
            for (int i = _tracer.Deviations.Count - passed; i < _tracer.Deviations.Count; i++)
                _offsets[i] = Mathf.Clamp(_offsets[i] + _tracer.Deviations[i] * 0.5f, -1f, 1f);
            _piece.SetOffsets(_offsets);
            float along = _tracer.Progress / _tracer.Count;
            Bench.Play(SfxId.Craft_Stitch, 1f, 0.94f + along * 0.16f);
            if (_tracer.Deviations.Count == passed)
                NotifyChanged();
        }

        private void ShowThread(Vector3 end, float slack)
        {
            if (_tracer.Progress < 0.5f)
            {
                Bench.HideThread();
                return;
            }

            int last = Mathf.Min(Mathf.FloorToInt(_tracer.Progress), _tracer.Count - 1);
            Bench.ShowThread(Hole(last), end, Thread.Material, slack);
        }

        #endregion

        // --------------------------------------------------------------------
        #region Pulling

        private void StartPulling()
        {
            _phase = Phase.Pulling;
            _timer = 0f;
            _guidePull = 0f;
            Bench.HideMarker();
            SetHint("hint.sew.pull");
            NotifyChanged();
        }

        private void Pull(in PointerState pointer, float deltaTime)
        {
            if (pointer.Down)
                _pullStart = pointer.Position;

            if (pointer.Pressed)
                _pull.Drag(Vector2.Distance(pointer.Position, _pullStart) / (Bench.Camera.pixelHeight * PULL_LENGTH));

            bool closed = pointer.Up && _pull.Release();
            // Кожа поддаётся с небольшой задержкой — чувствуется её упругость.
            float k = 1f - Mathf.Exp(-14f * deltaTime);
            _piece.Closure = Mathf.Lerp(_piece.Closure, _pull.Closure, k);
            _piece.Overtight = Mathf.Lerp(_piece.Overtight, _pull.Overtight, k);

            float speed = Mathf.Abs(_pull.Tension - _lastTension) / Mathf.Max(deltaTime, 1e-4f);
            _lastTension = _pull.Tension;
            _threadSound = Mathf.Lerp(_threadSound, Mathf.Clamp01(speed * 0.9f), 1f - Mathf.Exp(-12f * deltaTime));
            _threadLoop.Set(_threadSound, 0.8f + _pull.Tension * 0.5f);

            Vector3 anchor = Hole(_tracer.Count - 1);
            Vector3 hand = Bench.OnPlane(pointer.Position, anchor + _pivot.forward * 0.5f, -Bench.Camera.transform.forward);
            Vector3 direction = pointer.Pressed ? (hand - anchor).normalized : new Vector3(0.7f, 0.5f, -0.2f).normalized;
            Vector3 tip = pointer.Pressed ? hand : anchor + direction * 0.9f;
            _needleTip = Vector3.Lerp(_needleTip, tip, 1f - Mathf.Exp(-18f * deltaTime));
            Vector3 lean = (anchor - _needleTip).normalized;
            Bench.PlaceTool(BenchTool.Needle, _needleTip + (_needleTip - anchor).normalized * 0.95f, Quaternion.LookRotation(lean == Vector3.zero ? Vector3.up : lean, Vector3.up));
            ShowThread(_needleTip, pointer.Pressed ? 0f : 0.3f);

            if (closed)
                CloseSeam();
        }

        private void CloseSeam()
        {
            _threadLoop.Stop();
            _piece.Closure = 1f;
            _piece.Overtight = _pull.Overtight;
            Session.State.GetPart(_parts[_index].Id).Seam = new SeamRecord
            {
                Offsets = (float[])_offsets.Clone(),
                Evenness = _tracer.Evenness,
                Overtight = _pull.Overtight,
            };

            Bench.Play(SfxId.Craft_SeamClosed);
            Bench.HideThread();
            Bench.Hold(BenchTool.None);
            _phase = Phase.Done;
            _timer = 0f;
            SetHint("hint.sew.done");
            NotifyChanged();
        }

        private void NextPart()
        {
            _index++;
            SaveProgress();
            if (_index < _parts.Count)
            {
                StartPart();
                return;
            }

            _index = _parts.Count;
            Complete();
        }

        #endregion

        private Vector3 Hole(int index) => _piece.transform.TransformPoint(_piece.HolePosition(index, true, out _));

        private Vector3 PointAt(float progress)
        {
            int index = Mathf.FloorToInt(progress);
            return Vector3.Lerp(Hole(index), Hole(index + 1), progress - index);
        }

        private static float[] Resize(float[] source, int count)
        {
            var result = new float[count];
            for (int i = 0; i < Mathf.Min(count, source.Length); i++)
                result[i] = source[i];
            return result;
        }

        public override bool Guide(in PointerState current, out PointerState next)
        {
            next = default;
            if (IsDone)
                return false;

            if (_phase == Phase.Stitching)
            {
                next.Position = Bench.ToScreen(PointAt(Mathf.Min(_tracer.Progress + 0.9f, _tracer.Count)));
                next.Pressed = true;
                return true;
            }

            if (_phase != Phase.Pulling)
                return false;

            Vector2 start = Bench.ToScreen(Hole(_tracer.Count - 1));
            if (!current.Pressed)
            {
                _guidePull = 0f;
                next.Position = start;
                next.Pressed = Vector2.Distance(current.Position, start) < Bench.Camera.pixelHeight * 0.1f;
                return true;
            }

            _guidePull = Mathf.Min(1.02f, _guidePull + 0.02f);
            next.Position = _pullStart + new Vector2(0.8f, 0.6f) * (_guidePull * Bench.Camera.pixelHeight * PULL_LENGTH);
            next.Pressed = _guidePull < 1.02f;
            return true;
        }
    }
}
