using UnityEngine.UIElements;

namespace CustomAttributes
{
    /// <summary>
    /// Numeric range validation functions used by Max, MinMax, MinVector, and MaxVector attributes.
    /// </summary>
    public static class UIToolkitValidation
    {
        public static void MinInt32(ChangeEvent<int> evt, (IntegerField Field, float Min) tuple)
        {
            int minInt32 = MathUtils.RoundToInt32Safely(tuple.Min);
            if (evt.newValue < minInt32)
                tuple.Field.value = minInt32;
        }
        
        public static void MinUInt32(ChangeEvent<uint> evt, (UnsignedIntegerField Field, float Min) tuple)
        {
            uint minUInt32 = MathUtils.RoundToUInt32Safely(tuple.Min);
            if (evt.newValue < minUInt32)
                tuple.Field.value = minUInt32;
        }
        
        public static void MinInt64(ChangeEvent<long> evt, (LongField Field, float Min) tuple)
        {
            long minInt64 = MathUtils.RoundToInt64Safely(tuple.Min);
            if (evt.newValue < minInt64)
                tuple.Field.value = minInt64;
        }
        
        public static void MinUInt64(ChangeEvent<ulong> evt, (UnsignedLongField Field, float Min) tuple)
        {
            ulong minUInt64 = MathUtils.RoundToUInt64Safely(tuple.Min);
            if (evt.newValue < minUInt64)
                tuple.Field.value = minUInt64;
        }
        
        public static void MinFloat(ChangeEvent<float> evt, (FloatField Field, float Min) tuple)
        {
            if (evt.newValue < tuple.Min)
                tuple.Field.value = tuple.Min;
        }
        
        public static void MinDouble(ChangeEvent<double> evt, (DoubleField Field, float Min) tuple)
        {
            double minDouble = tuple.Min;
            if (evt.newValue < minDouble)
                tuple.Field.value = minDouble;
        }
        
        public static void MaxInt32(ChangeEvent<int> evt, (IntegerField Field, float Max) tuple)
        {
            int maxInt32 = MathUtils.RoundToInt32Safely(tuple.Max);
            if (evt.newValue > maxInt32)
                tuple.Field.value = maxInt32;
        }
        
        public static void MaxUInt32(ChangeEvent<uint> evt, (UnsignedIntegerField Field, float Max) tuple)
        {
            uint maxUInt32 = MathUtils.RoundToUInt32Safely(tuple.Max);
            if (evt.newValue > maxUInt32)
                tuple.Field.value = maxUInt32;
        }
        
        public static void MaxInt64(ChangeEvent<long> evt, (LongField Field, float Max) tuple)
        {
            long maxInt64 = MathUtils.RoundToInt64Safely(tuple.Max);
            if (evt.newValue > maxInt64)
                tuple.Field.value = maxInt64;
        }
        
        public static void MaxUInt64(ChangeEvent<ulong> evt, (UnsignedLongField Field, float Max) tuple)
        {
            ulong maxUInt64 = MathUtils.RoundToUInt64Safely(tuple.Max);
            if (evt.newValue > maxUInt64)
                tuple.Field.value = maxUInt64;
        }
        
        public static void MaxFloat(ChangeEvent<float> evt, (FloatField Field, float Max) tuple)
        {
            if (evt.newValue > tuple.Max)
                tuple.Field.value = tuple.Max;
        }
        
        public static void MaxDouble(ChangeEvent<double> evt, (DoubleField Field, float Max) tuple)
        {
            double maxDouble = tuple.Max;
            if (evt.newValue > maxDouble)
                tuple.Field.value = maxDouble;
        }
        
        public static void MinMaxInt32(ChangeEvent<int> evt, (IntegerField Field, float Min, float Max) tuple)
        {
            int minInt32 = MathUtils.RoundToInt32Safely(tuple.Min);
            int maxInt32 = MathUtils.RoundToInt32Safely(tuple.Max);
            
            if (evt.newValue < minInt32)
                tuple.Field.value = minInt32;
            
            if (evt.newValue > maxInt32)
                tuple.Field.value = maxInt32;
        }
        
        public static void MinMaxUInt32(ChangeEvent<uint> evt, (UnsignedIntegerField Field, float Min, float Max) tuple)
        {
            uint minUInt32 = MathUtils.RoundToUInt32Safely(tuple.Min);
            uint maxUInt32 = MathUtils.RoundToUInt32Safely(tuple.Max);
            
            if (evt.newValue < minUInt32)
                tuple.Field.value = minUInt32;
            
            if (evt.newValue > maxUInt32)
                tuple.Field.value = maxUInt32;
        }
        
        public static void MinMaxInt64(ChangeEvent<long> evt, (LongField Field, float Min, float Max) tuple)
        {
            long minInt64 = MathUtils.RoundToInt64Safely(tuple.Min);
            long maxInt64 = MathUtils.RoundToInt64Safely(tuple.Max);
            
            if (evt.newValue < minInt64)
                tuple.Field.value = minInt64;
            
            if (evt.newValue > maxInt64)
                tuple.Field.value = maxInt64;
        }
        
        public static void MinMaxUInt64(ChangeEvent<ulong> evt, (UnsignedLongField Field, float Min, float Max) tuple)
        {
            ulong minUInt64 = MathUtils.RoundToUInt64Safely(tuple.Min);
            ulong maxUInt64 = MathUtils.RoundToUInt64Safely(tuple.Max);
            
            if (evt.newValue < minUInt64)
                tuple.Field.value = minUInt64;
            
            if (evt.newValue > maxUInt64)
                tuple.Field.value = maxUInt64;
        }
        
        public static void MinMaxFloat(ChangeEvent<float> evt, (FloatField Field, float Min, float Max) tuple)
        {
            if (evt.newValue < tuple.Min)
                tuple.Field.value = tuple.Min;
            
            if (evt.newValue > tuple.Max)
                tuple.Field.value = tuple.Max;
        }
        
        public static void MinMaxDouble(ChangeEvent<double> evt, (DoubleField Field, float Min, float Max) tuple)
        {
            double minDouble = tuple.Min;
            double maxDouble = tuple.Max;
            
            if (evt.newValue < minDouble)
                tuple.Field.value = minDouble;
            
            if (evt.newValue > maxDouble)
                tuple.Field.value = maxDouble;
        }
    }
}