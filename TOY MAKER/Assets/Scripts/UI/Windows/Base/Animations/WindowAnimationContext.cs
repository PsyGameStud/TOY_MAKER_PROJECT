using UnityEngine;

namespace Core.UI.Windows.Base.Animations
{
    public class WindowAnimationContext
    {
        public readonly RectTransform Window;
        public readonly RectTransform Root;
        public readonly CanvasGroup CanvasGroup;

        public WindowAnimationContext(RectTransform window, RectTransform root, CanvasGroup canvasGroup)
        {
            Window = window;
            Root = root;
            CanvasGroup = canvasGroup;
        }
    }
}
