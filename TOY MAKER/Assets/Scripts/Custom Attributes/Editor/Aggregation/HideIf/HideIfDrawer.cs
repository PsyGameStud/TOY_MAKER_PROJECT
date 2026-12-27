using UnityEditor;

namespace CustomAttributes
{
    [CustomPropertyDrawer(typeof(HideIfAttribute))]
    public partial class HideIfDrawer : BaseAggregationDrawer { }
}