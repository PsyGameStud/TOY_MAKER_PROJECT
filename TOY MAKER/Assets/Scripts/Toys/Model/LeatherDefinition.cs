using UnityEngine;

namespace Toys.Model
{
    [CreateAssetMenu(menuName = "Toys / Leather", fileName = "Leather_")]
    public class LeatherDefinition : SupplyDefinition
    {
        [SerializeField] private Material _face;
        [Tooltip("Изнанка (бахтарма).")]
        [SerializeField] private Material _inside;

        public Material Face => _face;
        public Material Inside => _inside;
        public override GoodsKind Kind => GoodsKind.Leather;
    }
}
