using System.Collections.Generic;
using Core.Services.Audio;
using Core.Services.Configurations.Audio;
using Toys.Model;
using Toys.Sewing;
using Toys.View;
using UnityEngine;

namespace Game.Workshop.Stages
{
    /// <summary>Раскрой: положить выкройку на шкуру выбранного цвета и обвести ножом. Кожа сложена вдвое — лицо и спинка режутся сразу.</summary>
    public sealed class CutStage : CraftStage
    {
        private const float CUT_TOLERANCE = 0.3f;
        private const float CUT_SPEED = 26f;
        private const float ROTATION_STEP = 15f;
        private const float TRAY_SCALE = 0.42f;

        private static readonly Vector2 SheetCenter = new(0.75f, 0f);

        private readonly List<FlatPattern> _waiting = new();
        private readonly Dictionary<LeatherDefinition, HideSheet> _sheets = new();
        private readonly List<GameObject> _pieces = new();

        private int _total;
        private LeatherDefinition _leather;
        private HideSheet _sheet;

        private FlatPattern _held;
        private FlatPattern _cutting;
        private PathTracer _tracer;
        private Vector2 _grabOffset;
        private bool _fits;
        private GameObject _outline;
        private Mesh _outlineMesh;
        private readonly MeshBuffer _outlineBuffer = new(1);
        private SfxLoop _cutLoop;
        private float _cutSound;

        // Длинная стопка выкроек лежит теснее, чтобы не свешиваться с коврика.
        private float TrayStep => Mathf.Min(0.95f, 3.9f / Mathf.Max(1, _total - 1));

        public override string Id => "cut";
        public override float Progress => _total == 0 ? 0f : (_total - _waiting.Count - (_cutting != null || _held != null ? 1f : 0f) + (_tracer?.Progress / _tracer?.Count ?? 0f)) / _total;
        public override IReadOnlyList<SupplyDefinition> Choices => _cutting == null ? Session.Leathers : base.Choices;
        public override SupplyDefinition Choice => _leather;

        protected override void Enter()
        {
            Bench.LookAtTable();
            Bench.Hold(BenchTool.None);
            _cutLoop = Bench.CreateLoop(SfxId.Craft_Cut);

            foreach (string id in Session.Blueprint.GetPatterns())
            {
                ToyPart part = Session.Blueprint.GetPatternPart(id);
                _waiting.Add(new FlatPattern(id, Session.Blueprint.GetGeometry(part).Front, Bench.Table, Bench.Paper));
            }

            _total = _waiting.Count;
            // Продолжаем начатую игрушку: вырезанное уже лежит в стопке.
            foreach (FlatPattern cut in _waiting.FindAll(pattern => !string.IsNullOrEmpty(Session.State.GetPattern(pattern.Id).Leather)))
            {
                _waiting.Remove(cut);
                cut.Dispose();
            }

            ArrangeTray();
            Choose(Session.Leathers[0]);

            _outlineMesh = new Mesh { name = "Cut Line" };
            _outline = new GameObject("Cut Line");
            _outline.transform.SetParent(Bench.Table, false);
            _outline.AddComponent<MeshFilter>().sharedMesh = _outlineMesh;
            _outline.AddComponent<MeshRenderer>().sharedMaterial = Bench.Chalk;
            _outline.SetActive(false);

            SetHint("hint.cut.place");
            if (_waiting.Count == 0)
                Complete();
        }

        protected override void Exit()
        {
            _cutLoop.Stop();
            Bench.HideMarker();
            Bench.Hold(BenchTool.None);
            foreach (HideSheet sheet in _sheets.Values)
                sheet.Dispose();
            foreach (FlatPattern pattern in _waiting)
                pattern.Dispose();
            foreach (GameObject piece in _pieces)
                Object.Destroy(piece);
            Object.Destroy(_outline);
            Object.Destroy(_outlineMesh);
        }

        public override void Choose(SupplyDefinition supply)
        {
            if (_cutting != null || supply is not LeatherDefinition leather || leather == _leather)
                return;

            if (_sheet != null)
                _sheet.View.SetActive(false);

            _leather = leather;
            if (!_sheets.TryGetValue(leather, out _sheet))
                _sheets.Add(leather, _sheet = new HideSheet(leather, Bench.Table, SheetCenter));
            _sheet.View.SetActive(true);
            NotifyChanged();
        }

