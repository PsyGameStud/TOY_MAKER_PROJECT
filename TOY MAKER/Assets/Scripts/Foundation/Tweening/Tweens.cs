using System;
using UnityEngine;

namespace Core.Foundation.Tweening
{
    /// <summary>Создание и групповая остановка твинов.</summary>
    public static class Tweens
    {
        /// <summary>Число от from до to: значение на каждом кадре приходит в onUpdate.</summary>
        public static Tween Float(float from, float to, float duration, Action<float> onUpdate)
        {
            return Play(duration, t => onUpdate(Mathf.LerpUnclamped(from, to, t)));
        }

        public static Tween Vector3(Vector3 from, Vector3 to, float duration, Action<Vector3> onUpdate)
        {
            return Play(duration, t => onUpdate(UnityEngine.Vector3.LerpUnclamped(from, to, t)));
        }

        public static Tween Color(Color from, Color to, float duration, Action<Color> onUpdate)
        {
            return Play(duration, t => onUpdate(UnityEngine.Color.LerpUnclamped(from, to, t)));
        }

        /// <summary>Убить все твины с этим Id. complete = true — сначала довести их до конца.</summary>
        /// <returns>Сколько твинов остановлено.</returns>
        public static int Kill(object id, bool complete = false)
        {
            return id == null ? 0 : TweenRunner.Kill(id, complete);
        }

        /// <summary>Убить вообще все твины (например, при выходе из игры).</summary>
        public static void KillAll() => TweenRunner.KillAll();

        /// <summary>Сколько твинов сейчас обновляется.</summary>
        public static int ActiveCount => TweenRunner.Count;

        private static Tween Play(float duration, Action<float> apply)
        {
            var tween = new Tween(duration, apply);
            tween.Start();
            TweenRunner.Add(tween);
            return tween;
        }
    }
}
