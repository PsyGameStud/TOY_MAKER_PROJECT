using System;
using UnityEngine;

namespace CustomAttributes
{
    [AttributeUsage(AttributeTargets.Field)]
    public abstract class BaseAggregationAttribute : PropertyAttribute
    {
        public readonly string MemberName;
        public readonly object EnumValue;
        public readonly FlagsComparison FlagsComparison;
        public readonly ConditionAggregation MultiEditingConditionAggregation;
        public readonly bool WhatToReturnIfAggregationFailed;
        
        protected BaseAggregationAttribute(string memberName, ConditionAggregation multiEditingConditionConditionAggregation,
            bool whatToReturnIfAggregationFailed)
        {
            MemberName = memberName;
            EnumValue = null;
            FlagsComparison = FlagsComparison.AtLeastOneBitMatches;
            MultiEditingConditionAggregation = multiEditingConditionConditionAggregation;
            WhatToReturnIfAggregationFailed = whatToReturnIfAggregationFailed;
            order += AttributeOrders.AGGREGATOR;
        }
        
        protected BaseAggregationAttribute(string memberName, object enumValue,
            ConditionAggregation multiEditingConditionAggregation, bool whatToReturnIfAggregationFailed)
        {
            MemberName = memberName;
            EnumValue = enumValue;
            FlagsComparison = FlagsComparison.AtLeastOneBitMatches;
            MultiEditingConditionAggregation = multiEditingConditionAggregation;
            WhatToReturnIfAggregationFailed = whatToReturnIfAggregationFailed;
            order += AttributeOrders.AGGREGATOR;
        }
        
        protected BaseAggregationAttribute(string memberName, object flagsValue, FlagsComparison flagsComparison,
            ConditionAggregation multiEditingConditionAggregation, bool whatToReturnIfAggregationFailed)
        {
            MemberName = memberName;
            EnumValue = flagsValue;
            FlagsComparison = flagsComparison;
            MultiEditingConditionAggregation = multiEditingConditionAggregation;
            WhatToReturnIfAggregationFailed = whatToReturnIfAggregationFailed;
            order += AttributeOrders.AGGREGATOR;
        }
    }
}