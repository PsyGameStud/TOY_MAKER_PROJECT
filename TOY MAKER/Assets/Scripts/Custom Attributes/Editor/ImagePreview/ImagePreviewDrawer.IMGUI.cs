using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

// Based on:
// https://forum.unity.com/threads/editorgui-objectfield-with-sprite-displays-large-icon.794103/#post-5321625

namespace CustomAttributes
{
    public partial class ImagePreviewDrawer
    {
        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            Initialize();

            if (_typeIsInvalid)
            {
                EditorGUI.LabelField(position, label, new GUIContent(INVALID_TYPE_MESSAGE));
                return;
            }
            
            EditorGUI.BeginProperty(position, label, property);
            EditorGUI.BeginChangeCheck();
            Object value =
                EditorGUI.ObjectField(position, label, property.objectReferenceValue, _propertyType, false);
            
            if (EditorGUI.EndChangeCheck())
            {
                property.objectReferenceValue = value;
            }
            EditorGUI.EndProperty();
        }

        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            Initialize();
            return _propertyHeight;
        }
    }
}
