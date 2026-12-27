using System.Collections.Generic;
using Core.Services.Configurations.Audio;
using Toys.Model;
using Toys.Sewing;
using Toys.View;
using UnityEngine;

namespace Game.Workshop.Stages
{
    /// <summary>Сборка: приложить часть к фигуре и пришить по кругу — фигура сама поворачивается под иглой.</summary>
    public sealed class AssembleStage : CraftStage
    {
        private const float SNAP_PIXELS = 0.13f;
        private const float STITCHES_PER_SECOND = 13f;
        private const float TRAVEL_PER_STITCH = 0.028f;

        private sealed class LoosePart
        {
            public ToyPart Part;
            public PartView View;
            public Vector3 Home;
            public Quaternion HomeRotation;
        }

        private readonly List<LoosePart> _loose = new();
        private ToyView _toy;
        private float _yaw;
        private LoosePart _held;
        private bool _snapped;

        private ToyPart _sewing;
        private JointView _joint;
        private float _stitches;
        private readonly List<float> _speeds = new();
        private float[] _offsets;
        private float _sinceStitch;
        private int _guideStep;

        public override string Id => "assemble";
        public override float Progress
        {
            get
            {
                int total = Session.Blueprint.Parts.Count - 1;
                if (_toy == null || total <= 0)
                    return 0f;
                float current = _joint != null ? _stitches / _joint.Count : 0f;
                return (total - _loose.Count - (_held != null ? 1 : 0) - (_joint != null ? 1f - current : 0f)) / total;
            }
        }

        protected override void Enter()
        {
            Bench.LookAtFigure();
            Bench.Hold(BenchTool.None);
            _toy = ToyView.CreateEmpty(Bench.Table, Session.Blueprint, Session.State, Bench.Catalog);
            _toy.transform.localPosition = new Vector3(0f, Session.Blueprint.GroundOffset, 0f);
            _yaw = 180f;
            Turn(0f);
            _toy.AddPart(Session.Blueprint.Root);
            foreach (ToyPart part in Session.Blueprint.Parts)
            {
                if (IsAttached(part))
                    _toy.AddPart(part);
            }

            Physics.SyncTransforms();
            foreach (ToyPart part in Session.Blueprint.Parts)
            {
                if (!IsAttached(part))
                    continue;
                JointView joint = _toy.Attach(part);
                joint.Show(joint.Count, Session.State.GetPart(part.Id).Joint.Offsets);
            }

            foreach (ToyPart part in Session.Blueprint.Parts)
            {
                if (part == Session.Blueprint.Root || IsAttached(part))
                    continue;
                PartView view = ToyView.CreatePart(Bench.Table, Session.Blueprint, part, Session.State, Bench.Catalog);
                _loose.Add(new LoosePart { Part = part, View = view });
            }

            LayOut();
            SetHint("hint.assemble.place");
            if (_loose.Count == 0)
                Complete();
        }

        private bool IsAttached(ToyPart part) => part != Session.Blueprint.Root && Session.State.GetPart(part.Id).Attached;

        protected override void Exit()
        {
            Bench.HideThread();
            Bench.HideMarker();
            Bench.Hold(BenchTool.None);
            foreach (LoosePart part in _loose)
                Object.Destroy(part.View.gameObject);
            if (_toy != null)
                Object.Destroy(_toy.gameObject);
        }

        // Части лежат по сторонам от фигуры: слева её правая сторона, справа — левая.
        private void LayOut()
        {
            float left = 0f, right = 0f;
            foreach (LoosePart loose in _loose)
            {
                bool onLeft = loose.Part.Position.x > 0.05f || loose.Part.Position.x > -0.05f && left <= right;
                ref float row = ref onLeft ? ref left : ref right;
                Bounds bounds = PunchStage.PartBounds(loose.View);
                float x = (onLeft ? -1f : 1f) * (2.55f + (row > 2.4f ? 1.25f : 0f));
                float z = 1.5f - row % 2.4f;
                row += 1.2f;
                loose.HomeRotation = Bench.Table.rotation * Quaternion.Euler(-55f, 180f, 0f);
                loose.Home = Bench.TablePoint(new Vector2(x, z), 0.55f) - loose.HomeRotation * bounds.center;
                loose.View.transform.SetPositionAndRotation(loose.Home, loose.HomeRotation);
            }
        }

