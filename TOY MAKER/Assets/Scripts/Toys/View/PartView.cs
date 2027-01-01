using Toys.Geometry;
using Toys.Sewing;
using UnityEngine;

namespace Toys.View
{
    /// <summary>Материалы одной части.</summary>
    public struct PartMaterials
    {
        public Material Leather;
        public Material Inside;
        public Material Edge;
        /// <summary>Торец окрашен целиком.</summary>
        public bool EdgeDyed;
        public Material Hole;
        public Material Thread;
    }

    /// <summary>
    /// Часть игрушки на экране: две половины, отверстия и стежки. Свойства меняет работа за столом,
    /// сетка пересобирается один раз за кадр.
    /// </summary>
    public sealed class PartView : MonoBehaviour
    {
        public const float THICKNESS = 0.035f;
        public const float THREAD_RADIUS = 0.016f;
        private const float HOLE_RADIUS = 0.021f;
        private const float FLAT_GAP = 0.09f;

        private PieceView _front;
        private PieceView _back;
        private Mesh _stitchMesh;
        private readonly MeshBuffer _buffer = new(2);
        private MeshRenderer _frontRenderer, _backRenderer, _stitchRenderer;

        private float _closure;
        private float _overtight;
        private int _holes;
        private float _stitches;
        private float[] _offsets = System.Array.Empty<float>();
        private bool _dirty = true;
        private bool _cross;
        private Material _edge;
        private bool _edgeDyed;
        private EdgePaint _paint;
        private EdgeBand _band;
        private MeshRenderer _bandRenderer;

        public PartGeometry Geometry { get; private set; }

        public float Closure
        {
            get => _closure;
            set => Set(ref _closure, value);
        }

        public float Overtight
        {
            get => _overtight;
            set => Set(ref _overtight, value);
        }

        /// <summary>Сколько пар отверстий пробито.</summary>
        public int Holes
        {
            get => _holes;
            set
            {
                _dirty |= _holes != value;
                _holes = value;
            }
        }

        /// <summary>Сколько стежков проложено; дробная часть — стежок в процессе.</summary>
        public float Stitches
        {
            get => _stitches;
            set => Set(ref _stitches, value);
        }

        /// <summary>Стежки крестом: каждый второй ход нити идёт в соседнее отверстие.</summary>
        public bool Cross
        {
            get => _cross;
            set
            {
                _dirty |= _cross != value;
                _cross = value;
            }
        }

        public static PartView Create(string name, Transform parent, PartGeometry geometry)
        {
            var view = new GameObject(name).AddComponent<PartView>();
            view.transform.SetParent(parent, false);
            view.Geometry = geometry;
            view._front = new PieceView(geometry.Front, geometry.FrontOrder, 1f);
            view._back = new PieceView(geometry.Back, geometry.BackOrder, -1f);
            view._stitchMesh = new Mesh { name = "Stitches" };
            view._stitchMesh.MarkDynamic();
            view._frontRenderer = view.AddMesh("Front", view._front.Mesh);
            view._backRenderer = view.AddMesh("Back", view._back.Mesh);
            view._stitchRenderer = view.AddMesh("Stitches", view._stitchMesh);
            return view;
        }

        public void SetMaterials(PartMaterials materials)
        {
            _edge = materials.Edge;
            _edgeDyed = materials.EdgeDyed;
            var leather = new[] { materials.Leather, materials.Inside, _paint != null ? _paint.Material : _edge };
            _frontRenderer.sharedMaterials = leather;
            _backRenderer.sharedMaterials = leather;
            _stitchRenderer.sharedMaterials = new[] { materials.Hole, materials.Thread };
            if (_edgeDyed && _paint == null)
                ShowBand(_edge);
        }

        /// <summary>Торец, который красят участками. До первого мазка он весь одного цвета.</summary>
        public EdgePaint GetPaint(Material template)
        {
            if (_paint != null)
                return _paint;

            _paint = new EdgePaint(template);
            for (int i = 0; i < EdgePaint.COUNT; i++)
                _paint.Set(i, _edge, _edgeDyed);
            foreach (MeshRenderer piece in new[] { _frontRenderer, _backRenderer })
            {
                Material[] materials = piece.sharedMaterials;
                materials[2] = _paint.Material;
                piece.sharedMaterials = materials;
            }

            ShowBand(_paint.Material);
            return _paint;
        }

        /// <summary>Середина участка торца и направление наружу, в мире.</summary>
        public Vector3 EdgePoint(int cell, out Vector3 outward)
        {
            PieceView piece = cell < EdgePaint.SIDE ? _front : _back;
            Vector3 point = piece.EdgePoint((cell % EdgePaint.SIDE + 0.5f) / EdgePaint.SIDE, out outward);
            outward = transform.TransformDirection(outward);
            return transform.TransformPoint(point);
        }

        /// <summary>Показать готовый шов так, как он был сшит.</summary>
        public void ShowSewn(SeamRecord record)
        {
            Holes = Geometry.HoleCount;
            Stitches = Geometry.HoleCount;
            Closure = 1f;
            Overtight = record.Overtight;
            SetOffsets(record.Offsets);
        }

