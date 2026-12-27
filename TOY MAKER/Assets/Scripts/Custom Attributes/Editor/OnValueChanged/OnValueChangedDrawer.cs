using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;

/*
    possible semantics:
    
    [static] void Method()                                         Undo.RecordObjects      no sourceValue
    void Method(object sourceValue)                                Undo.RecordObjects      sourceValue
    void Method(SerializedProperty property)                       no Undo.RecordObjects   no sourceValue
    void Method(SerializedProperty property, object sourceValue)   no Undo.RecordObjects   sourceValue
    void Method(object sourceValue, SerializedProperty property)   no Undo.RecordObjects   sourceValue
*/

namespace CustomAttributes
{
    [CustomPropertyDrawer(typeof(OnValueChangedAttribute))]
    public partial class OnValueChangedDrawer : PropertyDrawer
    {
        private delegate object[] CollectSourceValuesDelegate(SerializedProperty[] splitProperties);
        private delegate void OnValueChangedDelegate(SerializedProperty sourceProperty, object[] declaringObjects,
            SerializedProperty[] splitProperties, object[] sourceValues);
        
        private CollectSourceValuesDelegate _collectSourceValues;
        private OnValueChangedDelegate _onValueChanged;
        
        /// <summary>
        /// The main method we should call when changes occur. It will find an appropriate callback for our semantics.
        /// </summary>
        private void OnValueChanged(SerializedProperty sourceProperty, OnValueChangedAttribute atr,
            SerializedProperty[] splitProperties, object[] sourceValues)
        {
            if (_onValueChanged == null)
            {
                CacheMethods(sourceProperty, atr, out _collectSourceValues, out _onValueChanged);
            }
            
            if (atr.Delayed)
            {
                SerializedProperty propertyCopy = sourceProperty.Copy();
                EditorApplication.delayCall += () =>
                {
                    SerializedObject so = propertyCopy.serializedObject;
                    so.ApplyModifiedProperties();
                    so.Update();
                    _onValueChanged(propertyCopy, propertyCopy.GetDeclaringObjects(), splitProperties, sourceValues);
                    so.ApplyModifiedProperties();
                    // so.Update();
                };
            }
            else
            {
                _onValueChanged(sourceProperty, sourceProperty.GetDeclaringObjects(), splitProperties, sourceValues);
            }
        }

        /// <summary>
        /// The main method we should call before drawing the property. It will collect each individual source values if necessary.
        /// </summary>
        private object[] CollectSourceValues(SerializedProperty sourceProperty, OnValueChangedAttribute atr,
            SerializedProperty[] splitProperties)
        {
            if (_collectSourceValues == null)
            {
                CacheMethods(sourceProperty, atr, out _collectSourceValues, out _onValueChanged);
            }
            
            return _collectSourceValues(splitProperties);
        }
        
        // INTERNAL
        
