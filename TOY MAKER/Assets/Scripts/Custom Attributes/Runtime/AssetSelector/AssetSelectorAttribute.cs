using UnityEngine;

namespace CustomAttributes
{
    /// <summary>
    /// Allows selecting a component attached to a prefab asset
    /// </summary>
    public class AssetSelectorAttribute : PropertyAttribute
    {
        private const string DEFAULT_FILTER = "t:GameObject";
        private const float DEFAULT_WIDTH = 150f;
        
        public readonly string Filter;
        public readonly float DropdownMinWidth;
        public readonly float DropdownMaxWidth;

        public AssetSelectorAttribute(float dropdownFixedWidth = DEFAULT_WIDTH, string filter = DEFAULT_FILTER)
        {
            Filter = filter;
            DropdownMinWidth = dropdownFixedWidth;
            DropdownMaxWidth = dropdownFixedWidth;
        }
        
        public AssetSelectorAttribute(float dropdownMinWidth, float dropdownMaxWidth, string filter = DEFAULT_FILTER)
        {
            Filter = filter;
            DropdownMinWidth = dropdownMinWidth;
            DropdownMaxWidth = dropdownMaxWidth;
        }
    }
}