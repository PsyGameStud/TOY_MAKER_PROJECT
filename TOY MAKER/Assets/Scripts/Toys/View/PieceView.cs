using Toys.Geometry;
using UnityEngine;

namespace Toys.View
{
    /// <summary>
    /// Кожаная половина части: лицевая сторона, бахтарма и торец с толщиной.
    /// Плоский вид переходит в объёмный по вершинам, волной от начала шва.
    /// </summary>
    internal sealed class PieceView
    {
        private const float WAVE = 0.9f;

        private readonly PieceGeometry _geometry;
        private readonly float[] _order;
        private readonly float[] _edgeWeight;
        private readonly float[] _flange;
        private readonly float _side;
        private readonly Mesh _mesh;

        private readonly Vector3[] _vertices;
        private readonly Vector3[] _normals;

        /// <summary>Текущее положение лицевой поверхности и её нормали.</summary>
        public readonly Vector3[] Positions;
        public readonly Vector3[] SurfaceNormals;

        public Mesh Mesh => _mesh;
        public PieceGeometry Geometry => _geometry;

        /// <param name="side">+1 — лицо (смотрит в +Z), -1 — спинка.</param>
        public PieceView(PieceGeometry geometry, float[] order, float side)
        {
            _geometry = geometry;
            _order = order;
            _side = side;

            int count = geometry.VertexCount, edge = geometry.Boundary.Length;
            Positions = new Vector3[count];
            SurfaceNormals = new Vector3[count];
            _vertices = new Vector3[count * 2 + (edge + 1) * 2];
            _normals = new Vector3[_vertices.Length];
            EdgeWeights(geometry, out _edgeWeight, out _flange);

            _mesh = new Mesh { name = "Leather Piece" };
            _mesh.MarkDynamic();
            _mesh.vertices = _vertices;
            _mesh.uv = BuildUv(geometry);
            BuildTriangles();
        }

        public void Dispose() => Object.Destroy(_mesh);

        /// <param name="closure">0 — плоская деталь, 1 — собранный объём.</param>
        /// <param name="gap">Расстояние между плоскими половинами.</param>
        public void Update(float closure, float overtight, float gap, float thickness)
        {
            int count = _geometry.VertexCount;
            var flatNormal = new Vector3(0f, 0f, _side);

            for (int i = 0; i < count; i++)
            {
                float t = LocalClosure(closure, _order[i]);
                Vector2 pattern = _geometry.Pattern[i];
                var flat = new Vector3(pattern.x, pattern.y, _side * (gap * 0.5f + thickness));
                Vector3 formed = _geometry.Formed[i];
                Vector3 normal = _geometry.Normals[i];

                // У края половины сложены плашмя, бахтармой друг к другу: снаружи остаётся видимый торец.
                formed.z = Mathf.Lerp(formed.z, _side * thickness, _flange[i]);
                normal = Vector3.Slerp(normal, flatNormal, _flange[i] * 0.85f);

                // Перетянутый шов собирает край мелкими складками.
                if (overtight > 0f)
                    formed += normal * (Mathf.Sin(_order[i] * 95f) * _edgeWeight[i] * overtight * 0.045f);

                Positions[i] = Vector3.Lerp(flat, formed, t);
                SurfaceNormals[i] = Vector3.Slerp(flatNormal, normal, t).normalized;
            }

            for (int i = 0; i < count; i++)
            {
                _vertices[i] = Positions[i];
                _normals[i] = SurfaceNormals[i];
                _vertices[count + i] = Positions[i] - SurfaceNormals[i] * thickness;
                _normals[count + i] = -SurfaceNormals[i];
            }

            int edgeStart = count * 2, edge = _geometry.Boundary.Length;
            for (int i = 0; i <= edge; i++)
            {
                int current = _geometry.Boundary[i % edge];
                Vector3 along = Positions[_geometry.Boundary[(i + 1) % edge]] - Positions[_geometry.Boundary[(i + edge - 1) % edge]];
                Vector3 outward = Vector3.Cross(along, SurfaceNormals[current]).normalized * _side;
                _vertices[edgeStart + i * 2] = _vertices[current];
                _vertices[edgeStart + i * 2 + 1] = _vertices[count + current];
                _normals[edgeStart + i * 2] = outward;
                _normals[edgeStart + i * 2 + 1] = outward;
            }

            _mesh.vertices = _vertices;
            _mesh.normals = _normals;
            _mesh.RecalculateBounds();
            _mesh.RecalculateTangents();
        }

