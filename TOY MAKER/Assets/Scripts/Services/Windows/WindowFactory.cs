using Core.DI;
using Core.UI.Windows.Base;
using UnityEngine;

namespace Core.Services.Windows
{
    public class WindowFactory
    {
        public Window Create(Window prefab, WindowContext context)
        {
            var window = Object.Instantiate(prefab, context.Container);
            Container.InjectGameObject(window.gameObject);
            window.Setup();
            window.gameObject.SetActive(false);
            context.Register(window);
            return window;
        }
    }
}
