using System.Collections.Generic;
using Toys.Model;
using UnityEngine;

namespace Toys.View
{
    /// <summary>Игрушка целиком, собранная по <see cref="ToyState"/>. Лицом смотрит в +Z.</summary>
    public sealed class ToyView : MonoBehaviour
    {
        private readonly Dictionary<string, PartView> _parts = new();
        private readonly Dictionary<string, JointView> _joints = new();
        private readonly Dictionary<Collider, string> _partByCollider = new();
        private readonly Dictionary<AccessoryState, GameObject> _accessories = new();
        private GameObject _stamp;

        public ToyBlueprint Blueprint { get; private set; }
        public ToyState State { get; private set; }
        public IToyPalette Palette { get; private set; }

        public IReadOnlyDictionary<string, PartView> Parts => _parts;

        /// <summary>Пустая фигура: части добавляются по одной (<see cref="AddPart"/>, <see cref="Attach"/>).</summary>
        public static ToyView CreateEmpty(Transform parent, ToyBlueprint blueprint, ToyState state, IToyPalette palette)
        {
            var toy = new GameObject($"Toy {blueprint.Id}").AddComponent<ToyView>();
            toy.transform.SetParent(parent, false);
            toy.Blueprint = blueprint;
            toy.State = state;
            toy.Palette = palette;
            return toy;
        }

        /// <summary>Готовая игрушка со всеми швами и деталями.</summary>
        public static ToyView Create(Transform parent, ToyBlueprint blueprint, ToyState state, IToyPalette palette)
        {
            ToyView toy = CreateEmpty(parent, blueprint, state, palette);
            foreach (ToyPart part in blueprint.Parts)
                toy.AddPart(part);

            Physics.SyncTransforms();
            foreach (ToyPart part in blueprint.Parts)
            {
                if (string.IsNullOrEmpty(part.Parent))
                    continue;
                JointView joint = toy.Attach(part);
                joint.Show(joint.Count, state.GetPart(part.Id).Joint.Offsets);
            }

            foreach (AccessoryState accessory in state.Accessories)
                toy.ShowAccessory(accessory);
            toy.RefreshStamp();
            return toy;
        }

        /// <summary>Сшитая часть на своём месте в фигуре.</summary>
        public PartView AddPart(ToyPart part)
        {
            PartView view = CreatePart(transform, Blueprint, part, State, Palette);
            view.transform.SetLocalPositionAndRotation(part.Position, Quaternion.Euler(part.Rotation));
            view.Refresh();
            foreach (Mesh mesh in new[] { view.FrontMesh, view.BackMesh })
            {
                var collider = view.gameObject.AddComponent<MeshCollider>();
                collider.sharedMesh = mesh;
                _partByCollider.Add(collider, part.Id);
            }

            _parts.Add(part.Id, view);
            return view;
        }

        /// <summary>Часть из состояния: сшитая — объёмная, со своими стежками.</summary>
        public static PartView CreatePart(Transform parent, ToyBlueprint blueprint, ToyPart part, ToyState state, IToyPalette palette)
        {
            PartView view = PartView.Create(part.Id, parent, blueprint.GetGeometry(part));
            view.SetMaterials(GetMaterials(part, state, palette));
            PartState partState = state.GetPart(part.Id);
            view.Cross = partState.Cross;
            if (partState.Seam.IsSewn)
                view.ShowSewn(partState.Seam);
            if (partState.HasEdgeCells)
                ShowEdgeCells(view, partState, palette);
            return view;
        }

        public static PartMaterials GetMaterials(ToyPart part, ToyState state, IToyPalette palette)
        {
            LeatherDefinition leather = palette.GetLeather(state.GetPattern(part.Pattern).Leather);
            PartState partState = state.GetPart(part.Id);
            DyeDefinition dye = palette.GetDye(partState.EdgeDye);
            return new PartMaterials
            {
                Leather = leather.Face,
                Inside = leather.Inside,
                Edge = dye != null ? dye.Material : palette.RawEdgeMaterial,
                EdgeDyed = dye != null,
                Hole = palette.HoleMaterial,
                Thread = palette.GetThread(string.IsNullOrEmpty(partState.Thread) ? state.Thread : partState.Thread).Material,
            };
        }

        /// <summary>Круговой шов между частью и её основой; стежки показывает вызывающий.</summary>
        public JointView Attach(ToyPart part)
        {
            Collider[] child = _parts[part.Id].GetComponents<Collider>();
            Collider[] parent = _parts[part.Parent].GetComponents<Collider>();
            JointView joint = JointView.Create(transform, child, parent,
                transform.TransformPoint(part.JointPosition), transform.TransformDirection(part.JointAxis));
            joint.SetMaterials(Palette.HoleMaterial, Palette.GetThread(State.Thread).Material);
            _joints[part.Id] = joint;
            return joint;
        }

        public JointView GetJoint(string part) => _joints.GetValueOrDefault(part);

        // Недокрашенный торец: у каждого участка своя краска.
        private static void ShowEdgeCells(PartView view, PartState state, IToyPalette palette)
        {
            EdgePaint paint = view.GetPaint(palette.PaintedEdgeMaterial);
            for (int i = 0; i < EdgePaint.COUNT; i++)
            {
                DyeDefinition dye = palette.GetDye(state.GetEdgeDye(i));
                paint.Set(i, dye != null ? dye.Material : palette.RawEdgeMaterial, dye != null);
            }

            paint.Tick(0f);
        }

