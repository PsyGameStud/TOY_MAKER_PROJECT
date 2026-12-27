using System;
using System.Threading;
using Cysharp.Threading.Tasks;

namespace Core.UI.Windows.Base.Animations
{
    public interface IWindowAnimation
    {
        void Prepare(WindowAnimationContext context);
        UniTask PlayShow(WindowAnimationContext context, CancellationToken token);
        UniTask PlayHide(WindowAnimationContext context, CancellationToken token);
        void Kill(WindowAnimationContext context);
    }

    [Serializable]
    public abstract class WindowAnimation : IWindowAnimation
    {
        public virtual void Prepare(WindowAnimationContext context) { }
        public abstract UniTask PlayShow(WindowAnimationContext context, CancellationToken token);
        public abstract UniTask PlayHide(WindowAnimationContext context, CancellationToken token);
        public virtual void Kill(WindowAnimationContext context) { }
    }
}
