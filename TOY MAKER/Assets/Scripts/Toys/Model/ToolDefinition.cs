using UnityEngine;

namespace Toys.Model
{
    /// <summary>Инструмент, который открывает новый приём. Что именно он умеет, знают этапы пошива — по id.</summary>
    [CreateAssetMenu(menuName = "Toys / Tool", fileName = "Tool_")]
    public class ToolDefinition : SupplyDefinition
    {
        /// <summary>Своя нить у каждой части.</summary>
        public const string NEEDLE_SET = "needle_set";
        /// <summary>Шов крестом.</summary>
        public const string CROSS_AWL = "cross_awl";

        [SerializeField] private Sprite _icon;

        public override GoodsKind Kind => GoodsKind.Tool;
        public override Sprite Icon => _icon;
    }
}
