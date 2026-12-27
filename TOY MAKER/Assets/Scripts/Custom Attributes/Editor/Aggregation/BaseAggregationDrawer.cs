using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

// TODO: callbacks may be transferred to another file. Flags callbacks may be split depending on atr.FlagsComparison

namespace CustomAttributes
{
    public abstract class BaseAggregationDrawer : PropertyDrawer
    {
        private delegate bool AggregationDelegate(SerializedProperty sourceProperty);
        
        private AggregationDelegate _aggregationMethod;
        
        protected bool AggregateCondition(SerializedProperty property)
        {
            _aggregationMethod ??= GetConditionAggregationMethod(property);
            return _aggregationMethod(property);
        }
        
        // called only once
        // finds method
        // chooses the suitable aggregation method for it
        private AggregationDelegate GetConditionAggregationMethod(SerializedProperty property)
        {
            BaseAggregationAttribute atr = (BaseAggregationAttribute)attribute;
        
            MemberInfo memberInfo = fieldInfo.DeclaringType.FindMembers(
                MemberTypes.Field | MemberTypes.Method | MemberTypes.Property,
                BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic,
                IsConditionMember, atr.MemberName).FirstOrDefault();

            if (memberInfo == null)
            {
                // error: no member found
                Debug.LogWarning($"An error occured when evaluating {atr.GetType().Name} applied to field {property.name}.\nCould not find a field, a method, or a property \"{atr.MemberName}\" at {fieldInfo.DeclaringType.FullName}.");
                return FailedAggregationMethod;
            }
            
            if (memberInfo is PropertyInfo propertyInfo)
            {
                MethodInfo propertyGetterInfo = propertyInfo.GetMethod;

                if (propertyGetterInfo == null)
                {
                    // error: property has no getter
                    Debug.LogWarning($"An error occured when evaluating {atr.GetType().Name} applied to field {property.name}.\nProperty has no getter: {memberInfo}.");
                    return FailedAggregationMethod;
                }

                memberInfo = propertyGetterInfo;
            }
            
            switch (memberInfo.MemberType)
            {
                case MemberTypes.Field:
                    
                    FieldInfo fieldInfo = (FieldInfo)memberInfo;
                    
                    // UnityEngine.Object bool field
                    if (fieldInfo.FieldType == typeof(bool))
                    {
                        if (fieldInfo.IsStatic)
                        {
                            return _ => GetStaticBoolField(fieldInfo);
                        }
                        else
                        {
                            return atr.MultiEditingConditionAggregation == ConditionAggregation.And
                                ? prop => AggregateBoolFieldWithAnd(prop, fieldInfo)
                                : prop => AggregateBoolFieldWithOr(prop, fieldInfo);
                        }
                    }
                    
                    // UnityEngine.Object field
                    if (typeof(Object).IsAssignableFrom(fieldInfo.FieldType))
                    {
                        if (fieldInfo.IsStatic)
                        {
                            return _ => GetStaticUnityObjectField(fieldInfo);
                        }
                        else
                        {
                            return atr.MultiEditingConditionAggregation == ConditionAggregation.And
                                ? prop => AggregateUnityObjectFieldWithAnd(prop, fieldInfo)
                                : prop => AggregateUnityObjectFieldWithOr(prop, fieldInfo);
                        }
                    }

                    if (fieldInfo.FieldType.IsEnum)
                    {
                        // check if atr has EnumValue
                        if (atr.EnumValue is null)
                        {
                            // error: enum value was not specified
                            Debug.LogWarning($"An error occured when evaluating {atr.GetType().Name} applied to field {property.name}.\nNo enum value specified: {fieldInfo}.");
                            return FailedAggregationMethod;
                        }
                        
                        // check if EnumValue is of the same type that the provided field
                        if (atr.EnumValue.GetType() != fieldInfo.FieldType)
                        {
                            // error: enum field and enum values are of different types
                            Debug.LogWarning($"An error occured when evaluating {atr.GetType().Name} applied to field {property.name}.\nThe provided field and enum value are of different types: {fieldInfo}.");
                            return FailedAggregationMethod;
                        }

                        if (Attribute.GetCustomAttribute(fieldInfo.FieldType, typeof(FlagsAttribute)) is FlagsAttribute)
                        {
                            // enum marked with System.Flags attribute
                            if (fieldInfo.IsStatic)
                            {
                                return _ => GetStaticFlagsField(fieldInfo, atr);
                            }
                            else
                            {
                                return atr.MultiEditingConditionAggregation == ConditionAggregation.And
                                    ? prop => AggregateFlagsFieldWithAnd(prop, fieldInfo, atr)
                                    : prop => AggregateFlagsFieldWithOr(prop, fieldInfo, atr);
                            }
                        }
                        else
                        {
                            // regular enum
                            if (fieldInfo.IsStatic)
                            {
                                return _ => GetStaticEnumField(fieldInfo, atr.EnumValue);
                            }
                            else
                            {
                                return atr.MultiEditingConditionAggregation == ConditionAggregation.And
                                    ? prop => AggregateEnumFieldWithAnd(prop, fieldInfo, atr.EnumValue)
                                    : prop => AggregateEnumFieldWithOr(prop, fieldInfo, atr.EnumValue);
                            }
                        }
                    }
                    
                    // error: unacceptable field type
                    Debug.LogWarning($"An error occured when evaluating {atr.GetType().Name} applied to field {property.name}.\nField type must bo bool, derived from UnityEngine.Object, or enum: {fieldInfo}.");
                    return FailedAggregationMethod;
                
                case MemberTypes.Method:

                    MethodInfo methodInfo = (MethodInfo)memberInfo;
                    
                    // abstract, virtual ???
                    
                    if (methodInfo.IsGenericMethod)
                    {
                        // error: method is generic
                        Debug.LogWarning($"An error occured when evaluating {atr.GetType().Name} applied to field {property.name}.\nMethod must not be generic: {methodInfo}.");
                        return FailedAggregationMethod;
                    }
                    
                    if (methodInfo.GetParameters().Length > 0)
                    {
                        // error: method has parameters
                        Debug.LogWarning($"An error occured when evaluating {atr.GetType().Name} applied to field {property.name}.\nMethod must have no parameters: {methodInfo}.");
                        return FailedAggregationMethod;
                    }
                    
                    // method returns bool
                    if (methodInfo.ReturnType == typeof(bool))
                    {
                        if (methodInfo.IsStatic)
                        {
                            return _ => InvokeStaticBoolMethod(methodInfo);
                        }
                        else
                        {
                            return atr.MultiEditingConditionAggregation == ConditionAggregation.And
                                ? prop => AggregateBoolMethodWithAnd(prop, methodInfo)
                                : prop => AggregateBoolMethodWithOr(prop, methodInfo);
                        }
                    }
                    
                    // method returns UnityEngine.Object
                    if (typeof(Object).IsAssignableFrom(methodInfo.ReturnType))
                    {
                        if (methodInfo.IsStatic)
                        {
                            return _ => InvokeStaticUnityObjectMethod(methodInfo);
                        }
                        else
                        {
                            return atr.MultiEditingConditionAggregation == ConditionAggregation.And
                                ? prop => AggregateUnityObjectMethodWithAnd(prop, methodInfo)
                                : prop => AggregateUnityObjectMethodWithOr(prop, methodInfo);
                        }
                    }
                    
                    // method returns enum
                    if (methodInfo.ReturnType.IsEnum)
                    {
                        // check if atr has EnumValue
                        if (atr.EnumValue is null)
                        {
                            // error: enum value was not specified
                            Debug.LogWarning($"An error occured when evaluating {atr.GetType().Name} applied to field {property.name}.\nNo enum value specified: {methodInfo}.");
                            return FailedAggregationMethod;
                        }
                        
                        // check if EnumValue is of the same type that the provided method return type
                        if (atr.EnumValue.GetType() != methodInfo.ReturnType)
                        {
                            // error: enum field and enum values are of different types
                            Debug.LogWarning($"An error occured when evaluating {atr.GetType().Name} applied to field {property.name}.\nThe provided method return type and enum value are of different types: {methodInfo}.");
                            return FailedAggregationMethod;
                        }

                        if (Attribute.GetCustomAttribute(methodInfo.ReturnType, typeof(FlagsAttribute)) is
                            FlagsAttribute)
                        {
                            // enum marked with System.Flags attribute
                            if (methodInfo.IsStatic)
                            {
                                return _ => InvokeStaticFlagsMethod(methodInfo, atr);
                            }
                            else
                            {
                                return atr.MultiEditingConditionAggregation == ConditionAggregation.And
                                    ? prop => AggregateFlagsMethodWithAnd(prop, methodInfo, atr)
                                    : prop => AggregateFlagsMethodWithOr(prop, methodInfo, atr);
                            }
                        }
                        else
                        {
                            // regular enum
                            if (methodInfo.IsStatic)
                            {
                                return _ => InvokeStaticEnumMethod(methodInfo, atr.EnumValue);
                            }
                            else
                            {
                                return atr.MultiEditingConditionAggregation == ConditionAggregation.And
                                    ? prop => AggregateEnumMethodWithAnd(prop, methodInfo, atr.EnumValue)
                                    : prop => AggregateEnumMethodWithOr(prop, methodInfo, atr.EnumValue);
                            }
                        }
                    }
                    
                    // error: unacceptable method return type
                    Debug.LogWarning($"An error occured when evaluating {atr.GetType().Name} applied to field {property.name}.\nMethod return type must bool, derived from UnityEngine.Object, or enum: {methodInfo}.");
                    return FailedAggregationMethod;
                
                default:
                    return FailedAggregationMethod;
            }
            
            bool IsConditionMember(MemberInfo inspectedMemberInfo, object memberName)
            {
                return inspectedMemberInfo.Name == (string)memberName;
            }
            
            bool FailedAggregationMethod(SerializedProperty _) => atr.WhatToReturnIfAggregationFailed;
        }
        
