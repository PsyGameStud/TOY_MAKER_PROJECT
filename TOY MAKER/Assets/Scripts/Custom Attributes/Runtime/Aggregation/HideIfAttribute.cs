namespace CustomAttributes
{
    /// <summary>
    /// Hides the property if the condition is met, else displays it. As a condition, you can use a field, a property, or a method.
    /// </summary>
    public class HideIfAttribute : BaseAggregationAttribute
    {
        /// <param name="multiEditingConditionAggregation">specifies how the condition is aggregated during multi-editing</param>
        public HideIfAttribute(string memberName,
            ConditionAggregation multiEditingConditionAggregation = ConditionAggregation.Or) : base(memberName,
            multiEditingConditionAggregation, false) { }
        
        /// <param name="multiEditingConditionAggregation">specifies how the condition is aggregated during multi-editing</param>
        public HideIfAttribute(string memberName, object enumValue,
            ConditionAggregation multiEditingConditionAggregation = ConditionAggregation.Or) : base(memberName,
            enumValue, multiEditingConditionAggregation, false) { }
        
        /// <param name="multiEditingConditionAggregation">specifies how the condition is aggregated during multi-editing</param>
        public HideIfAttribute(string memberName, object flagsValue,
            FlagsComparison flagsComparison,
            ConditionAggregation multiEditingConditionAggregation = ConditionAggregation.Or) : base(memberName,
            flagsValue, flagsComparison, multiEditingConditionAggregation, false) { }
    }
}