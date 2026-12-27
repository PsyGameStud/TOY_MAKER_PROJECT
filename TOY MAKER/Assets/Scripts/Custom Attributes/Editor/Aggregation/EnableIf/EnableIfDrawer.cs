using UnityEditor;

namespace CustomAttributes
{
    [CustomPropertyDrawer(typeof(EnableIfAttribute))]
    public partial class EnableIfDrawer : BaseAggregationDrawer { }
}