        public override void Tick(in PointerState pointer, float deltaTime)
        {
            if (_toy == null)
                return;

            if (pointer.Orbit && _held == null)
                Turn(-pointer.Delta.x * 0.4f);

            if (_joint != null)
                Sew(pointer, deltaTime);
            else
                Place(pointer, deltaTime);
        }

        private void Turn(float degrees)
        {
            _yaw += degrees;
            _toy.transform.localRotation = Quaternion.Euler(0f, _yaw, 0f);
        }

        // --------------------------------------------------------------------
        #region Placing

        private void Place(in PointerState pointer, float deltaTime)
        {
            float k = 1f - Mathf.Exp(-16f * deltaTime);
            if (_held == null)
            {
                foreach (LoosePart loose in _loose)
                    Approach(loose.View.transform, loose.Home, loose.HomeRotation, k);
                if (pointer.Down)
                    Grab(pointer.Position);
                return;
            }

            bool possible = _toy.Parts.ContainsKey(_held.Part.Parent);
            GetPlace(_held.Part, out Vector3 place, out Quaternion rotation);
            bool near = possible && Vector2.Distance(pointer.Position, SocketOnScreen(_held)) < Bench.Camera.pixelHeight * SNAP_PIXELS;

            if (near && !_snapped)
                Bench.Play(SfxId.Craft_Grab, 0.6f, 1.2f);
            _snapped = near;

            if (near)
            {
                // Прилегает, но ещё чуть отстоит — видно, куда встанет.
                Vector3 axis = _toy.transform.TransformDirection(_held.Part.JointAxis).normalized;
                Approach(_held.View.transform, place + axis * 0.12f, rotation, k);
            }
            else
            {
                Vector3 center = _held.View.FrontMesh.bounds.center;
                Vector3 hand = Bench.OnPlane(pointer.Position, _toy.transform.position - Bench.Camera.transform.forward * 1.1f, -Bench.Camera.transform.forward);
                Approach(_held.View.transform, hand - rotation * center, rotation, k);
            }

            if (possible)
                Bench.ShowMarker(_toy.transform.TransformPoint(_held.Part.JointPosition) - Bench.Camera.transform.forward * 0.9f, -Bench.Camera.transform.forward);

            if (!pointer.Up)
                return;

            Bench.HideMarker();
            LoosePart part = _held;
            _held = null;
            if (!near)
            {
                Bench.Play(SfxId.Craft_Drop);
                if (!possible)
                    SetHint("hint.assemble.parent");
                _loose.Add(part);
                return;
            }

            Attach(part);
        }

        private void Grab(Vector2 screen)
        {
            LoosePart best = null;
            float distance = Bench.Camera.pixelHeight * 0.11f;
            foreach (LoosePart loose in _loose)
            {
                Vector2 at = Bench.ToScreen(loose.View.transform.TransformPoint(loose.View.FrontMesh.bounds.center));
                float current = Vector2.Distance(at, screen);
                if (current >= distance)
                    continue;
                distance = current;
                best = loose;
            }

            if (best == null)
                return;

            _held = best;
            _snapped = false;
            _loose.Remove(best);
            Bench.Play(SfxId.Craft_Grab);
            SetHint("hint.assemble.place");
        }

        private void GetPlace(ToyPart part, out Vector3 position, out Quaternion rotation)
        {
            position = _toy.transform.TransformPoint(part.Position);
            rotation = _toy.transform.rotation * Quaternion.Euler(part.Rotation);
        }

        private Vector2 SocketOnScreen(LoosePart loose)
        {
            GetPlace(loose.Part, out Vector3 position, out Quaternion rotation);
            return Bench.ToScreen(position + rotation * loose.View.FrontMesh.bounds.center);
        }

        private void Attach(LoosePart loose)
        {
            Object.Destroy(loose.View.gameObject);
            _toy.AddPart(loose.Part);
            Physics.SyncTransforms();
            _sewing = loose.Part;
            _joint = _toy.Attach(loose.Part);
            _stitches = 0f;
            _sinceStitch = 0f;
            _speeds.Clear();
            _offsets = new float[_joint.Count];
            Bench.Play(SfxId.Craft_Attach);
            Bench.Hold(BenchTool.Needle);
            SetHint("hint.assemble.sew");

            // Не нашлось линии касания (странная модель) — часть просто держится, работа не должна встать.
            if (_joint.Count == 0)
                FinishJoint();
        }

        private static void Approach(Transform item, Vector3 position, Quaternion rotation, float k) =>
            item.SetPositionAndRotation(Vector3.Lerp(item.position, position, k), Quaternion.Slerp(item.rotation, rotation, k));

