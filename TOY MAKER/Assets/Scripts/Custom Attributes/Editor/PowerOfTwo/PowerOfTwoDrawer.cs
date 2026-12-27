using UnityEditor;

namespace CustomAttributes
{
    [CustomPropertyDrawer(typeof(PowerOfTwoAttribute))]
    public partial class PowerOfTwoDrawer : PropertyDrawer
    {
        private const float NUMERIC_FIELD_WIDTH = 50f;
        
        private static readonly string INVALID_TYPE_MESSAGE =
            $"{nameof(PowerOfTwoAttribute)} is only compatible with numeric and vector types.";
    }
}