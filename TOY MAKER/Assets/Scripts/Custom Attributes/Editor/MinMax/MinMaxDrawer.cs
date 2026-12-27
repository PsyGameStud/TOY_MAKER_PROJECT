using UnityEditor;
using UnityEngine;

namespace CustomAttributes.Editor
{
    [CustomPropertyDrawer(typeof(MinMaxAttribute))]
    public partial class MinMaxDrawer : PropertyDrawer
    {
        private static readonly GUIContent INVALID_TYPE_MESSAGE =
            new($"{nameof(MinMaxDrawer)} is only compatible with numeric types");
        
        private MinMaxAttribute _atr;
        private float _min;
        private float _max;
        private bool _isInitialized;
        
        private void Initialize()
        {
            if (_isInitialized)
                return;
            
            _atr = (MinMaxAttribute)attribute;
            _min = _atr.Min;
            _max = _atr.Max;
            
            _isInitialized = true;
        }
    }
}