using UnityEditor;

namespace CustomAttributes
{
    [CustomPropertyDrawer(typeof(MaxVectorAttribute))]
    public partial class MaxVectorDrawer : PropertyDrawer
    {
        private static readonly string INVALID_TYPE_MESSAGE =
            $"{nameof(MaxVectorAttribute)} is only compatible with vector types.";
    }
}