using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using Object = UnityEngine.Object;

namespace CustomAttributes
{
    [CustomPropertyDrawer(typeof(ExpandableAttribute))]
    public partial class ExpandableDrawer : PropertyDrawer
    {
        private static readonly string INVALID_TYPE_MESSAGE =
            $"{nameof(ExpandableAttribute)} is only compatible with the types derived from UnityEngine.Object.";
        
        /// <summary>
        /// Builds a serialized object for editing the expandable instances of UnityEngine.Object
        /// </summary>
        private SerializedObject GetExpandableSerializedObject(SerializedProperty property)
        {
            HashSet<Object> editedExpandableObjects = new();
            
            foreach (Object obj in property.serializedObject.targetObjects)
            {
                SerializedObject instanceSO = new(obj);
                Object instance = instanceSO.FindProperty(property.propertyPath).objectReferenceValue;
                if (instance)
                {
                    editedExpandableObjects.Add(instance);
                }
            }
                
            return editedExpandableObjects.Count > 0
                ? new SerializedObject(editedExpandableObjects.ToArray())
                : null;
        }
    }
}