        #endregion

        // --------------------------------------------------------------------
        #region Joint

        // Водить можно как угодно: стежки ложатся по пройденному пути, а фигура поворачивается сама.
        private void Sew(in PointerState pointer, float deltaTime)
        {
            float travel = pointer.Pressed ? pointer.Delta.magnitude / Bench.Camera.pixelHeight / TRAVEL_PER_STITCH : 0f;
            float step = Mathf.Min(travel, STITCHES_PER_SECOND * deltaTime);
            int before = Mathf.FloorToInt(_stitches);
            _stitches = Mathf.Min(_joint.Count, _stitches + step);
            _sinceStitch += pointer.Pressed ? deltaTime : 0f;

            for (int i = before; i < Mathf.FloorToInt(_stitches); i++)
            {
                _speeds.Add(_sinceStitch);
                float average = Average(_speeds);
                _offsets[i] = Mathf.Clamp((_sinceStitch - average) / Mathf.Max(average, 0.02f), -1f, 1f) * 0.6f;
                _sinceStitch = 0f;
                Bench.Play(SfxId.Craft_Stitch, 1f, 0.95f + 0.15f * i / _joint.Count);
            }

            if (step > 0f)
            {
                _joint.Show(Mathf.Floor(_stitches), _offsets);
                Turn(360f * step / _joint.Count);
            }

            Vector3 seam = _toy.transform.TransformPoint(_sewing.JointPosition);
            Vector3 toCamera = -Bench.Camera.transform.forward;
            Vector3 hand = Bench.OnPlane(pointer.Position, seam + toCamera * 0.9f, toCamera);
            Vector3 lean = (toCamera * 0.7f + new Vector3(0.6f, 0.5f, 0f)).normalized;
            Bench.PlaceTool(BenchTool.Needle, hand, Quaternion.LookRotation(lean, Vector3.up));
            Bench.ShowThread(seam + toCamera * 0.45f, hand + lean * 0.95f, Bench.Catalog.GetThread(Session.State.Thread).Material, 0.2f);
            if (!pointer.Pressed)
                Bench.ShowMarker(seam + toCamera * 0.9f, toCamera);
            else
                Bench.HideMarker();

            if (_stitches >= _joint.Count)
                FinishJoint();
        }

        private void FinishJoint()
        {
            PartState state = Session.State.GetPart(_sewing.Id);
            state.Attached = true;
            state.Joint = new SeamRecord { Offsets = _offsets, Evenness = Evenness(_offsets) };
            _joint.Show(_joint.Count, _offsets);
            _joint = null;
            SaveProgress();
            _sewing = null;
            _yaw = 180f;
            Turn(0f);
            Bench.HideThread();
            Bench.HideMarker();
            Bench.Hold(BenchTool.None);
            Bench.Play(SfxId.Craft_SeamClosed);

            if (_loose.Count == 0)
            {
                Complete();
                return;
            }

            SetHint("hint.assemble.place");
            NotifyChanged();
        }

        private static float Evenness(float[] offsets)
        {
            if (offsets.Length == 0)
                return 1f;
            float sum = 0f;
            foreach (float offset in offsets)
                sum += Mathf.Abs(offset);
            return Mathf.Clamp01(1.05f - sum / offsets.Length);
        }

        private static float Average(List<float> values)
        {
            float sum = 0f;
            foreach (float value in values)
                sum += value;
            return sum / values.Count;
        }

        #endregion

        public override bool Guide(in PointerState current, out PointerState next)
        {
            next = default;
            if (IsDone || _toy == null)
                return false;

            if (_joint != null)
            {
                // Небольшие круги у шва.
                Vector2 seam = Bench.ToScreen(_toy.transform.TransformPoint(_sewing.JointPosition));
                float angle = _guideStep++ * 0.35f;
                next.Position = seam + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (Bench.Camera.pixelHeight * 0.05f);
                next.Pressed = true;
                return true;
            }

            if (_held != null)
            {
                next.Position = SocketOnScreen(_held);
                next.Pressed = !_snapped || Vector2.Distance(current.Position, next.Position) > 2f;
                return true;
            }

            LoosePart part = _loose.Find(loose => _toy.Parts.ContainsKey(loose.Part.Parent));
            if (part == null)
                return false;
            next.Position = Bench.ToScreen(part.View.transform.TransformPoint(part.View.FrontMesh.bounds.center));
            next.Pressed = Vector2.Distance(current.Position, next.Position) <= 2f;
            return true;
        }
    }
}
