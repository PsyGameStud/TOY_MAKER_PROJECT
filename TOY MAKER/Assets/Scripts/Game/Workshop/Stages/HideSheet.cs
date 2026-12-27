using System.Collections.Generic;
using Toys.Geometry;
using Toys.Model;
using UnityEngine;

namespace Game.Workshop.Stages
{
    /// <summary>Шкура на столе: неровный край и дырки на месте вырезанных деталей.</summary>
    internal sealed class HideSheet
    {
        private const int EDGE_POINTS = 72;
        private const float HALF_WIDTH = 3.15f;
        private const float HALF_HEIGHT = 2.25f;

        private readonly List<Vector2> _edge = new();
        private readonly List<Vector2[]> _cuts = new();
        private readonly Mesh _mesh = new() { name = "Hide" };

        public HideSheet(LeatherDefinition leather, Transform table, Vector2 center)
        {
            Leather = leather;
            Center = center;
            for (int i = 0; i < EDGE_POINTS; i++)
            {
                float angle = i * Mathf.PI * 2f / EDGE_POINTS;
                float cos = Mathf.Cos(angle), sin = Mathf.Sin(angle);
                // Скруглённый прямоугольник с неровностями, как у настоящей шкуры.
                float radius = Mathf.Pow(Mathf.Pow(Mathf.Abs(cos), 5f) + Mathf.Pow(Mathf.Abs(sin), 5f), -1f / 5f);
                radius *= 1f + 0.025f * Mathf.Sin(angle * 5f + 1.3f) + 0.018f * Mathf.Sin(angle * 11f);
                _edge.Add(center + new Vector2(cos * radius * HALF_WIDTH, sin * radius * HALF_HEIGHT));
            }

            BuildMesh();
            View = new GameObject($"Hide {leather.Id}");
            View.transform.SetParent(table, false);
            View.AddComponent<MeshFilter>().sharedMesh = _mesh;
            View.AddComponent<MeshRenderer>().sharedMaterials = new[] { leather.Face, leather.Inside };
        }

        public const float HEIGHT = 0.05f;

        public LeatherDefinition Leather { get; }
        public Vector2 Center { get; }
        public GameObject View { get; }

        public bool Contains(Vector2 point) => FlatPattern.Contains(_edge, point);

        /// <summary>Выкройка целиком на коже и не задевает вырезанное.</summary>
        public bool Fits(Vector2[] outline)
        {
            if (!Contains(outline[0]) || FlatPattern.Crosses(outline, _edge))
                return false;

            foreach (Vector2[] cut in _cuts)
            {
                if (FlatPattern.Overlap(outline, cut))
                    return false;
            }

            return true;
        }

        public bool FindFreePlace(FlatPattern pattern, out Vector2 position)
        {
            for (float y = HALF_HEIGHT; y >= -HALF_HEIGHT; y -= 0.15f)
            {
                for (float x = -HALF_WIDTH; x <= HALF_WIDTH; x += 0.15f)
                {
                    position = Center + new Vector2(x, y);
                    if (Fits(pattern.OutlineAt(position, pattern.Angle)))
                        return true;
                }
            }

            position = Center;
            return false;
        }

        /// <summary>Убрать кожу под выкройкой: сквозь дырку виден стол.</summary>
        public void Cut(FlatPattern pattern)
        {
            _cuts.Add(pattern.OutlineAt(pattern.Position, pattern.Angle));
            BuildMesh();
        }

        public void Dispose()
        {
            Object.Destroy(View);
            Object.Destroy(_mesh);
        }

        private void BuildMesh()
        {
            var vertices = new List<Vector3>();
            var uv = new List<Vector2>();
            List<int> top = PolygonTriangulator.Triangulate(_edge, _cuts);
            top.Reverse(); // сверху Unity видит обход по часовой стрелке

            AddTop(_edge);
            foreach (Vector2[] cut in _cuts)
                AddTop(cut);

            var rim = new List<int>();
            AddRim(_edge, true);
            foreach (Vector2[] cut in _cuts)
                AddRim(cut, false);

            _mesh.Clear();
            _mesh.SetVertices(vertices);
            _mesh.SetUVs(0, uv);
            _mesh.subMeshCount = 2;
            _mesh.SetTriangles(top, 0);
            _mesh.SetTriangles(rim, 1);
            _mesh.RecalculateNormals();
            _mesh.RecalculateTangents();
            _mesh.RecalculateBounds();
            return;

            void AddTop(IReadOnlyList<Vector2> outline)
            {
                foreach (Vector2 point in outline)
                {
                    vertices.Add(new Vector3(point.x, HEIGHT, point.y));
                    uv.Add(point);
                }
            }

            // Срез смотрит от кожи: у края — наружу, у дырки — внутрь неё.
            void AddRim(IReadOnlyList<Vector2> outline, bool outer)
            {
                int side = vertices.Count, count = outline.Count;
                foreach (Vector2 point in outline)
                {
                    vertices.Add(new Vector3(point.x, HEIGHT, point.y));
                    vertices.Add(new Vector3(point.x, 0f, point.y));
                    uv.Add(point);
                    uv.Add(point + new Vector2(0f, HEIGHT));
                }

                bool forward = PolygonTriangulator.SignedArea(outline) > 0f == outer;
                for (int i = 0; i < count; i++)
                {
                    int a = side + i * 2, b = side + (i + 1) % count * 2;
                    if (!forward)
                        (a, b) = (b, a);
                    rim.AddRange(new[] { a, b, a + 1, b, b + 1, a + 1 });
                }
            }
        }
    }
}
