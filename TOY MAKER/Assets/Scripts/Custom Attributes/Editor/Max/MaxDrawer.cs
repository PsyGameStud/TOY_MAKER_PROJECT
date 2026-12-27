using UnityEditor;

namespace CustomAttributes
{
    [CustomPropertyDrawer(typeof(MaxAttribute))]
    public partial class MaxDrawer : PropertyDrawer
    {
        private static readonly string INVALID_TYPE_MESSAGE =
            $"{nameof(MaxDrawer)} is only compatible with numeric types";
    }
}