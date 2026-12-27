using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;

/*
    Possible semantics:
    
    static void MethodName()					// no Undo.RecordObjects
    void MethodName()							// Undo.RecordObjects
    void Method(SerializedProperty property)	// no Undo.RecordObjects 
*/

namespace CustomAttributes
{
    [CustomPropertyDrawer(typeof(StandaloneButtonAttribute))]
    public partial class StandaloneButtonDrawer : PropertyDrawer
    {
        private delegate void OnButtonClickedDelegate(SerializedProperty sourceProperty, object[] declaringObjects,
            SerializedProperty[] splitProperties);
        
        private OnButtonClickedDelegate _onButtonClicked;

        /// <summary>
        /// The main method we should call when the button was clicked
        /// </summary>
        private void OnButtonClicked(SerializedProperty property, StandaloneButtonAttribute atr)
        {
            _onButtonClicked ??= CacheCallback(property, atr);
            
            if (atr.Delayed)
            {
                SerializedProperty propertyCopy = property.Copy();
                EditorApplication.delayCall += () =>
                {
                    SerializedObject so = propertyCopy.serializedObject;
                    so.ApplyModifiedProperties();
                    so.Update();

                    // propertyCopy.TryGetParent(out SerializedProperty parent);
                    // _onButtonClicked(propertyCopy, propertyCopy.GetDeclaringObjects(), parent.Split());
                    
                    _onButtonClicked(propertyCopy, propertyCopy.GetDeclaringObjects(), propertyCopy.Split());
                    
                    so.ApplyModifiedProperties();
                    so.Update();
                };
            }
            else
            {
                // property.TryGetParent(out SerializedProperty parent);
                // _onButtonClicked(property, property.GetDeclaringObjects(), parent.Split());
                
                _onButtonClicked(property, property.GetDeclaringObjects(), property.Split());
            }
        }
        
        // this monster caches a suitable callback
        private OnButtonClickedDelegate CacheCallback(SerializedProperty property, StandaloneButtonAttribute atr)
        {
            Type declaringType = fieldInfo.DeclaringType;
            
            MethodInfo methodInfo = declaringType.FindMembers(MemberTypes.Method,
                    BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic,
                    IsCallbackMethod, atr.MethodName).FirstOrDefault() as MethodInfo;
            
            if (methodInfo == null)
            {
                // error: method not found
                Debug.LogWarning(
                    $"An error occured when evaluating {atr.GetType().Name} applied to field {property.name}.\n" +
                    $"Could not find a method \"{atr.MethodName}\" at {declaringType.FullName}.");
                return FailedCallback;
            }
            
            // check return type, params, etc.

            ParameterInfo[] parameters = methodInfo.GetParameters();
            
            if (parameters.Length == 0)
            {
                if (methodInfo.IsStatic)
                {
                    // void static Method()
                    return GetStaticNoArgsCallback(methodInfo);
                }

                // void Method()
                return atr.UndoRecordObjects ? GetNoArgsUndoCallback(methodInfo) : GetNoArgsNoUndoCallback(methodInfo);
            }
            
            if (methodInfo.IsStatic)
            {
                // error: static method with parameters are not supported
                Debug.LogWarning(
                    $"An error occured when evaluating {atr.GetType().Name} applied to field {property.name}.\n" +
                    $"Static methods with parameters are not supported: {methodInfo}.");
                return FailedCallback;
            }
            
            if (parameters.Length == 1)
            {
                if (parameters[0].ParameterType == typeof(SerializedProperty))
                {
                    // void Method(SerializedProperty)
                    return GetPropArgCallback(methodInfo);
                }
                
                // error: invalid parameter type
                Debug.LogWarning(
                    $"An error occured when evaluating {atr.GetType().Name} applied to field {property.name}.\n" +
                    $"The parameter must be of type SerializedProperty: {methodInfo}.");
                return FailedCallback;
            }
            
            // error: more than 1 parameter
            Debug.LogWarning(
                $"An error occured when evaluating {atr.GetType().Name} applied to field {property.name}.\n" +
                $"Multiple parameters are not supported: {methodInfo}.");
            return FailedCallback;

            bool IsCallbackMethod(MemberInfo inspectedMemberInfo, object methodName)
            {
                return inspectedMemberInfo.Name == (string)methodName;
            }
            
            void FailedCallback(SerializedProperty sourceProperty, object[] declaringObjects,
                SerializedProperty[] splitProperties) { }
        }

        // CALLBACKS
        
        // void Method() : undoRecordObjects: true
        private OnButtonClickedDelegate GetNoArgsUndoCallback(MethodInfo methodInfo)
        {
            return (sourceProperty, declaringObjects, _) =>
            {
                Undo.RecordObjects(sourceProperty.serializedObject.targetObjects,
                    $"{preferredLabel} Button Clicked");
                    
                foreach (object declaringObject in declaringObjects)
                {
                    methodInfo.Invoke(declaringObject, null);
                }
            };
        }
        
        // void Method() : undoRecordObjects: false
        private static OnButtonClickedDelegate GetNoArgsNoUndoCallback(MethodInfo methodInfo)
        {
            return (_, declaringObjects, _) =>
            {
                foreach (object declaringObject in declaringObjects)
                {
                    methodInfo.Invoke(declaringObject, null);
                }
            };
        }
        
        // void static Method()
        private static OnButtonClickedDelegate GetStaticNoArgsCallback(MethodInfo methodInfo)
        {
            return (_, _, _) =>
            {
                methodInfo.Invoke(null, null);
            };
        }
        
        // void Method(SerializedProperty)
        private static OnButtonClickedDelegate GetPropArgCallback(MethodInfo methodInfo)
        {
            object[] args = new object[1];
            return (_, declaringObjects, splitProperties) =>
            {
                for (int i = 0; i < declaringObjects.Length; i++)
                {
                    SerializedProperty splitProperty = splitProperties[i];
                    splitProperty.serializedObject.Update();
                    args[0] = splitProperty;
                    methodInfo.Invoke(declaringObjects[i], args);
                    splitProperty.serializedObject.ApplyModifiedProperties();
                    splitProperty.serializedObject.Update();
                }
            };
        }
    }
}