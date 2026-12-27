using UnityEditor;

namespace CustomAttributes
{
    [CustomPropertyDrawer(typeof(DisableIfAttribute))]
    public partial class DisableIfDrawer : BaseAggregationDrawer { }
}