        // In AggregateXXX methods, the first boolean (true / false) is used as the aggregator's initial value.
        // We choose it in the way that it won't affect the aggregation result:
        // field1 & field2 & field3 & ...   =   true & (field1 & field2 & field3 & ...)
        // field1 | field2 | field3 | ...   =  false | (field1 | field2 | field3 & ...)
        
        // Fields of type bool:
        
        private static bool GetStaticBoolField(FieldInfo fieldInfo)
        {
            return (bool)fieldInfo.GetValue(null);
        }
        
        private static bool AggregateBoolFieldWithAnd(SerializedProperty property, FieldInfo fieldInfo)
        {
            return property.GetDeclaringObjects().Aggregate(true,
                (current, declaringObject) => current & (bool)fieldInfo.GetValue(declaringObject));
        }
        
        private static bool AggregateBoolFieldWithOr(SerializedProperty property, FieldInfo fieldInfo)
        {
            return property.GetDeclaringObjects().Aggregate(false,
                (current, declaringObject) => current | (bool)fieldInfo.GetValue(declaringObject));
        }
        
        // Fields of type UnityEngine.Object:
        
        private static bool GetStaticUnityObjectField(FieldInfo fieldInfo)
        {
            return fieldInfo.GetValue(null) as Object;
        }
        
