using System;
using System.Collections.Generic;
using Toys.Geometry;
using UnityEngine;

namespace Toys.Model
{
    /// <summary>
    /// Выкройка игрушки: части, как они стоят в готовой фигуре и где пришиты.
    /// Ассет собирает меню «Core Engine → Toys → Import Blueprint» из модели Blender.
    /// </summary>
    [CreateAssetMenu(menuName = "Toys / Blueprint", fileName = "Toy_")]
    public class ToyBlueprint : ScriptableObject, IGoods
    {
        [Tooltip("Хранится в сохранениях — не менять.")]
        [SerializeField] private string _id;
        [SerializeField] private string _nameKey;
        [SerializeField, Min(0)] private int _price;
        [SerializeField] private bool _starter = true;
        [SerializeField] private Sprite _icon;
        [Tooltip("Шаг отверстий вдоль края.")]
        [SerializeField] private float _holeSpacing = 0.16f;
        [Tooltip("Отступ отверстий от края.")]
        [SerializeField] private float _holeInset = 0.07f;
        [Tooltip("Насколько поднять фигуру, чтобы она стояла на столе.")]
        [SerializeField] private float _groundOffset;
        [SerializeField] private List<ToyPart> _parts = new();

        [NonSerialized] private Dictionary<string, PartGeometry> _geometry;

        public GoodsKind Kind => GoodsKind.Blueprint;
        public string Id => _id;
        public string NameKey => _nameKey;
        public int Price => _price;
        public bool Starter => _starter;
        public Sprite Icon => _icon;
        public Color Swatch => Color.white;
        public float GroundOffset => _groundOffset;
        public IReadOnlyList<ToyPart> Parts => _parts;

        /// <summary>Часть, к которой пришиваются остальные.</summary>
        public ToyPart Root => _parts.Find(part => string.IsNullOrEmpty(part.Parent));

        public ToyPart GetPart(string id) => _parts.Find(part => part.Id == id);

        /// <summary>Разные выкройки: парные лапы кроятся по одной, кожа сложена вдвое.</summary>
        public List<string> GetPatterns()
        {
            var patterns = new List<string>();
            foreach (ToyPart part in _parts)
            {
                if (!patterns.Contains(part.Pattern))
                    patterns.Add(part.Pattern);
            }

            return patterns;
        }

        public ToyPart GetPatternPart(string pattern) => _parts.Find(part => part.Pattern == pattern);

        public PartGeometry GetGeometry(ToyPart part)
        {
            _geometry ??= new Dictionary<string, PartGeometry>();
            if (!_geometry.TryGetValue(part.Id, out PartGeometry geometry))
            {
                geometry = PartGeometry.FromMeshes(part.Front, part.Back, _holeSpacing, _holeInset);
                _geometry.Add(part.Id, geometry);
            }

            return geometry;
        }

#if UNITY_EDITOR
        private void OnValidate() => _geometry = null;

        public void SetParts(List<ToyPart> parts, float groundOffset)
        {
            _parts = parts;
            _groundOffset = groundOffset;
            _geometry = null;
        }
#endif
    }

    [Serializable]
    public class ToyPart
    {
        public string Id;
        [Tooltip("Выкройка; у парных частей общая.")]
        public string Pattern;
        public Mesh Front;
        public Mesh Back;
        public Vector3 Position;
        public Vector3 Rotation;

        [Header("Joint")]
        [Tooltip("К какой части пришита. Пусто — основа фигуры.")]
        public string Parent;
        [Tooltip("Центр кругового шва в координатах фигуры.")]
        public Vector3 JointPosition;
        [Tooltip("Направление от основы к этой части.")]
        public Vector3 JointAxis = Vector3.up;
    }
}
