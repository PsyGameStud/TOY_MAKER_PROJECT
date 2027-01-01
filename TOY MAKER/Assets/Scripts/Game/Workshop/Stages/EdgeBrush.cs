using System.Collections.Generic;
using Toys.Model;
using Toys.View;
using UnityEngine;

namespace Game.Workshop.Stages
{
    /// <summary>
    /// Кисть для торцов: красит только те участки края, которые под ней и видны игроку.
    /// Когда почти всё доступное закрашено, остаток затекает сам.
    /// </summary>
    public sealed class EdgeBrush
    {
        /// <summary>Какой доли края хватает, чтобы часть считалась окрашенной.</summary>
        private const float ENOUGH = 0.85f;
        private const float RADIUS = 0.13f;
        private const float REACH = 0.3f;
        private const int TURNS = 12;
        private const float FLOW_TIME = 0.7f;

        private readonly Workbench _bench;
        private readonly ToyView _toy;
        private readonly Dictionary<string, bool[]> _reachable = new();
        private Vector2 _last;
        private bool _drawing;

        /// <summary>За последний мазок окрасился хоть один участок.</summary>
        public bool Painted { get; private set; }

        /// <summary>Часть, докрашенная последним мазком; null — такой нет.</summary>
        public string Completed { get; private set; }

        public EdgeBrush(Workbench bench, ToyView toy)
        {
            _bench = bench;
            _toy = toy;
        }

        /// <summary>Заранее выяснить, что на крае доступно: по одной части за кадр, чтобы первый мазок не дёргал картинку.</summary>
        public void Warm()
        {
            foreach (string id in _toy.Parts.Keys)
            {
                if (_reachable.ContainsKey(id))
                    continue;
                GetReachable(id);
                return;
            }
        }

        /// <summary>Ближайшее к курсору место на видимом крае — туда ложится кончик кисти.</summary>
        public bool FindEdge(Vector2 screen, out Vector3 point, out Vector3 outward)
        {
            point = outward = default;
            float best = _bench.PixelsAt(_toy.transform.position, REACH);
            bool found = false;
            foreach ((_, PartView part) in _toy.Parts)
            {
                for (int i = 0; i < EdgePaint.COUNT; i++)
                {
                    Vector3 at = part.EdgePoint(i, out Vector3 normal);
                    float distance = Vector2.Distance(_bench.ToScreen(at), screen);
                    if (distance >= best || !IsVisible(at, normal, _bench.Camera.transform.position))
                        continue;
                    best = distance;
                    point = at;
                    outward = normal;
                    found = true;
                }
            }

            return found;
        }

        /// <summary>Провести кистью от прошлого места до этого.</summary>
        public void Stroke(Vector2 screen, DyeDefinition dye)
        {
            Painted = false;
            Completed = null;
            Vector2 from = _drawing ? _last : screen;
            _last = screen;
            _drawing = true;

            float radius = _bench.PixelsAt(_toy.transform.position, RADIUS);
            foreach ((string id, PartView part) in _toy.Parts)
            {
                PartState state = _toy.State.GetPart(id);
                bool painted = false;
                int last = 0;
                for (int i = 0; i < EdgePaint.COUNT; i++)
                {
                    if (state.GetEdgeDye(i) == dye.Id)
                        continue;

                    Vector3 at = part.EdgePoint(i, out Vector3 normal);
                    if (DistanceToSegment(_bench.ToScreen(at), from, screen) > radius || !IsVisible(at, normal, _bench.Camera.transform.position))
                        continue;

                    _toy.PaintEdge(id, i, dye);
                    painted = true;
                    last = i;
                }

                if (!painted)
                    continue;

                Painted = true;
                if (!IsEnough(id, state, dye))
                    continue;

                _toy.FloodEdge(id, last, dye, FLOW_TIME);
                Completed = id;
            }
        }

        /// <summary>Кисть оторвали от кожи.</summary>
        public void Lift() => _drawing = false;

        private bool IsEnough(string id, PartState state, DyeDefinition dye)
        {
            bool[] reachable = GetReachable(id);
            int all = 0, done = 0;
            for (int i = 0; i < reachable.Length; i++)
            {
                if (!reachable[i])
                    continue;
                all++;
                if (state.GetEdgeDye(i) == dye.Id)
                    done++;
            }

            return done >= all * ENOUGH;
        }

        // Часть края спрятана под соседними частями: её не видно ни при каком повороте, и ждать её от игрока нельзя.
        private bool[] GetReachable(string id)
        {
            if (_reachable.TryGetValue(id, out bool[] result))
                return result;

            PartView part = _toy.Parts[id];
            Transform toy = _toy.transform;
            Vector3 eye = _bench.Camera.transform.position - toy.position;
            result = new bool[EdgePaint.COUNT];
            for (int i = 0; i < result.Length; i++)
            {
                Vector3 at = part.EdgePoint(i, out Vector3 normal);
                for (int turn = 0; turn < TURNS && !result[i]; turn++)
                    result[i] = IsVisible(at, normal, toy.position + Quaternion.AngleAxis(turn * 360f / TURNS, toy.up) * eye);
            }

            _reachable.Add(id, result);
            return result;
        }

        private bool IsVisible(Vector3 point, Vector3 outward, Vector3 eye) => !_toy.IsHidden(point + outward * 0.03f, eye);

        private static float DistanceToSegment(Vector2 point, Vector2 a, Vector2 b)
        {
            Vector2 line = b - a;
            float t = line.sqrMagnitude > 0.01f ? Mathf.Clamp01(Vector2.Dot(point - a, line) / line.sqrMagnitude) : 0f;
            return Vector2.Distance(point, a + line * t);
        }
    }
}