        /// <summary>Мазок по одному участку торца.</summary>
        public void PaintEdge(string part, int cell, DyeDefinition dye)
        {
            State.GetPart(part).DyeEdge(cell, EdgePaint.COUNT, dye.Id);
            _parts[part].GetPaint(Palette.PaintedEdgeMaterial).Brush(cell, dye.Material);
        }

        /// <summary>Торец окрашен целиком: мокрая волна обегает край в обе стороны от участка from.</summary>
        public void FloodEdge(string part, int from, DyeDefinition dye, float duration)
        {
            State.GetPart(part).DyeWholeEdge(dye.Id);
            EdgePaint paint = _parts[part].GetPaint(Palette.PaintedEdgeMaterial);
            Vector3 start = _parts[part].EdgePoint(from, out _);
            var distances = new float[EdgePaint.COUNT];
            for (int i = 0; i < distances.Length; i++)
                distances[i] = Vector3.Distance(_parts[part].EdgePoint(i, out _), start);

            float longest = Mathf.Max(distances);
            for (int i = 0; i < distances.Length; i++)
                paint.Brush(i, dye.Material, distances[i] / longest * duration);
        }

        /// <summary>Заслоняет ли игрушка точку от глаза.</summary>
        public bool IsHidden(Vector3 point, Vector3 eye)
        {
            Vector3 line = point - eye;
            float distance = line.magnitude - 0.02f;
            var ray = new Ray(eye, line);
            foreach (Collider collider in _partByCollider.Keys)
            {
                if (collider.bounds.IntersectRay(ray) && collider.Raycast(ray, out _, distance))
                    return true;
            }

            return false;
        }

        /// <summary>На какую часть и куда попадает луч.</summary>
        public bool Raycast(Ray ray, out string part, out RaycastHit best)
        {
            part = null;
            best = default;
            float distance = float.MaxValue;
            foreach ((Collider collider, string id) in _partByCollider)
            {
                if (!collider.Raycast(ray, out RaycastHit hit, 100f) || hit.distance >= distance)
                    continue;
                distance = hit.distance;
                best = hit;
                part = id;
            }

            return part != null;
        }

        // --------------------------------------------------------------------
        #region Finishing

        /// <summary>Поворот детали на поверхности: +Z наружу, +Y к макушке игрушки.</summary>
        public Quaternion SurfaceRotation(Vector3 normal)
        {
            Vector3 up = Vector3.ProjectOnPlane(transform.up, normal);
            if (up.sqrMagnitude < 0.01f)
                up = Vector3.ProjectOnPlane(transform.forward, normal);
            return Quaternion.LookRotation(normal, up);
        }

        public AccessoryState AddAccessory(string id, string part, Vector3 worldPosition, Quaternion worldRotation)
        {
            Transform owner = _parts[part].transform;
            var accessory = new AccessoryState
            {
                Id = id,
                Part = part,
                Position = owner.InverseTransformPoint(worldPosition),
                Rotation = Quaternion.Inverse(owner.rotation) * worldRotation,
            };
            State.Accessories.Add(accessory);
            ShowAccessory(accessory);
            return accessory;
        }

        public void RemoveAccessory(AccessoryState accessory)
        {
            State.Accessories.Remove(accessory);
            if (_accessories.Remove(accessory, out GameObject view))
                Destroy(view);
        }

        /// <summary>Ближайшая к точке деталь не дальше radius; null — нет такой.</summary>
        public AccessoryState FindAccessory(Vector3 worldPosition, float radius)
        {
            AccessoryState best = null;
            foreach ((AccessoryState state, GameObject view) in _accessories)
            {
                float distance = Vector3.Distance(view.transform.position, worldPosition);
                if (distance >= radius)
                    continue;
                radius = distance;
                best = state;
            }

            return best;
        }

        public GameObject GetAccessoryView(AccessoryState accessory) => _accessories.GetValueOrDefault(accessory);

        public void PlaceStamp(string part, Vector3 worldPosition, Quaternion worldRotation)
        {
            Transform owner = _parts[part].transform;
            State.Stamp.Part = part;
            State.Stamp.Position = owner.InverseTransformPoint(worldPosition);
            State.Stamp.Rotation = Quaternion.Inverse(owner.rotation) * worldRotation;
            RefreshStamp();
        }

        private void ShowAccessory(AccessoryState accessory)
        {
            AccessoryDefinition definition = Palette.GetAccessory(accessory.Id);
            if (definition == null || !_parts.TryGetValue(accessory.Part, out PartView part))
                return;

            GameObject view = Instantiate(definition.Prefab, part.transform);
            view.transform.SetLocalPositionAndRotation(accessory.Position, accessory.Rotation);
            _accessories.Add(accessory, view);
        }

        private void RefreshStamp()
        {
            if (_stamp != null)
                Destroy(_stamp);
            if (!State.Stamp.IsPlaced || !_parts.TryGetValue(State.Stamp.Part, out PartView part))
                return;

            _stamp = Instantiate(Palette.StampPrefab, part.transform);
            _stamp.transform.SetLocalPositionAndRotation(State.Stamp.Position, State.Stamp.Rotation);
        }

        #endregion
    }
}
