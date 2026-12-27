using UnityEngine;

namespace Core.Foundation.Tweening
{
    /// <summary>
    /// Кривые плавности. Числовые значения совпадают с DG.Tweening.Ease —
    /// поля, сохранённые в префабах до перехода на свои твины, читаются без изменений.
    /// </summary>
    public enum Ease
    {
        Linear = 1,
        InSine = 2, OutSine = 3, InOutSine = 4,
        InQuad = 5, OutQuad = 6, InOutQuad = 7,
        InCubic = 8, OutCubic = 9, InOutCubic = 10,
        InQuart = 11, OutQuart = 12, InOutQuart = 13,
        InQuint = 14, OutQuint = 15, InOutQuint = 16,
        InExpo = 17, OutExpo = 18, InOutExpo = 19,
        InCirc = 20, OutCirc = 21, InOutCirc = 22,
        InElastic = 23, OutElastic = 24, InOutElastic = 25,
        InBack = 26, OutBack = 27, InOutBack = 28,
        InBounce = 29, OutBounce = 30, InOutBounce = 31,
    }

    /// <summary>Функции плавности (формулы Роберта Пеннера): t в [0, 1] → прогресс.</summary>
    public static class Easing
    {
        private const float BACK = 1.70158f;
        private const float BACK_IN_OUT = BACK * 1.525f;
        private const float ELASTIC = 2f * Mathf.PI / 3f;
        private const float ELASTIC_IN_OUT = 2f * Mathf.PI / 4.5f;

        public static float Evaluate(Ease ease, float t)
        {
            t = Mathf.Clamp01(t);

            switch (ease)
            {
                case Ease.Linear: return t;

                case Ease.InSine: return 1f - Mathf.Cos(t * Mathf.PI / 2f);
                case Ease.OutSine: return Mathf.Sin(t * Mathf.PI / 2f);
                case Ease.InOutSine: return -(Mathf.Cos(Mathf.PI * t) - 1f) / 2f;

                case Ease.InQuad: return t * t;
                case Ease.OutQuad: return 1f - (1f - t) * (1f - t);
                case Ease.InOutQuad: return t < 0.5f ? 2f * t * t : 1f - Pow(-2f * t + 2f, 2) / 2f;

                case Ease.InCubic: return t * t * t;
                case Ease.OutCubic: return 1f - Pow(1f - t, 3);
                case Ease.InOutCubic: return t < 0.5f ? 4f * t * t * t : 1f - Pow(-2f * t + 2f, 3) / 2f;

                case Ease.InQuart: return Pow(t, 4);
                case Ease.OutQuart: return 1f - Pow(1f - t, 4);
                case Ease.InOutQuart: return t < 0.5f ? 8f * Pow(t, 4) : 1f - Pow(-2f * t + 2f, 4) / 2f;

                case Ease.InQuint: return Pow(t, 5);
                case Ease.OutQuint: return 1f - Pow(1f - t, 5);
                case Ease.InOutQuint: return t < 0.5f ? 16f * Pow(t, 5) : 1f - Pow(-2f * t + 2f, 5) / 2f;

                case Ease.InExpo: return t <= 0f ? 0f : Mathf.Pow(2f, 10f * t - 10f);
                case Ease.OutExpo: return t >= 1f ? 1f : 1f - Mathf.Pow(2f, -10f * t);
                case Ease.InOutExpo:
                    if (t <= 0f) return 0f;
                    if (t >= 1f) return 1f;
                    return t < 0.5f ? Mathf.Pow(2f, 20f * t - 10f) / 2f : (2f - Mathf.Pow(2f, -20f * t + 10f)) / 2f;

                case Ease.InCirc: return 1f - Mathf.Sqrt(1f - t * t);
                case Ease.OutCirc: return Mathf.Sqrt(1f - Pow(t - 1f, 2));
                case Ease.InOutCirc:
                    return t < 0.5f
                        ? (1f - Mathf.Sqrt(1f - Pow(2f * t, 2))) / 2f
                        : (Mathf.Sqrt(1f - Pow(-2f * t + 2f, 2)) + 1f) / 2f;

                case Ease.InElastic:
                    if (t <= 0f) return 0f;
                    if (t >= 1f) return 1f;
                    return -Mathf.Pow(2f, 10f * t - 10f) * Mathf.Sin((t * 10f - 10.75f) * ELASTIC);
                case Ease.OutElastic:
                    if (t <= 0f) return 0f;
                    if (t >= 1f) return 1f;
                    return Mathf.Pow(2f, -10f * t) * Mathf.Sin((t * 10f - 0.75f) * ELASTIC) + 1f;
                case Ease.InOutElastic:
                    if (t <= 0f) return 0f;
                    if (t >= 1f) return 1f;
                    return t < 0.5f
                        ? -(Mathf.Pow(2f, 20f * t - 10f) * Mathf.Sin((20f * t - 11.125f) * ELASTIC_IN_OUT)) / 2f
                        : Mathf.Pow(2f, -20f * t + 10f) * Mathf.Sin((20f * t - 11.125f) * ELASTIC_IN_OUT) / 2f + 1f;

                case Ease.InBack: return (BACK + 1f) * t * t * t - BACK * t * t;
                case Ease.OutBack: return 1f + (BACK + 1f) * Pow(t - 1f, 3) + BACK * Pow(t - 1f, 2);
                case Ease.InOutBack:
                    return t < 0.5f
                        ? Pow(2f * t, 2) * ((BACK_IN_OUT + 1f) * 2f * t - BACK_IN_OUT) / 2f
                        : (Pow(2f * t - 2f, 2) * ((BACK_IN_OUT + 1f) * (t * 2f - 2f) + BACK_IN_OUT) + 2f) / 2f;

                case Ease.InBounce: return 1f - OutBounce(1f - t);
                case Ease.OutBounce: return OutBounce(t);
                case Ease.InOutBounce:
                    return t < 0.5f ? (1f - OutBounce(1f - 2f * t)) / 2f : (1f + OutBounce(2f * t - 1f)) / 2f;

                default: return OutQuad(t);
            }
        }

        private static float OutQuad(float t) => 1f - (1f - t) * (1f - t);

        private static float OutBounce(float t)
        {
            const float n = 7.5625f;
            const float d = 2.75f;

            if (t < 1f / d) return n * t * t;
            if (t < 2f / d) return n * (t -= 1.5f / d) * t + 0.75f;
            if (t < 2.5f / d) return n * (t -= 2.25f / d) * t + 0.9375f;
            return n * (t -= 2.625f / d) * t + 0.984375f;
        }

        private static float Pow(float value, int power)
        {
            float result = 1f;
            for (int i = 0; i < power; i++)
                result *= value;
            return result;
        }
    }
}
