using UnityEngine;

namespace Toys.View
{
    /// <summary>Круговой шов, которым часть пришита к основе. Точки шва находятся сами: лучами по обеим поверхностям.</summary>
    public sealed class JointView : MonoBehaviour
    {
        private const float SPACING = 0.15f;
        private const float REACH = 1.6f;

        private readonly MeshBuffer _buffer = new(2);
        private Mesh _mesh;
        private MeshRenderer _renderer;
        private Vector3[] _child, _childNormals, _parent, _parentNormals;

        public int Count => _child.Length;

        /// <param name="child">Коллайдеры пришиваемой части, уже стоящей на месте.</param>
        /// <param name="parent">Коллайдеры основы.</param>
        /// <param name="center">Центр шва в мире.</param>
        /// <param name="axis">Направление от основы к части в мире.</param>
        public static JointView Create(Transform toy, Collider[] child, Collider[] parent, Vector3 center, Vector3 axis)
        {
            var view = new GameObject("Joint").AddComponent<JointView>();
            view.transform.SetParent(toy, false);
            view._mesh = new Mesh { name = "Joint Stitches" };
            view.gameObject.AddComponent<MeshFilter>().sharedMesh = view._mesh;
            view._renderer = view.gameObject.AddComponent<MeshRenderer>();
            view.FindRing(child, parent, center, axis.normalized);
            return view;
        }

        public void SetMaterials(Material hole, Material thread) => _renderer.sharedMaterials = new[] { hole, thread };

        /// <param name="stitches">Сколько стежков проложено.</param>
        public void Show(float stitches, float[] offsets)
        {
            _buffer.Clear();
            for (int i = 0; i < Count; i++)
            {
                if (i >= stitches)
                    break;

                float offset = offsets != null && i < offsets.Length ? offsets[i] : 0f;
                Vector3 shift = (_child[(i + 1) % Count] - _child[i]) * (offset * 0.35f);
                Vector3 a = _child[i] + shift, b = _parent[i] - shift * 0.5f;
                _buffer.AddDisc(0, a + _childNormals[i] * 0.004f, _childNormals[i], 0.021f);
                _buffer.AddDisc(0, b + _parentNormals[i] * 0.004f, _parentNormals[i], 0.021f);

                // Нить натянута прямо, но не проваливается в кожу.
                Vector3 middle = (a + b) * 0.5f + (_childNormals[i] + _parentNormals[i]).normalized * 0.07f;
                _buffer.AddThread(1, a, middle, b, PartView.THREAD_RADIUS);
            }

            _buffer.Apply(_mesh);
        }

        private void OnDestroy()
        {
            if (_mesh != null)
                Destroy(_mesh);
        }

        private void FindRing(Collider[] child, Collider[] parent, Vector3 center, Vector3 axis)
        {
            Vector3 x = Vector3.Cross(axis, Mathf.Abs(axis.z) < 0.9f ? Vector3.forward : Vector3.up).normalized;
            Vector3 y = Vector3.Cross(axis, x);

            const int samples = 48;
            var a = new System.Collections.Generic.List<(Vector3, Vector3)>();
            var b = new System.Collections.Generic.List<(Vector3, Vector3)>();
            for (int i = 0; i < samples; i++)
            {
                float angle = i * Mathf.PI * 2f / samples;
                Vector3 direction = x * Mathf.Cos(angle) + y * Mathf.Sin(angle);
                if (!FindContact(child, parent, center, axis, direction, out RaycastHit childHit, out RaycastHit parentHit))
                    continue;

                a.Add((childHit.point, childHit.normal));
                b.Add((parentHit.point, parentHit.normal));
            }

            Resample(a, b);
        }

        // Идём вдоль оси от основы наружу, пока поверхность части не выйдет из основы: там и проходит шов.
        private static bool FindContact(Collider[] child, Collider[] parent, Vector3 center, Vector3 axis, Vector3 direction,
            out RaycastHit childHit, out RaycastHit parentHit)
        {
            parentHit = default;
            for (float height = -0.35f; height < 0.5f; height += 0.03f)
            {
                var inward = new Ray(center + axis * height + direction * REACH, -direction);
                if (!Cast(child, inward, REACH, out childHit))
                    continue;

                bool parentCloser = Cast(parent, inward, REACH, out RaycastHit covering) && covering.distance < childHit.distance + 0.02f;
                if (parentCloser)
                    continue;

                // Отверстие на основе — чуть в стороне от линии касания.
                Vector3 beside = childHit.point + direction * 0.07f + axis * 0.5f;
                if (!Cast(parent, new Ray(beside, -axis), REACH, out parentHit) || (parentHit.point - childHit.point).magnitude > 0.3f)
                    parentHit = covering.collider != null ? covering : childHit;

                Vector3 up = childHit.point + axis * 0.07f;
                if (Cast(child, new Ray(up + direction * REACH * 0.5f, -direction), REACH, out RaycastHit higher)
                    && (higher.point - childHit.point).magnitude < 0.25f)
                    childHit = higher;
                return true;
            }

            childHit = default;
            return false;
        }

        private void Resample(System.Collections.Generic.List<(Vector3 Point, Vector3 Normal)> a, System.Collections.Generic.List<(Vector3 Point, Vector3 Normal)> b)
        {
            float length = 0f;
            for (int i = 0; i < a.Count; i++)
                length += Vector3.Distance(a[i].Point, a[(i + 1) % a.Count].Point);

            int count = a.Count < 3 ? 0 : Mathf.Max(6, Mathf.RoundToInt(length / SPACING));
            _child = new Vector3[count];
            _childNormals = new Vector3[count];
            _parent = new Vector3[count];
            _parentNormals = new Vector3[count];

            float walked = 0f;
            int segment = 0;
            for (int i = 0; i < count; i++)
            {
                float at = length * i / count, step;
                while (walked + (step = Vector3.Distance(a[segment].Point, a[(segment + 1) % a.Count].Point)) < at && segment < a.Count - 1)
                {
                    walked += step;
                    segment++;
                }

                int next = (segment + 1) % a.Count;
                float t = step > 1e-5f ? (at - walked) / step : 0f;
                _child[i] = transform.InverseTransformPoint(Vector3.Lerp(a[segment].Point, a[next].Point, t));
                _parent[i] = transform.InverseTransformPoint(Vector3.Lerp(b[segment].Point, b[next].Point, t));
                _childNormals[i] = transform.InverseTransformDirection(Vector3.Slerp(a[segment].Normal, a[next].Normal, t)).normalized;
                _parentNormals[i] = transform.InverseTransformDirection(Vector3.Slerp(b[segment].Normal, b[next].Normal, t)).normalized;
            }
        }

        private static bool Cast(Collider[] colliders, Ray ray, float distance, out RaycastHit best)
        {
            best = default;
            bool found = false;
            foreach (Collider collider in colliders)
            {
                if (!collider.Raycast(ray, out RaycastHit hit, distance) || found && hit.distance >= best.distance)
                    continue;
                best = hit;
                found = true;
            }

            return found;
        }
    }
}
