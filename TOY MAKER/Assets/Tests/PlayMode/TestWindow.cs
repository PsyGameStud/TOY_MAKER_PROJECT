using Core.UI.Windows.Base;

namespace Core.Tests
{
    /// <summary>Окно без префаба: вид и «закрывается кнопкой» задаются прямо в тесте.</summary>
    public sealed class TestWindow : Window
    {
        public TestWindow Configure(WindowKind kind, bool closable)
        {
            _kind = kind;
            _canCloseFromButton = closable;
            return this;
        }
    }
}
