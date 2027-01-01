using Toys.Geometry;
using UnityEngine;

namespace Toys.View
{
    /// <summary>
    /// Полоска краски, которая заходит с торца на лицо и спинку: без неё окраску видно только сбоку.
    /// Ширина растёт вместе с тем, как участок впитывает краску.
    /// </summary>
    internal sealed class EdgeBand
    {
        private const float WIDTH = 0.15f;
        private const float LIFT = 0.0025f;
        private const int PER_CELL = 2;
        private const int SAMPLES = EdgePaint.SIDE * PER_CELL;
        private const int ROWS = PieceGeometry.STRIP_ROWS;
        private const int RING = (SAMPLES + 1) * ROWS;

        private readonly Mesh _mesh;
        private readonly Vector3[] _vertices = new Vector3[RING * 2];
        private readonly Vector3[] _normals = new Vector3[RING * 2];
        private readonly Vector3[] _row = new Vector3[ROWS];
        private readonly float[] _ragged = new float[SAMPLES + 1];

        public Mesh Mesh => _mesh;

        public EdgeBand()
        {
            _mesh = new Mesh { name = "Edge Band" };
            _mesh.MarkDynamic();

            // Рука не чертит по линейке: край краски чуть неровный.
            for (int i = 0; i <= SAMPLES; i++)
                _ragged[i] = Mathf.Lerp(0.86f, 1.04f, Mathf.PerlinNoise(i % SAMPLES * 0.17f, 0.5f));

            var uv = new Vector2[_vertices.Length];
            var triangles = new int[SAMPLES * (ROWS - 1) * 12];
            int k = 0;
            for (int side = 0; side < 2; side++)
            {
                for (int i = 0; i <= SAMPLES; i++)
                {
                    for (int row = 0; row < ROWS; row++)
                    {
                        int a = side * RING + i * ROWS + row, b = a + ROWS;
                        uv[a] = new Vector2(i / (float)SAMPLES, side == 0 ? 0.25f : 0.75f);
                        if (i == SAMPLES || row == ROWS - 1)
                            continue;
                        bool flip = side == 1;
                        triangles[k++] = a;
                        triangles[k++] = flip ? a + 1 : b;
                        triangles[k++] = flip ? b : a + 1;
                        triangles[k++] = a + 1;
                        triangles[k++] = flip ? b + 1 : b;
                        triangles[k++] = flip ? b : b + 1;
                    }
                }
            }

            _mesh.vertices = _vertices;
            _mesh.uv = uv;
            _mesh.triangles = triangles;
        }

        /// <param name="paint">Сколько краски на каждом участке; null — окрашено всё.</param>
        public void Update(PieceView front, PieceView back, EdgePaint paint)
        {
            Fill(front, 0, paint);
            Fill(back, 1, paint);
            _mesh.vertices = _vertices;
            _mesh.normals = _normals;
            _mesh.RecalculateBounds();
        }

        private void Fill(PieceView piece, int side, EdgePaint paint)
        {
            SurfacePoint[] strip = piece.Geometry.GetEdgeStrip(SAMPLES, WIDTH);
            for (int i = 0; i <= SAMPLES; i++)
            {
                int from = i % SAMPLES * ROWS;
                float amount = (paint?.GetAmount(side, i / (float)PER_CELL) ?? 1f) * _ragged[i];
                for (int row = 0; row < ROWS; row++)
                    _row[row] = strip[from + row].Sample(piece.Positions);

                for (int row = 0; row < ROWS; row++)
                {
                    float at = Mathf.Min(row * amount, ROWS - 1.001f);
                    int index = (int)at, vertex = side * RING + i * ROWS + row;
                    Vector3 normal = strip[from + row].Sample(piece.SurfaceNormals).normalized;
                    _vertices[vertex] = Vector3.Lerp(_row[index], _row[index + 1], at - index) + normal * LIFT;
                    _normals[vertex] = normal;
                }
            }
        }

        public void Dispose() => Object.Destroy(_mesh);
    }
}
