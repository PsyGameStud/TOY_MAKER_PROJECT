using UnityEditor;

namespace CustomAttributes
{
    [CustomPropertyDrawer(typeof(ShowIfAttribute))]
    public partial class ShowIfDrawer : BaseAggregationDrawer { }
}