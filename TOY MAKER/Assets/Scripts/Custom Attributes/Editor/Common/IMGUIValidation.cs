using UnityEditor;

namespace CustomAttributes
{
    /// <summary>
    /// Numeric range validation functions used by Max, MinMax, MinVector, and MaxVector attributes.
    /// </summary>
    public static class IMGUIValidation
    {
        public static void MinInt32(SerializedProperty prop, float min)
        { 
            int minInt32 = MathUtils.RoundToInt32Safely(min);
            if (prop.intValue < minInt32)
                prop.intValue = minInt32;
        }
        
        public static void MinUInt32(SerializedProperty prop, float min)
        {
            uint minUInt32 = MathUtils.RoundToUInt32Safely(min);
            if (prop.uintValue < minUInt32)
                prop.uintValue = minUInt32;
        }
        
        public static void MinInt64(SerializedProperty prop, float min)
        {
            long minInt64 = MathUtils.RoundToInt64Safely(min);
            if (prop.longValue < minInt64)
                prop.longValue = minInt64;
        }
        
        public static void MinUInt64(SerializedProperty prop, float min)
        {
            ulong minUInt64 = MathUtils.RoundToUInt64Safely(min);
            if (prop.ulongValue < minUInt64)
                prop.ulongValue = minUInt64;
        }
        
        public static void MinFloat(SerializedProperty prop, float min)
        {
            if (prop.floatValue < min)
                prop.floatValue = min;
        }
        
        public static void MinDouble(SerializedProperty prop, float min)
        {
            double minDouble = min;
            if (prop.doubleValue < minDouble)
                prop.doubleValue = minDouble;
        }
        
        public static void MaxInt32(SerializedProperty prop, float max)
        { 
            int maxInt32 = MathUtils.RoundToInt32Safely(max);
            if (prop.intValue > maxInt32)
                prop.intValue = maxInt32;
        }
        
        public static void MaxUInt32(SerializedProperty prop, float max)
        {
            uint maxUInt32 = MathUtils.RoundToUInt32Safely(max);
            if (prop.uintValue > maxUInt32)
                prop.uintValue = maxUInt32;
        }
        
        public static void MaxInt64(SerializedProperty prop, float max)
        {
            long maxInt64 = MathUtils.RoundToInt64Safely(max);
            if (prop.longValue > maxInt64)
                prop.longValue = maxInt64;
        }
        
        public static void MaxUInt64(SerializedProperty prop, float max)
        {
            ulong maxUInt64 = MathUtils.RoundToUInt64Safely(max);
            if (prop.ulongValue > maxUInt64)
                prop.ulongValue = maxUInt64;
        }
        
        public static void MaxFloat(SerializedProperty prop, float max)
        {
            if (prop.floatValue > max)
                prop.floatValue = max;
        }
        
        public static void MaxDouble(SerializedProperty prop, float max)
        {
            double maxDouble = max;
            if (prop.doubleValue > maxDouble)
                prop.doubleValue = maxDouble;
        }
        
        public static void MinMaxInt32(SerializedProperty prop, float min, float max)
        { 
            int minInt32 = MathUtils.RoundToInt32Safely(min);
            int maxInt32 = MathUtils.RoundToInt32Safely(max);
            
            if (prop.intValue < minInt32)
                prop.intValue = minInt32;
            
            if (prop.intValue > maxInt32)
                prop.intValue = maxInt32;
        }
        
        public static void MinMaxUInt32(SerializedProperty prop, float min, float max)
        { 
            uint minUInt32 = MathUtils.RoundToUInt32Safely(min);
            uint maxUInt32 = MathUtils.RoundToUInt32Safely(max);
            
            if (prop.uintValue < minUInt32)
                prop.uintValue = minUInt32;
            
            if (prop.uintValue > maxUInt32)
                prop.uintValue = maxUInt32;
        }
        
        public static void MinMaxInt64(SerializedProperty prop, float min, float max)
        {
            long minInt64 = MathUtils.RoundToInt64Safely(min);
            long maxInt64 = MathUtils.RoundToInt64Safely(max);
            
            if (prop.longValue < minInt64)
                prop.longValue = minInt64;
            
            if (prop.longValue > maxInt64)
                prop.longValue = maxInt64;
        }
        
        public static void MinMaxUInt64(SerializedProperty prop, float min, float max)
        {
            ulong minUInt64 = MathUtils.RoundToUInt64Safely(min);
            ulong maxUInt64 = MathUtils.RoundToUInt64Safely(max);
            
            if (prop.ulongValue < minUInt64)
                prop.ulongValue = minUInt64;
            
            if (prop.ulongValue > maxUInt64)
                prop.ulongValue = maxUInt64;
        }
        
        public static void MinMaxFloat(SerializedProperty prop, float min, float max)
        {
            if (prop.floatValue < min)
                prop.floatValue = min;
            
            if (prop.floatValue > max)
                prop.floatValue = max;
        }
        
        public static void MinMaxDouble(SerializedProperty prop, float min, float max)
        {
            double minDouble = min;
            double maxDouble = max;
            
            if (prop.doubleValue < minDouble)
                prop.doubleValue = minDouble;
            
            if (prop.doubleValue > maxDouble)
                prop.doubleValue = maxDouble;
        }
    }
}