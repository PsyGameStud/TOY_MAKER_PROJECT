using System;
using System.Collections.Generic;
using UnityEngine;

namespace Toys.Geometry
{
    /// <summary>
    /// Часть игрушки: лицо и спинка с общим краем и парами отверстий вдоль него.
    /// Отверстия расставляются сами: через равный шаг, с отступом от края внутрь детали.
    /// Лицо смотрит в +Z части.
    /// </summary>
    public sealed class PartGeometry
    {
        public readonly PieceGeometry Front;
        public readonly PieceGeometry Back;

        public readonly SurfacePoint[] FrontHoles;
        public readonly SurfacePoint[] BackHoles;

        /// <summary>Точки самого края напротив отверстий: через них перекидывается стежок.</summary>
        public readonly SurfacePoint[] FrontEdges;
        public readonly SurfacePoint[] BackEdges;

        /// <summary>Направление от детали наружу у каждого отверстия, в плоскости выкройки.</summary>
        public readonly Vector2[] Outward;

        /// <summary>
        /// Когда вершина стягивается: 0 — сразу у начала шва, 1 — последней, на другой стороне детали.
        /// Затяжка бежит от иглы в обе стороны, поэтому у начала шва нет разрыва.
        /// </summary>
        public readonly float[] FrontOrder;
        public readonly float[] BackOrder;

        public int HoleCount => FrontHoles.Length;

        /// <param name="spacing">Желаемый шаг отверстий; подгоняется, чтобы стежки легли по кругу без остатка.</param>
        /// <param name="inset">Отступ отверстия от края.</param>
        public PartGeometry(PieceGeometry front, PieceGeometry back, float spacing, float inset)
        {
            Front = front;
            Back = back;

            int[] frontLoop = StartFromTop(front);
            int[] backLoop = MatchLoop(front, frontLoop, back);

            float[] along = Lengths(front.Formed, frontLoop, out float length);
            int count = Mathf.Max(6, Mathf.RoundToInt(length / spacing));

            FrontHoles = new SurfacePoint[count];
            BackHoles = new SurfacePoint[count];
            FrontEdges = new SurfacePoint[count];
            BackEdges = new SurfacePoint[count];
            Outward = new Vector2[count];

            for (int i = 0; i < count; i++)
            {
                float at = length * i / count;
                FrontHoles[i] = PlaceHole(front, frontLoop, along, length, at, inset, out Outward[i]);
                BackHoles[i] = PlaceHole(back, backLoop, along, length, at, inset, out _);
                FrontEdges[i] = PlaceHole(front, frontLoop, along, length, at, 0f, out _);
                BackEdges[i] = PlaceHole(back, backLoop, along, length, at, 0f, out _);
            }

            FrontOrder = CloseOrder(front, frontLoop, along, length);
            BackOrder = CloseOrder(back, backLoop, along, length);
        }

        public static PartGeometry FromMeshes(Mesh front, Mesh back, float spacing, float inset)
        {
            PieceGeometry a = PieceGeometry.FromMesh(front), b = PieceGeometry.FromMesh(back);
            return AverageZ(a) >= AverageZ(b) ? new PartGeometry(a, b, spacing, inset) : new PartGeometry(b, a, spacing, inset);
        }

        private static float AverageZ(PieceGeometry piece)
        {
            float sum = 0f;
            foreach (Vector3 vertex in piece.Formed)
                sum += vertex.z;
            return sum / piece.VertexCount;
        }

        // Шов начинается сверху — там его легче найти глазами.
        private static int[] StartFromTop(PieceGeometry piece)
        {
            int[] loop = piece.Boundary;
            int top = 0;
            for (int i = 1; i < loop.Length; i++)
            {
                if (piece.Pattern[loop[i]].y > piece.Pattern[loop[top]].y)
                    top = i;
            }

            var result = new int[loop.Length];
            for (int i = 0; i < result.Length; i++)
                result[i] = loop[(top + i) % loop.Length];
            return result;
        }

        // Край спинки проходим в том же порядке, что и край лица: пары — вершины, совпадающие в собранном виде.
        private static int[] MatchLoop(PieceGeometry front, int[] frontLoop, PieceGeometry back)
        {
            var result = new int[frontLoop.Length];
            var used = new HashSet<int>();
            for (int i = 0; i < result.Length; i++)
            {
                Vector3 target = front.Formed[frontLoop[i]];
                float best = float.MaxValue;
                foreach (int candidate in back.Boundary)
                {
                    float distance = (back.Formed[candidate] - target).sqrMagnitude;
                    if (distance >= best)
                        continue;
                    best = distance;
                    result[i] = candidate;
                }

                if (best > 0.01f * 0.01f || !used.Add(result[i]))
                    throw new ArgumentException("[PartGeometry] Edges of the front and the back do not match — the halves must share the same edge vertices.");
            }

            if (back.Boundary.Length != frontLoop.Length)
                throw new ArgumentException("[PartGeometry] Front and back edges have a different number of vertices.");

            return result;
        }

        private static float[] Lengths(Vector3[] points, int[] loop, out float total)
        {
            var along = new float[loop.Length];
            total = 0f;
            for (int i = 0; i < loop.Length; i++)
            {
                along[i] = total;
                total += Vector3.Distance(points[loop[i]], points[loop[(i + 1) % loop.Length]]);
            }

            return along;
        }

        private static SurfacePoint PlaceHole(PieceGeometry piece, int[] loop, float[] along, float length, float at, float inset, out Vector2 outward)
        {
            int i = Array.BinarySearch(along, at);
            if (i < 0)
                i = ~i - 1;

            float end = i + 1 < along.Length ? along[i + 1] : length;
            float t = Mathf.InverseLerp(along[i], end, at);

            Vector2 P(int index) => piece.Pattern[loop[(index % loop.Length + loop.Length) % loop.Length]];

            Vector2 point = Vector2.Lerp(P(i), P(i + 1), t);
            // Касательная по соседям сглаживает изломы, иначе отверстия на поворотах сбиваются в кучу.
            Vector2 tangent = (P(i + 2) - P(i - 1)).normalized;
            outward = new Vector2(tangent.y, -tangent.x);
            if (SignedTurn(piece, loop) < 0f)
                outward = -outward;

            return piece.Locate(point - outward * inset);
        }

        private static float SignedTurn(PieceGeometry piece, int[] loop)
        {
            float area = 0f;
            for (int i = 0; i < loop.Length; i++)
            {
                Vector2 a = piece.Pattern[loop[i]], b = piece.Pattern[loop[(i + 1) % loop.Length]];
                area += a.x * b.y - b.x * a.y;
            }

            return area;
        }

        private static float[] CloseOrder(PieceGeometry piece, int[] loop, float[] along, float length)
        {
            var order = new float[piece.VertexCount];
            for (int v = 0; v < order.Length; v++)
            {
                float sum = 0f, weights = 0f;
                for (int i = 0; i < loop.Length; i++)
                {
                    float s = along[i] / length;
                    float value = Mathf.Min(s, 1f - s) * 2f;
                    float weight = 1f / ((piece.Pattern[loop[i]] - piece.Pattern[v]).sqrMagnitude + 1e-5f);
                    weight *= weight;
                    sum += value * weight;
                    weights += weight;
                }

                order[v] = sum / weights;
            }

            return order;
        }
    }
}
