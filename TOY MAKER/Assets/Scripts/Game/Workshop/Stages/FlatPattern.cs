using System.Collections.Generic;
using Toys.Geometry;
using UnityEngine;

namespace Game.Workshop.Stages
{
    /// <summary>Плоская выкройка на столе: контур и сетка в координатах стола (XZ), место и поворот.</summary>
    internal sealed class FlatPattern
    {
        private readonly Vector2[] _outline;

        public Vector2 Position;
        public float Angle;

        public FlatPattern(string id, PieceGeometry piece, Transform parent, Material material)
        {
            Id = id;
            _outline = new Vector2[piece.Boundary.Length];
            for (int i = 0; i < _outline.Length; i++)
                _outline[i] = ToTable(piece.Pattern[piece.Boundary[i]]);

            var vertices = new Vector3[piece.VertexCount];
            for (int i = 0; i < vertices.Length; i++)
            {
                Vector2 point = ToTable(piece.Pattern[i]);
                vertices[i] = new Vector3(point.x, 0f, point.y);
            }

            Mesh = new Mesh { name = $"Pattern {id}", vertices = vertices, uv = piece.Pattern, triangles = piece.Triangles };
            Mesh.RecalculateNormals();
            Mesh.RecalculateTangents();
            Mesh.RecalculateBounds();
            View = CreateView($"Pattern {id}", parent, material);
        }

        public string Id { get; }
        public Mesh Mesh { get; }
        public GameObject View { get; }
        public int PointCount => _outline.Length;

        /// <summary>Точка выкройки детали → точка на столе: деталь лежит лицом вверх.</summary>
        public static Vector2 ToTable(Vector2 pattern) => new(-pattern.x, pattern.y);

        private GameObject CreateView(string name, Transform parent, Material material)
        {
            var view = new GameObject(name);
            view.transform.SetParent(parent, false);
            view.AddComponent<MeshFilter>().sharedMesh = Mesh;
            view.AddComponent<MeshRenderer>().sharedMaterial = material;
            return view;
        }

        /// <summary>Точка контура на столе с учётом места и поворота.</summary>
        public Vector2 Point(int index) => Transform(_outline[index % _outline.Length], Position, Angle);

        public Vector2[] OutlineAt(Vector2 position, float angle)
        {
            var points = new Vector2[_outline.Length];
            for (int i = 0; i < points.Length; i++)
                points[i] = Transform(_outline[i], position, angle);
            return points;
        }

        public void Dispose()
        {
            Object.Destroy(View);
            Object.Destroy(Mesh);
        }

        private static Vector2 Transform(Vector2 point, Vector2 position, float angle)
        {
            float radians = angle * Mathf.Deg2Rad, cos = Mathf.Cos(radians), sin = Mathf.Sin(radians);
            return position + new Vector2(point.x * cos + point.y * sin, -point.x * sin + point.y * cos);
        }

        // --------------------------------------------------------------------

        public static bool Contains(IReadOnlyList<Vector2> polygon, Vector2 point)
        {
            bool inside = false;
            for (int i = 0, j = polygon.Count - 1; i < polygon.Count; j = i++)
            {
                Vector2 a = polygon[i], b = polygon[j];
                if (a.y > point.y != b.y > point.y && point.x < (b.x - a.x) * (point.y - a.y) / (b.y - a.y) + a.x)
                    inside = !inside;
            }

            return inside;
        }

        public static bool Overlap(IReadOnlyList<Vector2> a, IReadOnlyList<Vector2> b) =>
            Contains(b, a[0]) || Contains(a, b[0]) || Crosses(a, b);

        public static bool Crosses(IReadOnlyList<Vector2> a, IReadOnlyList<Vector2> b)
        {
            for (int i = 0, j = a.Count - 1; i < a.Count; j = i++)
            {
                for (int k = 0, l = b.Count - 1; k < b.Count; l = k++)
                {
                    if (PolygonTriangulator.Crosses(a[j], a[i], b[l], b[k]))
                        return true;
                }
            }

            return false;
        }
    }
}
