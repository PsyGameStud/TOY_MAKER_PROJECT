using System.Collections.Generic;
using Core.Services.Configurations.Audio;
using Toys.Model;
using Toys.View;
using UnityEngine;

namespace Game.Workshop.Stages
{
    /// <summary>Отверстия: вилочный пробойник ставят на метку и бьют. Один удар — сразу несколько отверстий.</summary>
    public sealed class PunchStage : CraftStage
    {
        private const int TEETH = 5;
        private const float TOLERANCE = 0.42f;
        private const float STRIKE_TIME = 0.13f;
        private const float FIT_SIZE = 3.4f;

        private List<string> _patterns;
        private int _index;
        private PartView _piece;
        private float[] _offsets;
        private int _punched;
        private float _strike = -1f;
        private bool _leaving;

        public override string Id => "punch";
        public override float Progress => _patterns == null ? 0f : (_index + (_piece != null ? _punched / (float)_piece.Geometry.HoleCount : 0f)) / _patterns.Count;

        protected override void Enter()
        {
            _patterns = Session.Blueprint.GetPatterns();
            Bench.LookAtTable();
            Bench.Hold(BenchTool.Punch);
            SetHint("hint.punch");
            while (_index < _patterns.Count && Session.State.GetPattern(_patterns[_index]).Holes.Length > 0)
                _index++;

            if (_index < _patterns.Count)
                NextPiece();
            else
                Complete();
        }

        protected override void Exit()
        {
            Bench.HideMarker();
            Bench.Hold(BenchTool.None);
            if (_piece != null)
                Object.Destroy(_piece.gameObject);
        }

        private void NextPiece()
        {
            ToyPart part = Session.Blueprint.GetPatternPart(_patterns[_index]);
            _piece = ToyView.CreatePart(Bench.Table, Session.Blueprint, part, Session.State, Bench.Catalog);
            _offsets = new float[_piece.Geometry.HoleCount];
            _punched = 0;
            _leaving = false;

            Bounds bounds = PartBounds(_piece);
            float scale = Mathf.Min(1.9f, FIT_SIZE / Mathf.Max(bounds.size.x, bounds.size.y));
            Quaternion rotation = Bench.Table.rotation * Quaternion.LookRotation(Vector3.up, Vector3.forward);
            _piece.transform.SetPositionAndRotation(Bench.TablePoint(new Vector2(5.5f, 1f), 0.4f), rotation);
            _piece.transform.localScale = Vector3.one * scale;
            Workbench.Move(_piece.transform, Bench.TablePoint(Vector2.zero, 0.09f) - rotation * bounds.center * scale, rotation, scale, 0.45f);
        }

        internal static Bounds PartBounds(PartView part)
        {
            part.Refresh();
            Bounds bounds = part.FrontMesh.bounds;
            bounds.Encapsulate(part.BackMesh.bounds);
            return bounds;
        }

        public override void Tick(in PointerState pointer, float deltaTime)
        {
            if (_piece == null || _leaving)
                return;

            Vector3 target = Target(out Vector3 along);
            Vector3 normal = Bench.Table.up;
            Vector3 hand = Bench.OnPlane(pointer.Position, target, normal);
            Quaternion rotation = Quaternion.LookRotation(Vector3.Cross(along, normal), normal);
            float scale = _piece.transform.localScale.x;
            Bench.GetTool(BenchTool.Punch).localScale = Vector3.one * scale;

            // Рядом с меткой пробойник чуть притягивается: целиться приятно, но рука остаётся видна.
            float distance = Vector3.Distance(hand, target) / scale;
            if (distance < TOLERANCE)
                hand = Vector3.Lerp(hand, target, 0.55f);

            if (_strike >= 0f)
            {
                _strike += deltaTime;
                float lift = Mathf.Max(0f, 1f - _strike / STRIKE_TIME * 1.6f);
                Bench.PlaceTool(BenchTool.Punch, target + normal * (lift * 0.5f), rotation);
                if (_strike >= STRIKE_TIME)
                    Strike();
                return;
            }

            Bench.PlaceTool(BenchTool.Punch, hand + normal * 0.5f, rotation);
            Bench.ShowMarker(target + normal * 0.01f, normal);

            if (!pointer.Down)
                return;

            if (distance > TOLERANCE)
            {
                Bench.Play(SfxId.UI_Error, 0.5f);
                return;
            }

            // Насколько мимо — туда и сместятся отверстия.
            float side = Vector3.Dot(Bench.OnPlane(pointer.Position, target, normal) - target, Vector3.Cross(along, normal)) / scale;
            float offset = Mathf.Clamp(side / TOLERANCE, -1f, 1f) * 0.6f;
            for (int i = _punched; i < Mathf.Min(_punched + TEETH, _offsets.Length); i++)
                _offsets[i] = offset;
            _strike = 0f;
            Bench.HideMarker();
        }

        private void Strike()
        {
            _strike = -1f;
            _punched = Mathf.Min(_punched + TEETH, _offsets.Length);
            _piece.SetOffsets(_offsets);
            _piece.Holes = _punched;
            Bench.Play(SfxId.Craft_Punch);

            if (_punched < _offsets.Length)
                return;

            Session.State.GetPattern(_patterns[_index]).Holes = _offsets;
            _leaving = true;
            PartView piece = _piece;
            Workbench.Move(piece.transform, Bench.TablePoint(new Vector2(-6.5f, 1f), 0.4f), piece.transform.rotation, piece.transform.localScale.x, 0.45f)
                .OnComplete(() => Object.Destroy(piece.gameObject));
            _piece = null;
            _index++;
            SaveProgress();
            Bench.Play(SfxId.Craft_CutDone, 0.6f);

            if (_index < _patterns.Count)
                NextPiece();
            else
                Complete();
        }

        private Vector3 Target(out Vector3 along)
        {
            int last = Mathf.Min(_punched + TEETH, _piece.Geometry.HoleCount) - 1;
            Vector3 a = Hole(_punched), b = Hole(last);
            along = last > _punched ? (b - a).normalized : (Hole(_punched + 1) - a).normalized;

            Vector3 sum = Vector3.zero;
            for (int i = _punched; i <= last; i++)
                sum += Hole(i);
            return sum / (last - _punched + 1);
        }

        private Vector3 Hole(int index) => _piece.transform.TransformPoint(_piece.HolePosition(index, true, out _));

        public override bool Guide(in PointerState current, out PointerState next)
        {
            next = default;
            if (_piece == null || _leaving || _strike >= 0f)
                return false;

            next.Position = Bench.ToScreen(Target(out _));
            next.Pressed = !current.Pressed && Vector2.Distance(current.Position, next.Position) <= 2f;
            return true;
        }
    }
}