        // This monster will find the right way to invoke our method and put it to delegates
        private void CacheMethods(SerializedProperty property, OnValueChangedAttribute atr,
            out CollectSourceValuesDelegate collectSourceValues, out OnValueChangedDelegate onValueChanged)
        {
            Type declaringType = fieldInfo.DeclaringType;
            
            MethodInfo methodInfo = declaringType.FindMembers(MemberTypes.Method,
                BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic |
                BindingFlags.DeclaredOnly, IsCallbackMethod, atr.MethodName).FirstOrDefault() as MethodInfo;

            bool IsCallbackMethod(MemberInfo inspectedMethodInfo, object methodName)
            {
                return inspectedMethodInfo.Name == (string)methodName;
            }

            if (methodInfo == null)
            {
                // error: method not found
                Debug.LogWarning($"An error occured when evaluating {atr.GetType().Name} applied to field {property.name}.\nCould not find a method \"{atr.MethodName}\" at {declaringType.FullName}.");
                GetFailedMethods(out collectSourceValues, out onValueChanged);
                return;
            }

            if (methodInfo.ReturnType != typeof(void))
            {
                // error: method does not return void
                Debug.LogWarning($"An error occured when evaluating {atr.GetType().Name} applied to field {property.name}.\nMethod return type must be void: {methodInfo}.");
                GetFailedMethods(out collectSourceValues, out onValueChanged);
                return;
            }
            
            ParameterInfo[] parameters = methodInfo.GetParameters();
            
            if (parameters.Length == 0)
            {
                // void MethodName()
                GetMethodsNoArgs(atr, methodInfo, out collectSourceValues, out onValueChanged);
                return;
            }
            
            if (methodInfo.IsStatic)
            {
                // error: static methods with parameters are not supported
                Debug.LogWarning($"An error occured when evaluating {atr.GetType().Name} applied to field {property.name}.\nStatic methods with parameters are not supported: {methodInfo}.");
                GetFailedMethods(out collectSourceValues, out onValueChanged);
                return;
            }
            
            if (parameters.Length == 1)
            {
                if (parameters[0].ParameterType == typeof(SerializedProperty))
                {
                    // void MethodName(SerializedProperty)
                    GetMethodsPropArg(methodInfo, out collectSourceValues, out onValueChanged);
                    return;
                }
                
                if (parameters[0].ParameterType.IsAssignableFrom(typeof(object)))
                {
                    // void MethodName(object)
                    GetMethodsValArg(atr, methodInfo, out collectSourceValues, out onValueChanged);
                    return;
                }
                
                // error: invalid parameter type
                Debug.LogWarning($"An error occured when evaluating {atr.GetType().Name} applied to field {property.name}.\nThe parameter must be of type object or SerializedProperty: {methodInfo}.");
                GetFailedMethods(out collectSourceValues, out onValueChanged);
                return;
            }
            
            if (parameters.Length == 2)
            {
                if (parameters[0].ParameterType == typeof(SerializedProperty) &&
                    parameters[1].ParameterType.IsAssignableFrom(typeof(object)))
                {
                    // void MethodName(SerializedProperty, object)
                    GetMethodsPropValArgs(methodInfo, out collectSourceValues, out onValueChanged);
                    return;
                }

                if (parameters[0].ParameterType.IsAssignableFrom(typeof(object)) &&
                    parameters[1].ParameterType == typeof(SerializedProperty))
                {
                    // void MethodName(object, SerializedProperty)
                    GetMethodsValPropArgs(methodInfo, out collectSourceValues, out onValueChanged);
                    return;
                }
                
                // error: invalid parameters type
                Debug.LogWarning($"An error occured when evaluating {atr.GetType().Name} applied to field {property.name}.\nThe parameters must be of type (object, SerializedProperty) or (SerializedProperty, object): {methodInfo}.");
                GetFailedMethods(out collectSourceValues, out onValueChanged);
                return;
            }
            
            // error: invalid parameter count
            Debug.LogWarning($"An error occured when evaluating {atr.GetType().Name} applied to field {property.name}.\nThe method has more than 2 parameters: {methodInfo}.");
            GetFailedMethods(out collectSourceValues, out onValueChanged);
            return;

            void GetFailedMethods(out CollectSourceValuesDelegate collectSourceValuesMethod,
                out OnValueChangedDelegate onValueChangedMethods)
            {
                collectSourceValuesMethod = DontCollectSourceValues;
                onValueChangedMethods = (_, _, _, _) => { };
            }
        }
        
        // POSSIBLE COLLECT VALUES METHODS:
        
        private static object[] DoCollectSourceValues(SerializedProperty[] splitProperties)
        {
            object[] sourceValues = new object[splitProperties.Length];
            for (int i = 0; i < splitProperties.Length; i++)
            {
                sourceValues[i] = splitProperties[i].boxedValue;
            }
            return sourceValues;
        }
        
        private static object[] DontCollectSourceValues(SerializedProperty[] splitProperties) => null;
        
        // Callbacks for [static] void OnValueChanged()
        private void GetMethodsNoArgs(OnValueChangedAttribute atr, MethodInfo methodInfo,
            out CollectSourceValuesDelegate collectSourceValuesMethod, out OnValueChangedDelegate onValueChangedMethod)
        {
            collectSourceValuesMethod = DontCollectSourceValues;
            
            if (methodInfo.IsStatic)
            {
                onValueChangedMethod = (_, _, _, _) =>
                {
                    methodInfo.Invoke(null, null);
                };
            }
            else
            {
                if (atr.UndoRecordObjects)
                {
                    onValueChangedMethod = (sourceProperty, declaringObjects, _, _) =>
                    {
                        Undo.RecordObjects(sourceProperty.serializedObject.targetObjects,
                            $"{preferredLabel} Value Changed");

                        foreach (object declaringObject in declaringObjects)
                        {
                            methodInfo.Invoke(declaringObject, null);
                        }
                    };
                }
                else
                {
                    onValueChangedMethod = (_, declaringObjects, _, _) =>
                    {
                        foreach (object declaringObject in declaringObjects)
                        {
                            methodInfo.Invoke(declaringObject, null);
                        }
                    };
                }
            }
        }
        
