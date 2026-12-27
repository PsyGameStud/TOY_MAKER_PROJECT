using UnityEngine;

namespace Core.Foundation.Tweening
{
    /// <summary>
    /// Готовые твины для частых случаев. Каждый получает Id = анимируемый объект
    /// (остановить: <c>target.KillTweens()</c>) и привязку к нему: уничтожили объект — твин тихо умер.
    /// Стартовое значение берётся текущим на момент вызова.
    /// </summary>
    public static class TweenExtensions
    {
        public static Tween Fade(this CanvasGroup group, float to, float duration)
        {
            float from = group.alpha;
            return Tweens.Float(from, to, duration, value => group.alpha = value).Bind(group);
        }

        public static Tween ScaleTo(this Transform transform, float to, float duration)
        {
            return transform.ScaleTo(Vector3.one * to, duration);
        }

        public static Tween ScaleTo(this Transform transform, Vector3 to, float duration)
        {
            Vector3 from = transform.localScale;
            return Tweens.Vector3(from, to, duration, value => transform.localScale = value).Bind(transform);
        }

        public static Tween MoveTo(this Transform transform, Vector3 to, float duration)
        {
            Vector3 from = transform.position;
            return Tweens.Vector3(from, to, duration, value => transform.position = value).Bind(transform);
        }

        public static Tween AnchorTo(this RectTransform transform, Vector2 to, float duration)
        {
            Vector2 from = transform.anchoredPosition;
            return Tweens.Vector3(from, to, duration, value => transform.anchoredPosition = value).Bind(transform);
        }

        public static Tween VolumeTo(this AudioSource source, float to, float duration)
        {
            float from = source.volume;
            return Tweens.Float(from, to, duration, value => source.volume = value).Bind(source);
        }

        /// <summary>Остановить все твины, у которых Id — этот объект.</summary>
        public static int KillTweens(this Object target, bool complete = false)
        {
            return Tweens.Kill(target, complete);
        }

        private static Tween Bind(this Tween tween, Object target)
        {
            return tween.SetId(target).SetLink(target);
        }
    }
}
