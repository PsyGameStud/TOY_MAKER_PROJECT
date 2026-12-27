using System;
using System.Collections.Generic;
using UnityEngine;

namespace Toys.Geometry
{
    /// <summary>
    /// Одна деталь выкройки в двух видах: объёмном (вершины модели) и плоском (UV модели — настоящий размер детали).
    /// Плоский вид лежит в плоскости XY части. Край детали — один замкнутый контур.
    /// </summary>
    public sealed class PieceGeometry
    {
        private const float WELD = 0.0005f;

        public Vector3[] Formed { get; private set; }
        public Vector3[] Normals { get; private set; }
        public Vector2[] Pattern { get; private set; }
        public int[] Triangles { get; private set; }

        /// <summary>Вершины края по порядку, против часовой стрелки на плоской детали.</summary>
        public int[] Boundary { get; private set; }

        public int VertexCount => Formed.Length;

        /// <param name="mesh">Половина части: Read/Write включён, UV — плоская выкройка.</param>
        public static PieceGeometry FromMesh(Mesh mesh)
        {
            Vector3[] sourceVertices = mesh.vertices;
            Vector2[] sourceUv = mesh.uv;
            int[] sourceTriangles = mesh.triangles;

            if (sourceUv.Length != sourceVertices.Length)
                throw new ArgumentException($"[PieceGeometry] Mesh '{mesh.name}' has no UVs — the flat pattern is stored there.");

            // Импорт дублирует вершины на разных нормалях; для края они должны быть одной вершиной.
            var remap = new int[sourceVertices.Length];
            var lookup = new Dictionary<Vector3Int, int>();
            var formed = new List<Vector3>();
            var pattern = new List<Vector2>();
            for (int i = 0; i < sourceVertices.Length; i++)
            {
                Vector3Int key = Vector3Int.RoundToInt(sourceVertices[i] / WELD);
                if (!lookup.TryGetValue(key, out int index))
                {
                    index = formed.Count;
                    lookup.Add(key, index);
                    formed.Add(sourceVertices[i]);
                    pattern.Add(sourceUv[i]);
                }

                remap[i] = index;
            }

            var triangles = new int[sourceTriangles.Length];
            for (int i = 0; i < triangles.Length; i++)
                triangles[i] = remap[sourceTriangles[i]];

            return Create(formed.ToArray(), pattern.ToArray(), triangles, mesh.name);
        }

        public static PieceGeometry Create(Vector3[] formed, Vector2[] pattern, int[] triangles, string name = "piece")
        {
            var piece = new PieceGeometry
            {
                Formed = formed,
                Pattern = AlignPattern(formed, pattern),
                Triangles = triangles,
                Normals = ComputeNormals(formed, triangles),
            };
            piece.Boundary = FindBoundary(triangles, name);
            if (SignedArea(piece.Pattern, piece.Boundary) < 0f)
                Array.Reverse(piece.Boundary);

            return piece;
        }

        /// <summary>Точка внутри детали, привязанная к её треугольнику: живёт и на плоском, и на объёмном виде.</summary>
        public SurfacePoint Locate(Vector2 pattern)
        {
            int best = 0;
            float bestOutside = float.MaxValue;
            Vector3 bestWeights = default;

            for (int i = 0; i < Triangles.Length; i += 3)
            {
                Vector3 weights = Barycentric(pattern, Pattern[Triangles[i]], Pattern[Triangles[i + 1]], Pattern[Triangles[i + 2]]);
                float outside = Mathf.Max(0f, -Mathf.Min(weights.x, Mathf.Min(weights.y, weights.z)));
                if (outside >= bestOutside)
                    continue;

                best = i;
                bestOutside = outside;
                bestWeights = weights;
                if (outside <= 0f)
                    break;
            }

            if (bestOutside > 0f)
            {
                bestWeights = Vector3.Max(bestWeights, Vector3.zero);
                bestWeights /= bestWeights.x + bestWeights.y + bestWeights.z;
            }

            return new SurfacePoint(Triangles[best], Triangles[best + 1], Triangles[best + 2], bestWeights);
        }

