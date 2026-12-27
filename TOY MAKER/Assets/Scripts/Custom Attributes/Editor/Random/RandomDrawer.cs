using UnityEditor;
using UnityEngine;

namespace CustomAttributes.Editor
{
    [CustomPropertyDrawer(typeof(RandomAttribute))]
    public partial class RandomDrawer : PropertyDrawer
    {
        private static readonly GUIContent INVALID_TYPE_MESSAGE =
            new($"{nameof(RandomAttribute)} is only compatible with numeric types");

        private static Texture2D _diceIcon;
        private static Texture2D _twoDicesIcon;
        private static GUIContent _randomizeSingleButtonContent;
        private static GUIContent _randomizeGroupButtonContent;
        private static GUIContent _randomizeIndividuallyButtonContent;
        
        private RandomAttribute _atr;
        private bool _isInitialized;
        
        private void Initialize()
        {
            if (_isInitialized)
                return;
            
            _atr = (RandomAttribute)attribute;
            
            GUIUtils.GetEditorIcon(ref _diceIcon, "Dice Icon");
            GUIUtils.GetEditorIcon(ref _twoDicesIcon, "TwoDices Icon");
            
            _randomizeSingleButtonContent ??= new GUIContent(_diceIcon, "Randomize");
            _randomizeGroupButtonContent ??= new GUIContent(_diceIcon, "Randomize Group");
            _randomizeIndividuallyButtonContent ??= new GUIContent(_twoDicesIcon, "Randomize Individually");
            
            _isInitialized = true;
        }
        
        private object GetRandomValue(SerializedProperty property)
        {
            return property.numericType switch
            {
                SerializedPropertyNumericType.Int8 or SerializedPropertyNumericType.Int16
                    or SerializedPropertyNumericType.Int32 => _atr.UseDefaultRange
                    ? RandomUtils.NextInt32()
                    : RandomUtils.NextInt32(MathUtils.RoundToInt32Safely(_atr.Min),
                        MathUtils.RoundToInt32Safely(_atr.Max)),
                SerializedPropertyNumericType.UInt8 or SerializedPropertyNumericType.UInt16
                    or SerializedPropertyNumericType.UInt32 => _atr.UseDefaultRange
                    ? RandomUtils.NextUInt32()
                    : RandomUtils.NextUInt32(MathUtils.RoundToUInt32Safely(_atr.Min),
                        MathUtils.RoundToUInt32Safely(_atr.Max)),
                SerializedPropertyNumericType.Int64 => _atr.UseDefaultRange
                    ? RandomUtils.NextInt64()
                    : RandomUtils.NextInt64(MathUtils.RoundToInt64Safely(_atr.Min),
                        MathUtils.RoundToInt64Safely(_atr.Max)),
                SerializedPropertyNumericType.UInt64 => _atr.UseDefaultRange
                    ? RandomUtils.NextUInt64()
                    : RandomUtils.NextUInt64(MathUtils.RoundToUInt64Safely(_atr.Min),
                    MathUtils.RoundToUInt64Safely(_atr.Max)),
                SerializedPropertyNumericType.Float => _atr.UseDefaultRange
                    ? RandomUtils.NextFloat()
                    : RandomUtils.NextFloat(_atr.Min, _atr.Max),
                SerializedPropertyNumericType.Double => _atr.UseDefaultRange
                    ? RandomUtils.NextDouble()
                    : RandomUtils.NextDouble(_atr.Min, _atr.Max),
                _ => null
            };
        }
        
        private void RandomizeIndividually(SerializedProperty property)
        {
            SerializedObject so = property.serializedObject;
            
            so.ApplyModifiedProperties();
            
            foreach (SerializedProperty splitProperty in property.Split())
            {
                splitProperty.boxedValue = GetRandomValue(property);
                splitProperty.serializedObject.ApplyModifiedProperties();
            }
            
            so.Update();
            so.TriggerHasModifiedProperties();
        }
        
        private void RandomizeGroup(SerializedProperty property)
        {
            property.boxedValue = GetRandomValue(property);
        }
    }
}