        private static bool AggregateUnityObjectFieldWithAnd(SerializedProperty property, FieldInfo fieldInfo)
        {
            return property.GetDeclaringObjects().Aggregate(true,
                (current, declaringObject) => current & fieldInfo.GetValue(declaringObject) as Object);
        }
        
        private static bool AggregateUnityObjectFieldWithOr(SerializedProperty property, FieldInfo fieldInfo)
        {
            return property.GetDeclaringObjects().Aggregate(false,
                (current, declaringObject) => current | fieldInfo.GetValue(declaringObject) as Object);
        }
        
        // Fields of type enum:
        
        private static bool GetStaticEnumField(FieldInfo fieldInfo, object enumValue)
        {
            return fieldInfo.GetValue(null).Equals(enumValue);
        }
        
        private static bool AggregateEnumFieldWithAnd(SerializedProperty property, FieldInfo fieldInfo,
            object enumValue)
        {
            return property.GetDeclaringObjects().Aggregate(true,
                (current, declaringObject) => current & fieldInfo.GetValue(declaringObject).Equals(enumValue));
        }
        
        private static bool AggregateEnumFieldWithOr(SerializedProperty property, FieldInfo fieldInfo, object enumValue)
        {
            return property.GetDeclaringObjects().Aggregate(false,
                (current, declaringObject) => current | fieldInfo.GetValue(declaringObject).Equals(enumValue));
        }
        
