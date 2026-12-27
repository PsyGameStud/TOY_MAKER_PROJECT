using UnityEngine;

namespace Toys.Model
{
    /// <summary>Деталь на поверхности игрушки: глаз, зубы, бант. Prefab: +Z — наружу, +Y — вверх, начало координат — на коже.</summary>
    [CreateAssetMenu(menuName = "Toys / Accessory", fileName = "Accessory_")]
    public class AccessoryDefinition : SupplyDefinition
    {
        [SerializeField] private GameObject _prefab;
        [SerializeField] private Sprite _icon;

        public GameObject Prefab => _prefab;
        public override GoodsKind Kind => GoodsKind.Accessory;
        public override Sprite Icon => _icon;
    }
}
