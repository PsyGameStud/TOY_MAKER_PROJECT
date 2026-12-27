using System;
using System.Collections.Generic;
using System.Reflection;

namespace CustomAttributes
{
    public static class FieldInfoExtensions
    {
        public static Type GetSerializedFieldType(this FieldInfo fieldInfo)
        {
            Type fieldType = fieldInfo.FieldType;
            
            // Check if it's an array
            if (fieldType.IsArray)
                return fieldType.GetElementType();
            
            // Check if it's a list
            if (fieldType.IsGenericType && fieldType.GetGenericTypeDefinition() == typeof(List<>))
                return fieldType.GetGenericArguments()[0];
            
            // this is not a list or array
            return fieldType;
        }
    }
}
