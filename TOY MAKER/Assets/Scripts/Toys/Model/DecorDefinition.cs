using UnityEngine;

namespace Toys.Model
{
    /// <summary>Украшение мастерской: после покупки стоит на своём месте.</summary>
    [CreateAssetMenu(menuName = "Toys / Decor", fileName = "Decor_")]
    public class DecorDefinition : SupplyDefinition
    {
        [SerializeField] private GameObject _prefab;
        [SerializeField] private Sprite _icon;
        [Tooltip("Место в мастерской.")]
        [SerializeField] private Vector3 _position;
        [SerializeField] private Vector3 _rotation;

        public GameObject Prefab => _prefab;
        public Vector3 Position => _position;
        public Vector3 Rotation => _rotation;
        public override GoodsKind Kind => GoodsKind.Decor;
        public override Sprite Icon => _icon;
    }
}
