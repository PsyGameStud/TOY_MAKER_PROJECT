using System;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CustomAttributes.Editor
{
    [CustomPropertyDrawer(typeof(AssetSelectorAttribute))]
    public partial class AssetSelectorDrawer : PropertyDrawer, IDisposable
    {
        private static readonly string INVALID_TYPE_MESSAGE =
            $"{nameof(AssetSelectorAttribute)} is only compatible with the types derived from UnityEngine.Object";
        
        private AssetSelectorAttribute _atr;
        private GUIContent _dropdownLabel;
        private AssetSelectorWindow _searchPopup;
        private SerializedProperty _cachedProperty;
        private bool _isInitialized;
        
        private void Initialize()
        {
            if (_isInitialized)
                return;
            
            _atr = (AssetSelectorAttribute)attribute;
            _searchPopup = ScriptableObject.CreateInstance<AssetSelectorWindow>();
            _searchPopup.Initialize(_atr.Filter);
            _searchPopup.Selected += OnAssetSelected;
            
            _dropdownLabel = new GUIContent();
            
            _isInitialized = true;
        }
        
        private void OnAssetSelected(Object asset)
        {
            _cachedProperty.objectReferenceValue = asset;
            _cachedProperty.serializedObject.ApplyModifiedProperties();
            _cachedProperty.serializedObject.Update();
        }

        public void Dispose()
        {
            if (Application.isPlaying)
            {
                Object.Destroy(_searchPopup);
            }
            else
            {
                Object.DestroyImmediate(_searchPopup);
            }
        }
    }
}