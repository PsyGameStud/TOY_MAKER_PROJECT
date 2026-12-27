using UnityEditor;
using UnityEngine;

namespace CustomAttributes.Editor
{
    public partial class ClampedCurveDrawer
    {
        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            if (property.propertyType != SerializedPropertyType.AnimationCurve)
            {
                EditorGUI.LabelField(position, label, new GUIContent(INVALID_TYPE_MESSAGE));
                return;
            }

            Initialize();
            
#if HORNY_ATTRIBUTES_DONT_CACHE_COLORS
            EditorGUI.CurveField(position, property, _palette.GetColor(_atr.Color), _atr.Ranges, label);
#else
            EditorGUI.CurveField(position, property, _color, _atr.Ranges, label);
#endif
        }
        
        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            return EditorGUI.GetPropertyHeight(property, label);
        }
    }
}