        // Fields of type enum marked with System.Flags attribute:
        
        private static bool GetStaticFlagsField(FieldInfo fieldInfo, BaseAggregationAttribute atr)
        {
            object staticValue = fieldInfo.GetValue(null);
            int staticValueAsInt = Convert.ToInt32(staticValue);
            int enumValueAsInt = Convert.ToInt32(atr.EnumValue);
            return atr.FlagsComparison == FlagsComparison.AtLeastOneBitMatches
                ? (staticValueAsInt & enumValueAsInt) != 0
                : (staticValueAsInt & enumValueAsInt) == enumValueAsInt;
        }
        
        private static bool AggregateFlagsFieldWithAnd(SerializedProperty property, FieldInfo fieldInfo,
            BaseAggregationAttribute atr)
        {
            bool current = true;
            int enumValueAsInt = Convert.ToInt32(atr.EnumValue);
            
            foreach (object declaringObject in property.GetDeclaringObjects())
            {
                object instanceValue = fieldInfo.GetValue(declaringObject);
                int instanceValueAsInt = Convert.ToInt32(instanceValue);
                current &= atr.FlagsComparison == FlagsComparison.AtLeastOneBitMatches
                    ? (instanceValueAsInt & enumValueAsInt) != 0
                    : (instanceValueAsInt & enumValueAsInt) == enumValueAsInt;
            }
            
            return current;
        }
        
        private static bool AggregateFlagsFieldWithOr(SerializedProperty property, FieldInfo fieldInfo,
            BaseAggregationAttribute atr)
        {
            bool current = false;
            int enumValueAsInt = Convert.ToInt32(atr.EnumValue);
            
            foreach (object declaringObject in property.GetDeclaringObjects())
            {
                object instanceValue = fieldInfo.GetValue(declaringObject);
                int instanceValueAsInt = Convert.ToInt32(instanceValue);
                current |= atr.FlagsComparison == FlagsComparison.AtLeastOneBitMatches
                    ? (instanceValueAsInt & enumValueAsInt) != 0
                    : (instanceValueAsInt & enumValueAsInt) == enumValueAsInt;
            }

            return current;
        }
        
        // Methods / Property Getters that return bool:
        
        private static bool InvokeStaticBoolMethod(MethodInfo methodInfo)
        {
            return (bool)methodInfo.Invoke(null, null);
        }
        
        private static bool AggregateBoolMethodWithAnd(SerializedProperty property, MethodInfo methodInfo)
        {
            return property.GetDeclaringObjects().Aggregate(true,
                (current, declaringObject) => current & (bool)methodInfo.Invoke(declaringObject, null));
        }
        
        private static bool AggregateBoolMethodWithOr(SerializedProperty property, MethodInfo methodInfo)
        {
            return property.GetDeclaringObjects().Aggregate(false,
                (current, declaringObject) => current | (bool)methodInfo.Invoke(declaringObject, null));
        }
        
