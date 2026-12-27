namespace CustomAttributes
{
    /// <summary>
    /// Makes the property writeable if the condition is met, else makes it readonly. As a condition, you can use a field, a property, or a method.
    /// </summary>
    public class EnableIfAttribute : BaseAggregationAttribute
    {
        /// <param name="multiEditingConditionAggregation">specifies how the condition is aggregated during multi-editing</param>
        public EnableIfAttribute(string memberName,
            ConditionAggregation multiEditingConditionAggregation = ConditionAggregation.And) : base(memberName,
            multiEditingConditionAggregation, true) { }
        
        /// <param name="multiEditingConditionAggregation">specifies how the condition is aggregated during multi-editing</param>
        public EnableIfAttribute(string memberName, object enumValue,
            ConditionAggregation multiEditingConditionAggregation = ConditionAggregation.And) : base(memberName,
            enumValue, multiEditingConditionAggregation, true) { }
        
        /// <param name="multiEditingConditionAggregation">specifies how the condition is aggregated during multi-editing</param>
        public EnableIfAttribute(string memberName, object flagsValue,
            FlagsComparison flagsComparison,
            ConditionAggregation multiEditingConditionAggregation = ConditionAggregation.And) : base(memberName,
            flagsValue, flagsComparison, multiEditingConditionAggregation, true) { }
    }
}