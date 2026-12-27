using System;
using System.Collections.Generic;
using UnityEngine;

namespace Toys.Geometry
{
    /// <summary>Разбивает плоский контур с дырками на треугольники: дырки соединяются с краем мостиками, затем срезаются «уши».</summary>
    public static class PolygonTriangulator
    {
        /// <summary>
        /// Индексы треугольников против часовой стрелки. Нумерация точек сквозная: сначала outer, затем дырки по порядку.
        /// Контуры не должны пересекаться; направление обхода любое.
        /// </summary>
        public static List<int> Triangulate(IReadOnlyList<Vector2> outer, IReadOnlyList<IReadOnlyList<Vector2>> holes)
        {
            var points = new List<Vector2>(outer);
            List<int> loop = Loop(0, outer, true);

            var rings = new List<List<int>>();
            foreach (IReadOnlyList<Vector2> hole in holes)
            {
                rings.Add(Loop(points.Count, hole, false));
                points.AddRange(hole);
            }

            // Самая правая дырка первой: каждой следующей проще дотянуться до края.
            rings.Sort((a, b) => points[Rightmost(b, points)].x.CompareTo(points[Rightmost(a, points)].x));
            while (rings.Count > 0)
            {
                List<int> ring = rings[0];
                Bridge(points, loop, ring, rings);
                rings.RemoveAt(0);
            }

            return Clip(points, loop);
        }

        public static float SignedArea(IReadOnlyList<Vector2> polygon)
        {
            float area = 0f;
            for (int i = 0; i < polygon.Count; i++)
                area += Cross(polygon[i], polygon[(i + 1) % polygon.Count]);
            return area * 0.5f;
        }

        /// <summary>Отрезки ab и cd пересекаются внутри, а не касаются концами.</summary>
        public static bool Crosses(Vector2 a, Vector2 b, Vector2 c, Vector2 d) =>
            Turn(a, b, c) * Turn(a, b, d) < 0f && Turn(c, d, a) * Turn(c, d, b) < 0f;

        private static List<int> Loop(int start, IReadOnlyList<Vector2> polygon, bool counterClockwise)
        {
            var loop = new List<int>(polygon.Count);
            for (int i = 0; i < polygon.Count; i++)
                loop.Add(start + i);
            if (SignedArea(polygon) > 0f != counterClockwise)
                loop.Reverse();
            return loop;
        }

        private static int Rightmost(List<int> ring, List<Vector2> points)
        {
            int best = ring[0];
            foreach (int index in ring)
            {
                if (points[index].x > points[best].x)
                    best = index;
            }

            return best;
        }

        // Мостик — ближайшая к дырке точка контура, до которой прямая ничего не пересекает.
        private static void Bridge(List<Vector2> points, List<int> loop, List<int> ring, List<List<int>> rings)
        {
            int from = Rightmost(ring, points);
            Vector2 start = points[from];

            var order = new int[loop.Count];
            var distance = new float[loop.Count];
            for (int i = 0; i < order.Length; i++)
            {
                order[i] = i;
                distance[i] = (points[loop[i]] - start).sqrMagnitude;
            }

            Array.Sort(distance, order);

            int at = order[0];
            foreach (int candidate in order)
            {
                Vector2 end = points[loop[candidate]];
                if (!LooksInside(points, loop, candidate, start) || Blocked(points, loop, start, end))
                    continue;

                bool blocked = false;
                foreach (List<int> other in rings)
                    blocked |= Blocked(points, other, start, end);
                if (blocked)
                    continue;

                at = candidate;
                break;
            }

            int first = ring.IndexOf(from);
            var insert = new List<int>(ring.Count + 2);
            for (int i = 0; i <= ring.Count; i++)
                insert.Add(ring[(first + i) % ring.Count]);
            insert.Add(loop[at]);
            loop.InsertRange(at + 1, insert);
        }

        private static bool Blocked(List<Vector2> points, List<int> loop, Vector2 a, Vector2 b)
        {
            for (int i = 0; i < loop.Count; i++)
            {
                if (Crosses(a, b, points[loop[i]], points[loop[(i + 1) % loop.Count]]))
                    return true;
            }

            return false;
        }

        // Направление на target лежит внутри угла контура в этой точке.
        private static bool LooksInside(List<Vector2> points, List<int> loop, int at, Vector2 target)
        {
            Vector2 previous = points[loop[(at + loop.Count - 1) % loop.Count]];
            Vector2 corner = points[loop[at]];
            Vector2 next = points[loop[(at + 1) % loop.Count]];
            bool afterPrevious = Turn(previous, corner, target) > 0f;
            bool beforeNext = Turn(corner, next, target) > 0f;
            return Turn(previous, corner, next) >= 0f ? afterPrevious && beforeNext : afterPrevious || beforeNext;
        }

        private static List<int> Clip(List<Vector2> points, List<int> loop)
        {
            var triangles = new List<int>((loop.Count - 2) * 3);
            int i = 0, misses = 0;
            while (loop.Count > 3)
            {
                int count = loop.Count;
                i %= count;

                // Полный круг без «уха» бывает только из-за погрешности — режем как есть, чтобы не зациклиться.
                if (misses < count && !IsEar(points, loop, i))
                {
                    i++;
                    misses++;
                    continue;
                }

                Add(points, triangles, loop[(i + count - 1) % count], loop[i], loop[(i + 1) % count]);
                loop.RemoveAt(i);
                misses = 0;
                i++; // через одну: иначе получается веер длинных узких треугольников
            }

            Add(points, triangles, loop[0], loop[1], loop[2]);
            return triangles;
        }

        private static bool IsEar(List<Vector2> points, List<int> loop, int at)
        {
            int count = loop.Count;
            Vector2 a = points[loop[(at + count - 1) % count]], b = points[loop[at]], c = points[loop[(at + 1) % count]];
            if (Turn(a, b, c) < 0f)
                return false;

            foreach (int index in loop)
            {
                Vector2 p = points[index];
                if (p == a || p == b || p == c)
                    continue;
                if (Turn(a, b, p) >= 0f && Turn(b, c, p) >= 0f && Turn(c, a, p) >= 0f)
                    return false;
            }

            return true;
        }

        private static void Add(List<Vector2> points, List<int> triangles, int a, int b, int c)
        {
            if (Turn(points[a], points[b], points[c]) <= 0f)
                return;

            triangles.Add(a);
            triangles.Add(b);
            triangles.Add(c);
        }

        private static float Turn(Vector2 a, Vector2 b, Vector2 c) => Cross(b - a, c - a);
        private static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;
    }
}
