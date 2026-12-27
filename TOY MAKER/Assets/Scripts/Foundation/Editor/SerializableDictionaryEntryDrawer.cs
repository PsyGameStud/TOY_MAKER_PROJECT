using Core.Foundation.Collections;
using UnityEditor;
using UnityEngine;

namespace Core.Foundation.Editor
{
    /// <summary>
    /// Пара SerializableDictionary в инспекторе — одной строкой: «ключ | значение».
    /// Сложное значение (класс со своими полями) раскрывается под строкой как обычно.
    /// </summary>
    [CustomPropertyDrawer(typeof(SerializableDictionary<,>.Entry))]
    public class SerializableDictionaryEntryDrawer : PropertyDrawer
    {
        private const float KEY_SHARE = 0.4f;
        private const float GAP = 4f;

        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            SerializedProperty key = property.FindPropertyRelative("Key");
            SerializedProperty value = property.FindPropertyRelative("Value");

            float keyHeight = EditorGUI.GetPropertyHeight(key, GUIContent.none, true);
            float valueHeight = EditorGUI.GetPropertyHeight(value, GUIContent.none, true);
            return Mathf.Max(keyHeight, valueHeight);
        }

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            SerializedProperty key = property.FindPropertyRelative("Key");
            SerializedProperty value = property.FindPropertyRelative("Value");

            EditorGUI.BeginProperty(position, label, property);

            int indent = EditorGUI.indentLevel;
            EditorGUI.indentLevel = 0;

            float keyWidth = position.width * KEY_SHARE;
            var keyRect = new Rect(position.x, position.y, keyWidth - GAP, EditorGUI.GetPropertyHeight(key, GUIContent.none, true));
            var valueRect = new Rect(position.x + keyWidth, position.y, position.width - keyWidth, EditorGUI.GetPropertyHeight(value, GUIContent.none, true));

            EditorGUI.PropertyField(keyRect, key, GUIContent.none, true);
            EditorGUI.PropertyField(valueRect, value, GUIContent.none, true);

            EditorGUI.indentLevel = indent;
            EditorGUI.EndProperty();
        }
    }
}