        public override void Tick(in PointerState pointer, float deltaTime)
        {
            if (_cutting != null)
                Cut(pointer, deltaTime);
            else
                Place(pointer);
        }

        // --------------------------------------------------------------------
        #region Placing

        private void Place(in PointerState pointer)
        {
            Vector2 at = Bench.OnTable(pointer.Position);

            if (_held == null)
            {
                if (pointer.Down)
                    Grab(at);
                return;
            }

            if (pointer.Scroll != 0f)
            {
                _held.Angle += Mathf.Sign(pointer.Scroll) * ROTATION_STEP;
                Bench.Play(SfxId.Craft_Grab, 0.4f, 1.3f);
            }

            _held.Position = at + _grabOffset;
            _fits = _sheet.Fits(_held.OutlineAt(_held.Position, _held.Angle));
            _held.View.GetComponent<MeshRenderer>().sharedMaterial = _fits ? Bench.Paper : Bench.PaperInvalid;
            Show(_held, 0.35f, 1f);

            if (!pointer.Up)
                return;

            FlatPattern pattern = _held;
            _held = null;
            pattern.View.GetComponent<MeshRenderer>().sharedMaterial = Bench.Paper;

            if (_fits)
            {
                StartCutting(pattern);
                return;
            }

            Bench.Play(_sheet.Contains(pattern.Position) ? SfxId.UI_Error : SfxId.Craft_Drop);
            _waiting.Add(pattern);
            ArrangeTray();
        }

        private void Grab(Vector2 at)
        {
            foreach (FlatPattern pattern in _waiting)
            {
                if (Vector2.Distance(pattern.Position, at) > 0.55f)
                    continue;

                _held = pattern;
                _waiting.Remove(pattern);
                _grabOffset = Vector2.zero;
                Bench.Play(SfxId.Craft_Grab);
                return;
            }
        }

        private void ArrangeTray()
        {
            for (int i = 0; i < _waiting.Count; i++)
            {
                _waiting[i].Position = new Vector2(-3.55f, 1.75f - i * TrayStep);
                Show(_waiting[i], 0.03f, TRAY_SCALE);
            }
        }

        private void Show(FlatPattern pattern, float height, float scale)
        {
            Transform view = pattern.View.transform;
            view.localPosition = new Vector3(pattern.Position.x, height, pattern.Position.y);
            view.localRotation = Quaternion.Euler(0f, pattern.Angle, 0f);
            view.localScale = new Vector3(scale, 1f, scale);
        }

        #endregion

        // --------------------------------------------------------------------
        #region Cutting

        private void StartCutting(FlatPattern pattern)
        {
            _cutting = pattern;
            _tracer = new PathTracer(pattern.PointCount, CUT_SPEED);
            Show(pattern, HideSheet.HEIGHT + 0.012f, 1f);
            Bench.Hold(BenchTool.Knife);
            Bench.Play(SfxId.Craft_Drop);
            _outline.SetActive(true);
            DrawOutline();
            SetHint("hint.cut.trace");
            NotifyChanged();
        }

        private void Cut(in PointerState pointer, float deltaTime)
        {
            const float height = HideSheet.HEIGHT;
            Vector3 current = PointAt(_tracer.Progress);
            float speed = 0f;

            if (pointer.Pressed)
            {
                float before = _tracer.Progress;
                float tolerance = Bench.PixelsAt(current, CUT_TOLERANCE);
                _tracer.Step(pointer.Position, i => Bench.ToScreen(Bench.TablePoint(_cutting.Point(i), height)), tolerance, deltaTime);
                speed = (_tracer.Progress - before) / Mathf.Max(deltaTime, 1e-4f) / CUT_SPEED;
                if (_tracer.Progress > before)
                    DrawOutline();
                current = PointAt(_tracer.Progress);
            }
            else
            {
                _tracer.Pause();
            }

            _cutSound = Mathf.MoveTowards(_cutSound, speed > 0.02f ? Mathf.Clamp01(0.4f + speed) : 0f, deltaTime * 7f);
            _cutLoop.Set(_cutSound, 0.9f + speed * 0.3f);

            Vector3 ahead = PointAt(_tracer.Progress + 0.6f) - current;
            Vector3 hand = pointer.Pressed ? current : Vector3.Lerp(current, Bench.OnPlane(pointer.Position, current, Bench.Table.up), 0.85f) + Bench.Table.up * 0.25f;
            Bench.PlaceTool(BenchTool.Knife, hand, Quaternion.LookRotation(ahead.sqrMagnitude > 1e-6f ? ahead : Vector3.forward, Bench.Table.up));

            if (pointer.Pressed)
                Bench.HideMarker();
            else
                Bench.ShowMarker(current, Bench.Table.up);

            if (_tracer.IsDone)
                FinishCut();
        }