        private static float LocalClosure(float closure, float order) =>
            Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((closure * (1f + WAVE) - order * WAVE)));

        private void BuildTriangles()
        {
            int count = _geometry.VertexCount, edge = _geometry.Boundary.Length;
            int[] outer = _geometry.Triangles;
            var inner = new int[outer.Length];
            for (int i = 0; i < outer.Length; i += 3)
            {
                inner[i] = outer[i] + count;
                inner[i + 1] = outer[i + 2] + count;
                inner[i + 2] = outer[i + 1] + count;
            }

            var rim = new int[edge * 6];
            int start = count * 2;
            for (int i = 0; i < edge; i++)
            {
                int a = start + i * 2, b = a + 2, k = i * 6;
                bool flip = _side < 0f;
                rim[k] = a;
                rim[k + 1] = flip ? b : a + 1;
                rim[k + 2] = flip ? a + 1 : b;
                rim[k + 3] = b;
                rim[k + 4] = flip ? b + 1 : a + 1;
                rim[k + 5] = flip ? a + 1 : b + 1;
            }

            _mesh.subMeshCount = 3;
            _mesh.SetTriangles(outer, 0);
            _mesh.SetTriangles(inner, 1);
            _mesh.SetTriangles(rim, 2);
        }

        /// <summary>Середина торца на доле края 0..1, в координатах части.</summary>
        public Vector3 EdgePoint(float along, out Vector3 outward)
        {
            int index = _geometry.FindEdge(along, out float t);
            int a = _geometry.VertexCount * 2 + index * 2, b = a + 2;
            outward = Vector3.Slerp(_normals[a], _normals[b], t).normalized;
            return Vector3.Lerp(_vertices[a] + _vertices[a + 1], _vertices[b] + _vertices[b + 1], t) * 0.5f;
        }

        private Vector2[] BuildUv(PieceGeometry geometry)
        {
            int count = geometry.VertexCount, edge = geometry.Boundary.Length;
            var uv = new Vector2[count * 2 + (edge + 1) * 2];
            for (int i = 0; i < count; i++)
                uv[i] = uv[count + i] = geometry.Pattern[i];

            // Торец — строка текстуры краски (EdgePaint): нижняя у лица, верхняя у спинки.
            float row = _side > 0f ? 0.25f : 0.75f;
            for (int i = 0; i <= edge; i++)
                uv[count * 2 + i * 2] = uv[count * 2 + i * 2 + 1] = new Vector2(geometry.Along[i], row);

            return uv;
        }

        private static void EdgeWeights(PieceGeometry geometry, out float[] pucker, out float[] flange)
        {
            pucker = new float[geometry.VertexCount];
            flange = new float[geometry.VertexCount];
            for (int i = 0; i < pucker.Length; i++)
            {
                float nearest = float.MaxValue;
                foreach (int edge in geometry.Boundary)
                    nearest = Mathf.Min(nearest, (geometry.Pattern[edge] - geometry.Pattern[i]).sqrMagnitude);
                float distance = Mathf.Sqrt(nearest);
                // Сам край закреплён стежками — складки идут рядом с ним.
                pucker[i] = Mathf.Clamp01(distance / 0.08f) * Mathf.Clamp01(1f - (distance - 0.1f) / 0.25f);
                flange[i] = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.03f, 0.2f, distance));
            }
        }
    }
}