        // Импорт из Blender отражает X: плоский вид возвращаем в те же оси, что и объёмный.
        private static Vector2[] AlignPattern(Vector3[] formed, Vector2[] pattern)
        {
            float x = 0f, y = 0f;
            Vector3 centerF = Average(formed);
            Vector2 centerP = Average(pattern);
            for (int i = 0; i < formed.Length; i++)
            {
                x += (formed[i].x - centerF.x) * (pattern[i].x - centerP.x);
                y += (formed[i].y - centerF.y) * (pattern[i].y - centerP.y);
            }

            var scale = new Vector2(x < 0f ? -1f : 1f, y < 0f ? -1f : 1f);
            var result = new Vector2[pattern.Length];
            for (int i = 0; i < result.Length; i++)
                result[i] = Vector2.Scale(pattern[i], scale);

            return result;
        }

        private static int[] FindBoundary(int[] triangles, string name)
        {
            var edges = new HashSet<(int, int)>();
            for (int i = 0; i < triangles.Length; i += 3)
            {
                for (int k = 0; k < 3; k++)
                    edges.Add((triangles[i + k], triangles[i + (k + 1) % 3]));
            }

            var next = new Dictionary<int, int>();
            foreach ((int a, int b) in edges)
            {
                if (edges.Contains((b, a)))
                    continue;

                if (!next.TryAdd(a, b))
                    throw new ArgumentException($"[PieceGeometry] '{name}': the edge touches itself.");
            }

            if (next.Count < 3)
                throw new ArgumentException($"[PieceGeometry] '{name}' has no open edge — nothing to sew.");

            var loop = new List<int>();
            int start = triangles[0];
            foreach (int key in next.Keys)
            {
                start = key;
                break;
            }

            int current = start;
            do
            {
                loop.Add(current);
                current = next[current];
            } while (current != start && loop.Count <= next.Count);

            if (loop.Count != next.Count)
                throw new ArgumentException($"[PieceGeometry] '{name}' must have exactly one edge loop: a piece without holes.");

            return loop.ToArray();
        }

        private static Vector3[] ComputeNormals(Vector3[] vertices, int[] triangles)
        {
            var normals = new Vector3[vertices.Length];
            for (int i = 0; i < triangles.Length; i += 3)
            {
                int a = triangles[i], b = triangles[i + 1], c = triangles[i + 2];
                Vector3 normal = Vector3.Cross(vertices[b] - vertices[a], vertices[c] - vertices[a]);
                normals[a] += normal;
                normals[b] += normal;
                normals[c] += normal;
            }

            for (int i = 0; i < normals.Length; i++)
                normals[i] = normals[i].normalized;

            return normals;
        }

        private static float SignedArea(Vector2[] points, int[] loop)
        {
            float area = 0f;
            for (int i = 0; i < loop.Length; i++)
            {
                Vector2 a = points[loop[i]], b = points[loop[(i + 1) % loop.Length]];
                area += a.x * b.y - b.x * a.y;
            }

            return area * 0.5f;
        }

        private static Vector3 Barycentric(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            float area = Cross(b - a, c - a);
            if (Mathf.Abs(area) < 1e-10f)
                return new Vector3(-1f, -1f, -1f);

            float u = Cross(b - p, c - p) / area;
            float v = Cross(c - p, a - p) / area;
            return new Vector3(u, v, 1f - u - v);
        }

        private static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;

        private static Vector3 Average(Vector3[] values)
        {
            Vector3 sum = Vector3.zero;
            foreach (Vector3 value in values)
                sum += value;
            return sum / values.Length;
        }

        private static Vector2 Average(Vector2[] values)
        {
            Vector2 sum = Vector2.zero;
            foreach (Vector2 value in values)
                sum += value;
            return sum / values.Length;
        }
    }

    /// <summary>Точка на детали: треугольник и веса его вершин.</summary>
    public readonly struct SurfacePoint
    {
        public readonly int A, B, C;
        public readonly Vector3 Weights;

        public SurfacePoint(int a, int b, int c, Vector3 weights)
        {
            A = a;
            B = b;
            C = c;
            Weights = weights;
        }

        public Vector3 Sample(Vector3[] values) => values[A] * Weights.x + values[B] * Weights.y + values[C] * Weights.z;
        public Vector2 Sample(Vector2[] values) => values[A] * Weights.x + values[B] * Weights.y + values[C] * Weights.z;
    }
}
