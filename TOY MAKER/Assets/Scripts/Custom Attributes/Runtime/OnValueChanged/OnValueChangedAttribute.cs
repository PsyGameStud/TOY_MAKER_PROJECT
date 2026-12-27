using System;
using UnityEngine;

namespace CustomAttributes
{
    /// <summary>
    /// Calls the specified method if the property value has changed
    /// </summary>
    [AttributeUsage(AttributeTargets.Field)]
    public class OnValueChangedAttribute : PropertyAttribute
    {
        public readonly string MethodName;
        public readonly bool UndoRecordObjects;
        public readonly bool Delayed;
        
        /// <param name="undoRecordObjects">whether to call Undo.RecordObjects before the callback invocation (ignored when using a callback with a SerializedProperty parameter)</param>
        /// <param name="delayed">whether to delay the callback invocation until the editor UI completes its rendering</param>
        public OnValueChangedAttribute(string methodName, bool undoRecordObjects = true, bool delayed = false)
        {
            MethodName = methodName;
            UndoRecordObjects = undoRecordObjects;
            Delayed = delayed;
            order += AttributeOrders.ON_VALUE_CHANGED;
        }
    }
}