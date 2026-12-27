using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Toys.View
{
    /// <summary>Накопитель процедурной сетки: кружки отверстий и трубки нитей.</summary>
    public sealed class MeshBuffer
    {
        private const int TUBE_SIDES = 6;

        private readonly List<Vector3> _vertices = new();
        private readonly List<Vector3> _normals = new();
        private readonly List<Vector2> _uv = new();
        private readonly List<int>[] _triangles;
        private readonly Vector3[] _path = new Vector3[PATH_POINTS];

        private const int PATH_POINTS = 8;

        public MeshBuffer(int submeshes)
        {
            _triangles = new List<int>[submeshes];
            for (int i = 0; i < submeshes; i++)
                _triangles[i] = new List<int>();
        }

        public void Clear()
        {
            _vertices.Clear();
            _normals.Clear();
            _uv.Clear();
            foreach (List<int> triangles in _triangles)
                triangles.Clear();
        }

        public void Apply(Mesh mesh)
        {
            mesh.Clear();
            mesh.indexFormat = _vertices.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            mesh.SetVertices(_vertices);
            mesh.SetNormals(_normals);
            mesh.SetUVs(0, _uv);
            mesh.subMeshCount = _triangles.Length;
            for (int i = 0; i < _triangles.Length; i++)
                mesh.SetTriangles(_triangles[i], i);
            mesh.RecalculateBounds();
        }

        public void AddDisc(int submesh, Vector3 center, Vector3 normal, float radius)
        {
            const int sides = 10;
            Vector3 x = Vector3.Cross(normal, Mathf.Abs(normal.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
            Vector3 y = Vector3.Cross(normal, x);
            int start = _vertices.Count;
            Add(center, normal, new Vector2(0.5f, 0.5f));
            for (int i = 0; i < sides; i++)
            {
                float angle = i * Mathf.PI * 2f / sides;
                Add(center + (x * Mathf.Cos(angle) + y * Mathf.Sin(angle)) * radius, normal, new Vector2(0f, 0f));
            }

            for (int i = 0; i < sides; i++)
                Triangle(submesh, start, start + 1 + i, start + 1 + (i + 1) % sides);
        }

        /// <summary>Нить дугой от a к b: control — куда выгибается середина.</summary>
        public void AddThread(int submesh, Vector3 a, Vector3 control, Vector3 b, float radius)
        {
            for (int i = 0; i < PATH_POINTS; i++)
            {
                float t = i / (PATH_POINTS - 1f);
                _path[i] = Vector3.Lerp(Vector3.Lerp(a, control, t), Vector3.Lerp(control, b, t), t);
            }

            AddTube(submesh, _path, PATH_POINTS, radius);
        }

        public void AddTube(int submesh, IReadOnlyList<Vector3> path, int count, float radius)
        {
            int start = _vertices.Count;
            Vector3 side = Vector3.zero;
            float length = 0f;

            for (int i = 0; i < count; i++)
            {
                Vector3 direction = (path[Mathf.Min(i + 1, count - 1)] - path[Mathf.Max(i - 1, 0)]).normalized;
                if (direction == Vector3.zero)
                    direction = Vector3.up;
                if (i == 0)
                    side = Vector3.Cross(direction, Mathf.Abs(direction.y) < 0.9f ? Vector3.up : Vector3.right);
                else
                    length += Vector3.Distance(path[i], path[i - 1]);

                side = Vector3.ProjectOnPlane(side, direction).normalized;
                Vector3 up = Vector3.Cross(direction, side);
                for (int k = 0; k <= TUBE_SIDES; k++)
                {
                    float angle = k * Mathf.PI * 2f / TUBE_SIDES;
                    Vector3 normal = side * Mathf.Cos(angle) + up * Mathf.Sin(angle);
                    Add(path[i] + normal * radius, normal, new Vector2(k / (float)TUBE_SIDES, length / (radius * 6f)));
                }
            }

            const int ring = TUBE_SIDES + 1;
            for (int i = 0; i < count - 1; i++)
            {
                for (int k = 0; k < TUBE_SIDES; k++)
                {
                    int p = start + i * ring + k;
                    Triangle(submesh, p, p + 1, p + ring);
                    Triangle(submesh, p + 1, p + ring + 1, p + ring);
                }
            }
        }

        private void Add(Vector3 position, Vector3 normal, Vector2 uv)
        {
            _vertices.Add(position);
            _normals.Add(normal);
            _uv.Add(uv);
        }

        private void Triangle(int submesh, int a, int b, int c)
        {
            _triangles[submesh].Add(a);
            _triangles[submesh].Add(b);
            _triangles[submesh].Add(c);
        }
    }
}