        // Methods / Property Getters that return UnityEngine.Object:
        
        private static bool InvokeStaticUnityObjectMethod(MethodInfo methodInfo)
        {
            return methodInfo.Invoke(null, null) as Object;
        }
        
        private static bool AggregateUnityObjectMethodWithAnd(SerializedProperty property, MethodInfo methodInfo)
        {
            return property.GetDeclaringObjects().Aggregate(true,
                (current, declaringObject) => current & methodInfo.Invoke(declaringObject, null) as Object);
        }
        
        private static bool AggregateUnityObjectMethodWithOr(SerializedProperty property, MethodInfo methodInfo)
        {
            return property.GetDeclaringObjects().Aggregate(false,
                (current, declaringObject) => current | methodInfo.Invoke(declaringObject, null) as Object);
        }
        
        // Methods / Property Getters that return enum:
        
        private static bool InvokeStaticEnumMethod(MethodInfo methodInfo, object enumValue)
        {
            return methodInfo.Invoke(null, null).Equals(enumValue);
        }
        
        private static bool AggregateEnumMethodWithAnd(SerializedProperty property, MethodInfo methodInfo,
            object enumValue)
        {
            return property.GetDeclaringObjects().Aggregate(true,
                (current, declaringObject) => current & methodInfo.Invoke(declaringObject, null).Equals(enumValue));
        }
        
        private static bool AggregateEnumMethodWithOr(SerializedProperty property, MethodInfo methodInfo,
            object enumValue)
        {
            return property.GetDeclaringObjects().Aggregate(false,
                (current, declaringObject) => current | methodInfo.Invoke(declaringObject, null).Equals(enumValue));
        }
        
        // Methods / Property Getters that return enum marked with System.Flags attribute:
        
        private static bool InvokeStaticFlagsMethod(MethodInfo methodInfo, BaseAggregationAttribute atr)
        {
            object staticValue = methodInfo.Invoke(null, null);
            int staticValueAsInt = Convert.ToInt32(staticValue);
            int enumValueAsInt = Convert.ToInt32(atr.EnumValue);
            return atr.FlagsComparison == FlagsComparison.AtLeastOneBitMatches
                ? (staticValueAsInt & enumValueAsInt) != 0
                : (staticValueAsInt & enumValueAsInt) == enumValueAsInt;
        }
        
        private static bool AggregateFlagsMethodWithAnd(SerializedProperty property, MethodInfo methodInfo,
            BaseAggregationAttribute atr)
        {
            bool current = true;
            int enumValueAsInt = Convert.ToInt32(atr.EnumValue);
            
            foreach (object declaringObject in property.GetDeclaringObjects())
            {
                object instanceValue = methodInfo.Invoke(declaringObject, null);
                int instanceValueAsInt = Convert.ToInt32(instanceValue);
                current &= atr.FlagsComparison == FlagsComparison.AtLeastOneBitMatches
                    ? (instanceValueAsInt & enumValueAsInt) != 0
                    : (instanceValueAsInt & enumValueAsInt) == enumValueAsInt;
            }

            return current;
        }
        
        private static bool AggregateFlagsMethodWithOr(SerializedProperty property, MethodInfo methodInfo,
            BaseAggregationAttribute atr)
        {
            bool current = false;
            int enumValueAsInt = Convert.ToInt32(atr.EnumValue);
            
            foreach (object declaringObject in property.GetDeclaringObjects())
            {
                object instanceValue = methodInfo.Invoke(declaringObject, null);
                int instanceValueAsInt = Convert.ToInt32(instanceValue);
                current |= atr.FlagsComparison == FlagsComparison.AtLeastOneBitMatches
                    ? (instanceValueAsInt & enumValueAsInt) != 0
                    : (instanceValueAsInt & enumValueAsInt) == enumValueAsInt;
            }

            return current;
        }
    }
}