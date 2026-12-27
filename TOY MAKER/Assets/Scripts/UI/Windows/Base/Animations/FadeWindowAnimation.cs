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
    public class FadeWindowAnimation : WindowAnimation
    {
        [SerializeField, Min(0f)] private float _showDuration = 0.6f;
        [SerializeField, Min(0f)] private float _hideDuration = 0.6f;

        public override void Prepare(WindowAnimationContext context)
        {
            if (context.CanvasGroup != null)
                context.CanvasGroup.alpha = 0f;
        }

        public override UniTask PlayShow(WindowAnimationContext context, CancellationToken token)
        {
            if (context.CanvasGroup == null)
                return UniTask.CompletedTask;

            return context.CanvasGroup
                .Fade(1f, _showDuration)
                .SetIgnoreTimeScale()
                .AsUniTask(token);
        }

        public override UniTask PlayHide(WindowAnimationContext context, CancellationToken token)
        {
            if (context.CanvasGroup == null)
                return UniTask.CompletedTask;

            return context.CanvasGroup
                .Fade(0f, _hideDuration)
                .SetIgnoreTimeScale()
                .AsUniTask(token);
        }

        public override void Kill(WindowAnimationContext context)
        {
            if (context.CanvasGroup != null)
                context.CanvasGroup.KillTweens();
        }
    }
}
