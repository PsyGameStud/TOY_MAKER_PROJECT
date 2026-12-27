namespace CustomAttributes
{
    /// <summary>
    /// Makes the property readonly if the condition is met, else makes it writeable. As a condition, you can use a field, a property, or a method.
    /// </summary>
    public class DisableIfAttribute : BaseAggregationAttribute
    {
        /// <param name="multiEditingConditionAggregation">specifies how the condition is aggregated during multi-editing</param>
        public DisableIfAttribute(string memberName,
            ConditionAggregation multiEditingConditionAggregation = ConditionAggregation.Or) : base(memberName,
            multiEditingConditionAggregation, false) { }
        
        /// <param name="multiEditingConditionAggregation">specifies how the condition is aggregated during multi-editing</param>
        public DisableIfAttribute(string memberName, object enumValue,
            ConditionAggregation multiEditingConditionAggregation = ConditionAggregation.Or) : base(memberName,
            enumValue, multiEditingConditionAggregation, false) { }
        
        /// <param name="multiEditingConditionAggregation">specifies how the condition is aggregated during multi-editing</param>
        public DisableIfAttribute(string memberName, object flagsValue,
            FlagsComparison flagsComparison,
            ConditionAggregation multiEditingConditionAggregation = ConditionAggregation.Or) : base(memberName,
            flagsValue, flagsComparison, multiEditingConditionAggregation, false) { }
    }
}