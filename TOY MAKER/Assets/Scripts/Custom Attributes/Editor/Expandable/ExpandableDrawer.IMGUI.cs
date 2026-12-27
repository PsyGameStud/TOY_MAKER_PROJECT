using UnityEditor;
using UnityEngine;

namespace CustomAttributes
{
    public partial class ExpandableDrawer
    {
        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            if (property.propertyType != SerializedPropertyType.ObjectReference)
            {
                EditorGUI.LabelField(position, label, new GUIContent(INVALID_TYPE_MESSAGE));
                return;
            }

            if (!property.objectReferenceValue)
            {
                // Drawing the labeled object reference value field
                EditorGUI.PropertyField(position, property, label);
                return;
            }
            
            // Drawing the foldout label and the object reference value field separately

            Rect labelRect = position;
            labelRect.width = EditorGUIUtility.labelWidth;
            labelRect.height = EditorGUIUtility.singleLineHeight;

            Rect controlRect = position;
            controlRect.x += 2f + EditorGUIUtility.labelWidth;
            controlRect.width -= 2f + EditorGUIUtility.labelWidth;
            controlRect.height = labelRect.height;
            
            // Property label as a foldout
            // EditorGUI.indentLevel--;
            // labelRect.x += 2f;
            // labelRect.width -= 2f;
            property.isExpanded = EditorGUI.Foldout(labelRect, property.isExpanded, label, true);
            // EditorGUI.indentLevel++;

            // Property value field without a label
            int indent = EditorGUI.indentLevel;
            EditorGUI.indentLevel = 0;
            EditorGUI.PropertyField(controlRect, property, GUIContent.none);
            EditorGUI.indentLevel = indent;
            
            if (!property.isExpanded)
                return;
            
            // Drawing the child properties of the expandable object
            
            using (SerializedObject expandableSO = GetExpandableSerializedObject(property))
            {
                if (expandableSO == null)
                    return;

                position.y += labelRect.height + EditorGUIUtility.standardVerticalSpacing;

                EditorGUI.indentLevel++;

                SerializedProperty expandableProp = expandableSO.GetIterator();

                bool enterChildren = true;
                while (expandableProp.NextVisible(enterChildren))
                {
                    enterChildren = false;

                    if (expandableProp.name == "m_Script")
                        continue;

                    float childHeight = EditorGUI.GetPropertyHeight(expandableProp, true);
                    position.height = childHeight;
                    EditorGUI.PropertyField(position, expandableProp, true);
                    position.y += childHeight + EditorGUIUtility.standardVerticalSpacing;
                }

                expandableSO.ApplyModifiedProperties();
                
                EditorGUI.indentLevel--;
            }
        }

        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            float totalHeight = EditorGUIUtility.singleLineHeight;  // the object reference field itself
            
            if (property.propertyType != SerializedPropertyType.ObjectReference)
                return totalHeight;
            
            if (!property.isExpanded)
                return totalHeight;

            using (SerializedObject expandableSO = GetExpandableSerializedObject(property))
            {
                if (expandableSO == null)
                    return totalHeight;

                // property is expanded and is not null
                // iterate over each child, compute its height
                // and add it to the total height including padding

                SerializedProperty expandableProp = expandableSO.GetIterator();

                bool enterChildren = true;
                while (expandableProp.NextVisible(enterChildren))
                {
                    enterChildren = false;

                    if (expandableProp.name == "m_Script")
                        continue;

                    float childHeight = EditorGUI.GetPropertyHeight(expandableProp, true);
                    totalHeight += EditorGUIUtility.standardVerticalSpacing + childHeight;
                }
            }

            return totalHeight;
        }
    }
}