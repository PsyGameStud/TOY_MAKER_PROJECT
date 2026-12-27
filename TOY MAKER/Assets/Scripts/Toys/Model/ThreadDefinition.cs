using UnityEngine;

namespace Toys.Model
{
    [CreateAssetMenu(menuName = "Toys / Thread", fileName = "Thread_")]
    public class ThreadDefinition : SupplyDefinition
    {
        [SerializeField] private Material _material;

        public Material Material => _material;
        public override GoodsKind Kind => GoodsKind.Thread;
    }
}
