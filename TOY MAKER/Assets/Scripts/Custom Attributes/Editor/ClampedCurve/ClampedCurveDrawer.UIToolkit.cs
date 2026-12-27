// Fixed in:
// 2022.3.20f1, 2023.3.0b5

// #define ENABLE_UI_TOOLKIT_IMPLEMENTATION

#if ENABLE_UI_TOOLKIT_IMPLEMENTATION

using System.Reflection;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace CustomAttributes.Editor
{
    public partial class ClampedCurveDrawer
    {
        public override VisualElement CreatePropertyGUI(SerializedProperty property)
        {
            if (property.propertyType != SerializedPropertyType.AnimationCurve)
            {
                return new Label(INVALID_TYPE_MESSAGE);
            }

            Initialize();

            CurveField curveField = new(preferredLabel)
            {
                tooltip = property.tooltip,
                bindingPath = property.propertyPath
            };
            curveField.AddToClassList(CurveField.alignedFieldUssClassName);

            // https://issuetracker.unity3d.com/issues/ui-toolkit-curvefield-range-property-doesnt-restrict-curve-values
            curveField.ranges = _atr.Ranges;
            
            // since there is no public property of the curve color for some stupid reason, we assign it via reflection
            
            FieldInfo curveColorInfo = curveField.GetType()
                .GetField("m_CurveColor", BindingFlags.Instance | BindingFlags.NonPublic);

            if (curveColorInfo != null)
            {
                #if HORNY_ATTRIBUTES_DONT_CACHE_COLORS
                curveColorInfo.SetValue(curveField, _palette.GetColor(_atr.Color));
                #else
                curveColorInfo.SetValue(curveField, _color);
                #endif
            }
            
            return curveField;
        }
    }
}

#endif