        private void FinishCut()
        {
            FlatPattern pattern = _cutting;
            _cutting = null;
            _tracer = null;
            _cutLoop.Stop();
            _cutSound = 0f;
            _outline.SetActive(false);
            Bench.HideMarker();
            Bench.Hold(BenchTool.None);
            Bench.Play(SfxId.Craft_CutDone);

            Session.State.GetPattern(pattern.Id).Leather = _leather.Id;
            _sheet.Cut(pattern);
            LiftPiece(pattern);
            pattern.Dispose();
            ArrangeTray();
            SaveProgress();

            if (_waiting.Count == 0)
            {
                Complete();
                return;
            }

            SetHint("hint.cut.place");
            NotifyChanged();
        }

        // Вырезанная деталь поднимается со шкуры и уходит в стопку справа.
        private void LiftPiece(FlatPattern pattern)
        {
            ToyPart part = Session.Blueprint.GetPatternPart(pattern.Id);
            PartView piece = ToyView.CreatePart(Bench.Table, Session.Blueprint, part, Session.State, Bench.Catalog);
            piece.transform.localPosition = new Vector3(pattern.Position.x, HideSheet.HEIGHT + 0.1f, pattern.Position.y);
            piece.transform.localRotation = Quaternion.Euler(0f, pattern.Angle, 0f) * Quaternion.LookRotation(Vector3.up, Vector3.forward);
            _pieces.Add(piece.gameObject);

            float x = 4.75f, z = 1.75f - (_total - _waiting.Count - 1) * TrayStep;
            Workbench.Move(piece.transform, Bench.TablePoint(new Vector2(x, z), 0.1f),
                Bench.Table.rotation * Quaternion.LookRotation(Vector3.up, Vector3.forward), TRAY_SCALE, 0.6f);
        }

        private Vector3 PointAt(float progress)
        {
            progress = Mathf.Min(progress, _tracer.Count);
            int index = Mathf.FloorToInt(progress);
            Vector2 point = Vector2.Lerp(_cutting.Point(index), _cutting.Point(index + 1), progress - index);
            return Bench.TablePoint(point, HideSheet.HEIGHT);
        }

        // Меловая линия впереди ножа; за ножом она исчезает — остаётся разрез.
        private void DrawOutline()
        {
            _outlineBuffer.Clear();
            var path = new List<Vector3>();
            int count = _cutting.PointCount;
            for (float p = _tracer.Progress; p < count; p = Mathf.Floor(p) + 1f)
                path.Add(Bench.Table.InverseTransformPoint(PointAt(p)) + Vector3.up * 0.02f);
            path.Add(Bench.Table.InverseTransformPoint(PointAt(count)) + Vector3.up * 0.02f);
            _outlineBuffer.AddTube(0, path, path.Count, 0.018f);
            _outlineBuffer.Apply(_outlineMesh);
        }

        #endregion

        public override bool Guide(in PointerState current, out PointerState next)
        {
            next = default;
            if (_cutting != null)
            {
                next.Position = Bench.ToScreen(PointAt(_tracer.Progress + 1.2f));
                next.Pressed = true;
                return true;
            }

            if (_held != null)
            {
                if (!_sheet.FindFreePlace(_held, out Vector2 place))
                    return false;

                next.Position = Bench.ToScreen(Bench.TablePoint(place));
                next.Pressed = Vector2.Distance(current.Position, next.Position) > 2f || !_fits;
                return true;
            }

            if (_waiting.Count == 0)
                return false;

            next.Position = Bench.ToScreen(Bench.TablePoint(_waiting[0].Position));
            next.Pressed = Vector2.Distance(current.Position, next.Position) <= 2f;
            return true;
        }
    }
}
