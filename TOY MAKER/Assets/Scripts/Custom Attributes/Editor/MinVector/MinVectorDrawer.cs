using UnityEditor;

namespace CustomAttributes
{
    [CustomPropertyDrawer(typeof(MinVectorAttribute))]
    public partial class MinVectorDrawer : PropertyDrawer
    {
        private static readonly string INVALID_TYPE_MESSAGE =
            $"{nameof(MinVectorAttribute)} is only compatible with vector types.";
    }
}