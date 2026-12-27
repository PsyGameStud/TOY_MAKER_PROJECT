using UnityEditor;

namespace CustomAttributes
{
    [CustomPropertyDrawer(typeof(RangeVectorAttribute))]
    public partial class RangeVectorDrawer : PropertyDrawer
    {
        private static readonly string INVALID_TYPE_MESSAGE =
            $"{nameof(RangeVectorAttribute)} is only compatible with vector types.";
    }
}