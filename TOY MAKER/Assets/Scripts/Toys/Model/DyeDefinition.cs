using UnityEngine;

namespace Toys.Model
{
    /// <summary>Краска для торцов кожи.</summary>
    [CreateAssetMenu(menuName = "Toys / Edge Dye", fileName = "Dye_")]
    public class DyeDefinition : SupplyDefinition
    {
        [SerializeField] private Material _material;

        public Material Material => _material;
        public override GoodsKind Kind => GoodsKind.Dye;
    }
}
