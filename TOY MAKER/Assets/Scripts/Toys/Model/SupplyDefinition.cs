using UnityEngine;

namespace Toys.Model
{
    /// <summary>Расходный материал мастерской: кожа, нить, краска, деталь.</summary>
    public abstract class SupplyDefinition : ScriptableObject, IGoods
    {
        [Tooltip("Хранится в сохранениях — у существующих материалов не менять.")]
        [SerializeField] private string _id;
        [Tooltip("Ключ названия в таблице текстов.")]
        [SerializeField] private string _nameKey;
        [SerializeField] private Color _swatch = Color.white;
        [SerializeField, Min(0)] private int _price;
        [Tooltip("Есть у игрока с самого начала.")]
        [SerializeField] private bool _starter = true;

        public abstract GoodsKind Kind { get; }
        public string Id => _id;
        public string NameKey => _nameKey;
        public Color Swatch => _swatch;
        public int Price => _price;
        public bool Starter => _starter;
        public virtual Sprite Icon => null;
    }
}
