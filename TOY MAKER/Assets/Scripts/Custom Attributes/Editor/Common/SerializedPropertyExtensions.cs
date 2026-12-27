using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace CustomAttributes
{
    public static class SerializedPropertyExtensions
    {
        /// <summary>
        /// Splits the provided property into the ones corresponding to each individual target object during multi-editing
        /// </summary>
        public static SerializedProperty[] Split(this SerializedProperty property)
        {
            Object[] targetObjects = property.serializedObject.targetObjects;
            int objectsCount = targetObjects.Length;
            SerializedProperty[] instanceProps = new SerializedProperty[objectsCount];

            for (int i = 0; i < objectsCount; i++)
            {
                SerializedObject instanceSO = new(targetObjects[i]);
                instanceProps[i] = instanceSO.FindProperty(property.propertyPath);
            }

            return instanceProps;
        }

        // https://gist.github.com/monry/9de7009689cbc5050c652bcaaaa11daa

        /// <summary>
        /// If this property is nested, returns true and its parent. Else returns false and the provided property itself.
        /// </summary>
        public static bool TryGetParent(this SerializedProperty prop, out SerializedProperty parent)
        {
            string[] propertyPaths = prop.propertyPath.Split('.');
            if (propertyPaths.Length <= 1)
            {
                // parent = prop.Copy();
                parent = prop;
                return false;
            }

            parent = prop.serializedObject.FindProperty(propertyPaths.First());
            for (int index = 1; index < propertyPaths.Length - 1; index++)
            {
                if (propertyPaths[index] == "Array")
                {
                    if (index + 1 == propertyPaths.Length - 1)
                    {
                        // reached the end
                        break;
                    }

                    if (propertyPaths.Length > index + 1 && Regex.IsMatch(propertyPaths[index + 1], "^data\\[\\d+\\]$"))
                    {
                        Match match = Regex.Match(propertyPaths[index + 1], "^data\\[(\\d+)\\]$");
                        int arrayIndex = int.Parse(match.Groups[1].Value);
                        parent = parent.GetArrayElementAtIndex(arrayIndex);
                        index++;
                    }
                }
                else
                {
                    parent = parent.FindPropertyRelative(propertyPaths[index]);
                }
            }

            return true;
        }
        
        /// <summary>
        /// Get the instances of the objects where the field represented by this property is declared
        /// </summary>
        public static object[] GetDeclaringObjects(this SerializedProperty prop)
        {
            Object[] objs = prop.serializedObject.targetObjects;
            HashSet<object> set = new();

            if (TryGetParent(prop, out SerializedProperty parent))
            {
                foreach (Object obj in objs)
                {
                    SerializedProperty instanceParentProp = new SerializedObject(obj).FindProperty(parent.propertyPath);
                    if (instanceParentProp.isArray)
                    {
                        set.Add(obj);
                    }
                    else
                    {
                        object instanceParentObject = instanceParentProp.boxedValue;
                        if (instanceParentObject != null)
                        {
                            set.Add(instanceParentObject);
                        }
                    }
                }
            }
            else
            {
                foreach (Object obj in objs)
                {
                    set.Add(obj);
                }
            }

            return set.ToArray();
        }
    }
}