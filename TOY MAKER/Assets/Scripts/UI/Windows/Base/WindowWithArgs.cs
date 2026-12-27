using Cysharp.Threading.Tasks;

namespace Core.UI.Windows.Base
{
    /// <summary>
    /// Окно, которому при открытии нужны данные. Тип аргументов проверяется компилятором:
    /// <code>
    /// public class RewardWindow : Window&lt;RewardArgs&gt;
    /// {
    ///     protected override void Bind(RewardArgs args) => _amount.text = args.Amount.ToString();
    /// }
    ///
    /// await _windows.Show&lt;RewardWindow, RewardArgs&gt;(new RewardArgs(100));
    /// </code>
    /// </summary>
    public abstract class Window<TArgs> : Window
    {
        /// <summary>Аргументы последнего показа.</summary>
        protected TArgs Args { get; private set; }

        public UniTask Show(TArgs args)
        {
            Args = args;
            Bind(args);
            return Show();
        }

        /// <summary>Заполнить окно данными. Вызывается до показа, в том числе если окно уже открыто.</summary>
        protected abstract void Bind(TArgs args);
    }
}
