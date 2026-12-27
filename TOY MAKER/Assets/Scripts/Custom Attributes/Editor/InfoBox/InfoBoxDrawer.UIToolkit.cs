#define  ENABLE_UI_TOOLKIT_IMPLEMENTATION

#if ENABLE_UI_TOOLKIT_IMPLEMENTATION

using UnityEngine.UIElements;

namespace CustomAttributes
{
    public partial class InfoBoxDrawer
    {
        public override VisualElement CreatePropertyGUI()
        {
            InfoBoxAttribute atr = (InfoBoxAttribute)attribute;
            HelpBox helpBox = new(atr.Message, (HelpBoxMessageType)atr.Type)
            {
                style =
                {
                    marginTop = new StyleLength(atr.TopIndent + 2f),
                    marginBottom = new StyleLength(atr.BottomIndent + 2f)
                }
            };
            return helpBox;
        }
    }
}

#endif