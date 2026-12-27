using System;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace CustomAttributes
{
    /// <summary>
    /// Creates a button that occupies a separate line. To use this attribute, create a dummy serialized property of any type and apply the StandaloneButton attribute to it. The button will be drawn in place of this property.
    /// </summary>
    [AttributeUsage(AttributeTargets.Field)]
    public class StandaloneButtonAttribute : PropertyAttribute
    {
        private const bool DEFAULT_UNDO_RECORD_OBJECTS = true;
        private const bool DEFAULT_DELAYED = false;
        private const int DEFAULT_FONT_SIZE = 12;
        private const float DEFAULT_WIDTH = float.PositiveInfinity;
        private const float DEFAULT_INDENT = 0f;
        
        public readonly string Title;
        public readonly string MethodName;
        public readonly bool UndoRecordObjects;
        public readonly bool Delayed;
        public readonly int FontSize;
        public readonly float Width;
        public readonly float TopIndent;
        public readonly float BottomIndent;
        
        /// <param name="undoRecordObjects">whether to call Undo.RecordObjects before the callback invocation (ignored when using a callback with a SerializedProperty parameter)</param>
        /// <param name="delayed">whether to delay the callback invocation until the editor UI completes its rendering</param>
        /// <param name="width">desired button width in pixels. To make it match the title width, set it to 0f. To stretch it across the entire width of the window, set it to float.PositiveInfinity.</param>
        /// <param name="topIndent">space in pixel from the top property</param>
        /// <param name="bottomIndent">space in pixel from the bottom property</param>
        public StandaloneButtonAttribute(string title, string methodName, 
            bool undoRecordObjects = DEFAULT_UNDO_RECORD_OBJECTS, bool delayed = DEFAULT_DELAYED,
            int fontSize = DEFAULT_FONT_SIZE, float width = DEFAULT_WIDTH, float topIndent = DEFAULT_INDENT,
            float bottomIndent = DEFAULT_INDENT)
        {
            Title = title;
            MethodName = methodName;
            UndoRecordObjects = undoRecordObjects;
            Delayed = delayed;
            FontSize = fontSize;
            Width = width;
            TopIndent = topIndent;
            BottomIndent = bottomIndent;
        }
        
        /// <param name="undoRecordObjects">whether to call Undo.RecordObjects before the callback invocation (ignored when using a callback with a SerializedProperty parameter)</param>
        /// <param name="delayed">whether to delay the callback invocation until the editor UI completes its rendering</param>
        /// <param name="width">desired button width in pixels. To make it match the title width, set it to 0f. To stretch it across the entire width of the window, set it to float.PositiveInfinity.</param>
        /// <param name="topIndent">space in pixel from the top property</param>
        /// <param name="bottomIndent">space in pixel from the bottom property</param>
        public StandaloneButtonAttribute(string methodName, bool undoRecordObjects = DEFAULT_UNDO_RECORD_OBJECTS,
            bool delayed = DEFAULT_DELAYED, int fontSize = DEFAULT_FONT_SIZE, float width = DEFAULT_WIDTH,
            float topIndent = DEFAULT_INDENT, float bottomIndent = DEFAULT_INDENT)
        {
            #if UNITY_EDITOR
            Title = ObjectNames.NicifyVariableName(methodName);
            #else
            Title = methodName;
            #endif
            MethodName = methodName;
            UndoRecordObjects = undoRecordObjects;
            Delayed = delayed;
            FontSize = fontSize;
            Width = width;
            TopIndent = topIndent;
            BottomIndent = bottomIndent;
        }
    }
}