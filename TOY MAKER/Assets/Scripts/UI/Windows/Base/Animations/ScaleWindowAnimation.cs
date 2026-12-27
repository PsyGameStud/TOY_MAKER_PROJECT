using System;
using System.Threading;
using Core.Foundation.Tweening;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;

namespace Core.UI.Windows.Base.Animations
{
    // Класс переехал из Assembly-CSharp в Core.UI: старые [SerializeReference]-ссылки в префабах продолжают работать.
    [Serializable, MovedFrom(true, sourceNamespace: "UI.Windows.Base.Animations")]
    public class ScaleWindowAnimation : WindowAnimation
    {
        [SerializeField, Min(0f)] private float _showDuration = 0.3f;
        [SerializeField, Min(0f)] private float _hideDuration = 0.3f;
        [SerializeField] private Ease _showEase = Ease.OutBack;
        [SerializeField] private Ease _hideEase = Ease.InBack;

        public override void Prepare(WindowAnimationContext context)
        {
            if (context.Root != null)
                context.Root.localScale = Vector3.zero;

            if (context.CanvasGroup != null)
                context.CanvasGroup.alpha = 1f;
        }

        public override UniTask PlayShow(WindowAnimationContext context, CancellationToken token)
        {
            if (context.Root == null)
                return UniTask.CompletedTask;

            return context.Root
                .ScaleTo(1f, _showDuration)
                .SetEase(_showEase)
                .SetIgnoreTimeScale()
                .AsUniTask(token);
        }

        public override UniTask PlayHide(WindowAnimationContext context, CancellationToken token)
        {
            if (context.Root == null)
                return UniTask.CompletedTask;

            return context.Root
                .ScaleTo(0f, _hideDuration)
                .SetEase(_hideEase)
                .SetIgnoreTimeScale()
                .AsUniTask(token);
        }

        public override void Kill(WindowAnimationContext context)
        {
            if (context.Root != null)
                context.Root.KillTweens();
        }
    }
}
