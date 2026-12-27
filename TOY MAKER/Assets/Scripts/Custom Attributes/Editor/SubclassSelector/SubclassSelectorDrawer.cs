using System;
using System.Runtime.Serialization;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CustomAttributes.Editor
{
    [CustomPropertyDrawer(typeof(SubclassSelectorAttribute))]
    public partial class SubclassSelectorDrawer : PropertyDrawer, IDisposable
    {
        private static readonly string INVALID_TYPE_MESSAGE =
            $"{nameof(SubclassSelectorAttribute)} is only compatible with managed reference types.";
        
        private bool _isInitialized;
        private Type _type;
        private GUIContent _dropdownLabel;
        private GUIStyle _dropdownStyle;
        private SubclassSelectorWindow _searchPopup;
        private SerializedProperty _lastSelectedProperty;
        
        private void Initialize()
        {
            if (_isInitialized)
                return;
            
            _type = fieldInfo.GetSerializedFieldType();
            
            _searchPopup = ScriptableObject.CreateInstance<SubclassSelectorWindow>();
            _searchPopup.Type = _type;
            _searchPopup.Selected += OnTypeSelected;
            
            _dropdownLabel = new GUIContent();
            _isInitialized = true;
        }
        
        private void OnTypeSelected(Type type)
        {
            _lastSelectedProperty.serializedObject.ApplyModifiedProperties();
            
            SerializedProperty[] splitProperties = _lastSelectedProperty.Split();
            
            if (type == null)
            {
                foreach (SerializedProperty splitProperty in splitProperties)
                {
                    splitProperty.managedReferenceValue = null;
                    splitProperty.serializedObject.ApplyModifiedProperties();
                }
            }
            else
            {
                foreach (SerializedProperty splitProperty in splitProperties)
                {
                    splitProperty.managedReferenceValue = HasDefaultConstructor(type)
                        ? Activator.CreateInstance(type)
                        : FormatterServices.GetUninitializedObject(type);
                    splitProperty.serializedObject.ApplyModifiedProperties();
                }
            }
            
            _lastSelectedProperty.serializedObject.Update();
            _lastSelectedProperty.serializedObject.TriggerHasModifiedProperties();
        }
        
        private static bool HasDefaultConstructor(Type t) => t.IsValueType || t.GetConstructor(Type.EmptyTypes) != null;
        
        private string GetDisplayTypeNameFromPropertyValue(object propertyValue)
        {
            if (propertyValue is null)
                return "Null";

            Type type = propertyValue.GetType();

            SubclassSelectorLabel customLabel =
                Attribute.GetCustomAttribute(type, typeof(SubclassSelectorLabel)) as SubclassSelectorLabel;
            
            return customLabel is null ? ObjectNames.NicifyVariableName(type.Name) : customLabel.Label;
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