        // Callbacks for void OnValueChanged(object sourceValue)
        private void GetMethodsValArg(OnValueChangedAttribute atr, MethodInfo methodInfo,
            out CollectSourceValuesDelegate collectSourceValuesMethod, out OnValueChangedDelegate onValueChangedMethod)
        {
            collectSourceValuesMethod = DoCollectSourceValues;
            
            object[] args = new object[1];
            
            if (atr.UndoRecordObjects)
            {
                onValueChangedMethod = (sourceProperty, declaringObjects, _, sourceValues) =>
                {
                    Undo.RecordObjects(sourceProperty.serializedObject.targetObjects,
                        $"{preferredLabel} Value Changed");
                    
                    for (int i = 0; i < declaringObjects.Length; i++)
                    {
                        args[0] = sourceValues[i];
                        methodInfo.Invoke(declaringObjects[i], args);
                    }
                };
            }
            else
            {
                onValueChangedMethod = (_, declaringObjects, _, sourceValues) =>
                {
                    for (int i = 0; i < declaringObjects.Length; i++)
                    {
                        args[0] = sourceValues[i];
                        methodInfo.Invoke(declaringObjects[i], args);
                    }
                };
            }
        }
        
        // Callbacks for void OnValueChanged(SerializedProperty property)
        private void GetMethodsPropArg(MethodInfo methodInfo, out CollectSourceValuesDelegate collectSourceValuesMethod, out OnValueChangedDelegate onValueChangedMethod)
        {
            object[] args = new object[1];

            collectSourceValuesMethod = DontCollectSourceValues;
            
            onValueChangedMethod = (_, declaringObjects, splitProperties, _) =>
            {
                for (int i = 0; i < declaringObjects.Length; i++)
                {
                    SerializedProperty splitProperty = splitProperties[i];
                    args[0] = splitProperty;
                    splitProperty.serializedObject.Update();
                    methodInfo.Invoke(declaringObjects[i], args);
                    splitProperty.serializedObject.ApplyModifiedProperties();
                }
            };
        }
        
        // Callbacks for void OnValueChanged(object sourceValue, SerializedProperty property)
        private void GetMethodsValPropArgs(MethodInfo methodInfo, out CollectSourceValuesDelegate collectSourceValuesMethod, out OnValueChangedDelegate onValueChangedMethod)
        {
            collectSourceValuesMethod = DoCollectSourceValues;
            
            object[] args = new object[2];
            
            onValueChangedMethod = (_, declaringObjects, splitProperties, sourceValues) =>
            {
                for (int i = 0; i < declaringObjects.Length; i++)
                {
                    SerializedProperty splitProperty = splitProperties[i];
                    args[0] = sourceValues[i];
                    args[1] = splitProperty;
                    splitProperty.serializedObject.Update();
                    methodInfo.Invoke(declaringObjects[i], args);
                    splitProperty.serializedObject.ApplyModifiedProperties();
                }
            };
        }
        
        // Callbacks for void OnValueChanged(SerializedProperty property, object sourceValue)
        private void GetMethodsPropValArgs(MethodInfo methodInfo,
            out CollectSourceValuesDelegate collectSourceValuesMethod, out OnValueChangedDelegate onValueChangedMethod)
        {
            collectSourceValuesMethod = DoCollectSourceValues;
            
            object[] args = new object[2];
            
            onValueChangedMethod = (_, declaringObjects, splitProperties, sourceValues) =>
            {
                for (int i = 0; i < declaringObjects.Length; i++)
                {
                    SerializedProperty splitProperty = splitProperties[i];
                    args[0] = splitProperty;
                    args[1] = sourceValues[i];
                    splitProperty.serializedObject.Update();
                    methodInfo.Invoke(declaringObjects[i], args);
                    splitProperty.serializedObject.ApplyModifiedProperties();
                }
            };
        }
    }
}