        /// <summary>Неровность стежков, -1..1 на каждый.</summary>
        public void SetOffsets(float[] offsets)
        {
            _offsets = offsets ?? System.Array.Empty<float>();
            _dirty = true;
        }

        /// <summary>Отверстие на лице или спинке, в координатах части.</summary>
        public Vector3 HolePosition(int index, bool front, out Vector3 normal)
        {
            Refresh();
            index %= Geometry.HoleCount;
            PieceView piece = front ? _front : _back;
            SurfacePoint point = front ? Geometry.FrontHoles[index] : Geometry.BackHoles[index];
            normal = point.Sample(piece.SurfaceNormals).normalized;
            Vector3 position = point.Sample(piece.Positions);

            // Кривой стежок уходит в сторону от своего места: видно и на плоской, и на готовой детали.
            if (index < _offsets.Length)
            {
                Vector3 outward = Geometry.Outward[index];
                Vector3 inward = -Vector3.ProjectOnPlane(outward, normal).normalized;
                position += inward * (_offsets[index] * 0.045f * (front ? 1f : -0.6f));
            }

            return position;
        }

        /// <summary>Лицевая поверхность собранной части для коллайдера и примерки деталей.</summary>
        public Mesh FrontMesh => _front.Mesh;
        public Mesh BackMesh => _back.Mesh;

        /// <summary>Пересобрать сейчас, не дожидаясь конца кадра.</summary>
        public void Refresh()
        {
            if (!_dirty)
                return;

            _dirty = false;
            _front.Update(_closure, _overtight, FLAT_GAP, THICKNESS);
            _back.Update(_closure, _overtight, FLAT_GAP, THICKNESS);
            _band?.Update(_front, _back, _paint);
            BuildStitches();
        }

        private void LateUpdate()
        {
            Refresh();
            if (_paint != null && _paint.Tick(Time.deltaTime))
                _band.Update(_front, _back, _paint);
        }

        private void ShowBand(Material material)
        {
            if (_band == null)
            {
                _band = new EdgeBand();
                _bandRenderer = AddMesh("Edge Band", _band.Mesh);
                _dirty = true;
            }

            _bandRenderer.sharedMaterial = material;
        }

        private void OnDestroy()
        {
            _front?.Dispose();
            _back?.Dispose();
            _paint?.Dispose();
            _band?.Dispose();
            if (_stitchMesh != null)
                Destroy(_stitchMesh);
        }

        private void BuildStitches()
        {
            _buffer.Clear();
            int count = Geometry.HoleCount;

            for (int i = 0; i < Mathf.Min(_holes, count); i++)
            {
                AddHole(i, true);
                AddHole(i, false);
            }

            int whole = Mathf.Min(Mathf.FloorToInt(_stitches), count);
            for (int i = 0; i < whole; i++)
                AddStitch(i, 1f);
            if (whole < count && _stitches > whole)
                AddStitch(whole, _stitches - whole);

            _buffer.Apply(_stitchMesh);
        }

        private void AddHole(int index, bool front)
        {
            Vector3 position = HolePosition(index, front, out Vector3 normal);
            _buffer.AddDisc(0, position + normal * 0.004f, normal, HOLE_RADIUS);
        }

        // Стежок «через край»: из отверстия на лице, вокруг торца, в отверстие на спинке.
        private void AddStitch(int index, float progress)
        {
            if (!_cross)
            {
                AddThread(index, index, progress);
                return;
            }

            AddThread(index, index + 1, Mathf.Clamp01(progress * 2f));
            if (progress > 0.5f)
                AddThread(index + 1, index, progress * 2f - 1f);
        }

        private void AddThread(int from, int to, float progress)
        {
            Vector3 a = HolePosition(from, true, out Vector3 normalA) + normalA * (THREAD_RADIUS * 0.4f);
            Vector3 b = HolePosition(to, false, out Vector3 normalB) + normalB * (THREAD_RADIUS * 0.4f);
            from %= Geometry.HoleCount;
            to %= Geometry.HoleCount;
            Vector3 outward = (Geometry.Outward[from] + Geometry.Outward[to]) * 0.5f;

            // Нить огибает торец; свободная — лежит петлёй, затянутая — прижата.
            Vector3 edge = (Geometry.FrontEdges[from].Sample(_front.Positions) + Geometry.BackEdges[to].Sample(_back.Positions)) * 0.5f;
            float slack = THREAD_RADIUS * 1.5f + 0.06f * (1f - Mathf.Clamp01(_closure * 1.9f));
            Vector3 control = (edge + outward * slack) * 2f - (a + b) * 0.5f;
            if (progress < 1f)
            {
                b = Vector3.Lerp(a, b, progress);
                control = Vector3.Lerp(a, control, progress);
            }

            _buffer.AddThread(1, a, control, b, THREAD_RADIUS);
        }

        private MeshRenderer AddMesh(string childName, Mesh mesh)
        {
            var child = new GameObject(childName);
            child.transform.SetParent(transform, false);
            child.AddComponent<MeshFilter>().sharedMesh = mesh;
            return child.AddComponent<MeshRenderer>();
        }

        private void Set(ref float field, float value)
        {
            if (Mathf.Approximately(field, value))
                return;
            field = value;
            _dirty = true;
        }
    }
}
