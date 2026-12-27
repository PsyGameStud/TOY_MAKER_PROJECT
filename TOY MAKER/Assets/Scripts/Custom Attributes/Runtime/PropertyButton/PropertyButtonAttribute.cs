using System;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace CustomAttributes
{
    /// <summary>
    /// Adds a button to the right of the property
    /// </summary>
    [AttributeUsage(AttributeTargets.Field, AllowMultiple = true)]
    public class PropertyButtonAttribute : PropertyAttribute
    {
        private const bool DEFAULT_UNDO_RECORD_OBJECTS = true;
        private const bool DEFAULT_DELAYED = false;
        
        public readonly string Title;
        public readonly string Tooltip;
        public readonly string MethodName;
        public readonly bool UndoRecordObjects;
        public readonly bool Delayed;
        
        /// <param name="undoRecordObjects">whether to call Undo.RecordObjects before the callback invocation (ignored when using a callback with a SerializedProperty parameter)</param>
        /// <param name="delayed">whether to delay the callback invocation until the editor UI completes its rendering</param>
        public PropertyButtonAttribute(string methodName, bool undoRecordObjects = DEFAULT_UNDO_RECORD_OBJECTS,
            bool delayed = DEFAULT_DELAYED)
        {
            #if UNITY_EDITOR
            Title = ObjectNames.NicifyVariableName(methodName);
            #else
            Title = methodName;
            #endif
            Tooltip = string.Empty;
            MethodName = methodName;
            UndoRecordObjects = undoRecordObjects;
            Delayed = delayed;
            order += AttributeOrders.PROPERTY_BUTTON;
        }
        
        /// <param name="undoRecordObjects">whether to call Undo.RecordObjects before the callback invocation (ignored when using a callback with a SerializedProperty parameter)</param>
        /// <param name="delayed">whether to delay the callback invocation until the editor UI completes its rendering</param>
        public PropertyButtonAttribute(string title, string methodName,
            bool undoRecordObjects = DEFAULT_UNDO_RECORD_OBJECTS, bool delayed = DEFAULT_DELAYED)
        {
            Title = title;
            Tooltip = string.Empty;
            MethodName = methodName;
            UndoRecordObjects = undoRecordObjects;
            Delayed = delayed;
            order += AttributeOrders.PROPERTY_BUTTON;
        }
        
        /// <param name="undoRecordObjects">whether to call Undo.RecordObjects before the callback invocation (ignored when using a callback with a SerializedProperty parameter)</param>
        /// <param name="delayed">whether to delay the callback invocation until the editor UI completes its rendering</param>
        public PropertyButtonAttribute(string title, string tooltip, string methodName,
            bool undoRecordObjects = DEFAULT_UNDO_RECORD_OBJECTS, bool delayed = DEFAULT_DELAYED)
        {
            Title = title;
            Tooltip = tooltip;
            MethodName = methodName;
            UndoRecordObjects = undoRecordObjects;
            Delayed = delayed;
            order += AttributeOrders.PROPERTY_BUTTON;
        }
    }
}