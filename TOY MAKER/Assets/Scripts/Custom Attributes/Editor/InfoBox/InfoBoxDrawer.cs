using UnityEditor;

namespace CustomAttributes
{
    [CustomPropertyDrawer(typeof(InfoBoxAttribute))]
    public partial class InfoBoxDrawer : DecoratorDrawer { }
}