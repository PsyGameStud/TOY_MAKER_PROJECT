using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Core.Foundation.Tweening
{
    /// <summary>
    /// Анимация значения во времени. Создаётся через <see cref="Tweens"/> или расширения
    /// (<see cref="TweenExtensions"/>), стартует сразу и обновляется раз в кадр в <see cref="TweenRunner"/>.
    ///
    /// Настройка — цепочкой: <c>Tweens.Float(0, 1, 0.5f, v => x = v).SetEase(Ease.OutBack).SetIgnoreTimeScale()</c>.
    /// Завершённый или убитый твин больше не обновляется; повторно его не запустить.
    /// </summary>
    public sealed class Tween
    {
        private readonly Action<float> _apply;
        private readonly float _duration;

        private float _elapsed;
        private Ease _ease = Ease.OutQuad;
        private bool _ignoreTimeScale;

        private Object _link;
        private bool _hasLink;

        private Action _onComplete;
        private Action _onKill;

        /// <summary>Ключ для группового <see cref="Tweens.Kill"/> (обычно — анимируемый объект).</summary>
        public object Id { get; private set; }

        /// <summary>Твин ещё обновляется: не завершён и не убит.</summary>
        public bool IsActive { get; private set; } = true;

        /// <summary>Твин дошёл до конца (а не был убит раньше).</summary>
        public bool IsCompleted { get; private set; }

        public float Duration => _duration;

        /// <param name="apply">Получает прогресс 0..1 после плавности (у Back / Elastic выходит за границы).</param>
        internal Tween(float duration, Action<float> apply)
        {
            _duration = Mathf.Max(0f, duration);
            _apply = apply ?? throw new ArgumentNullException(nameof(apply));
        }

        // ------------------------------ НАСТРОЙКА ------------------------------

        /// <summary>Кривая плавности. По умолчанию OutQuad.</summary>
        public Tween SetEase(Ease ease)
        {
            _ease = ease;
            return this;
        }

        /// <summary>Идти по реальному времени — твин работает и при Time.timeScale = 0 (меню паузы).</summary>
        public Tween SetIgnoreTimeScale(bool ignore = true)
        {
            _ignoreTimeScale = ignore;
            return this;
        }

        public Tween SetId(object id)
        {
            Id = id;
            return this;
        }

        /// <summary>Твин тихо убивается, как только объект уничтожен, — без MissingReferenceException.</summary>
        public Tween SetLink(Object target)
        {
            _link = target;
            _hasLink = target != null;
            return this;
        }

        /// <summary>Вызывается, когда твин дошёл до конца (не при Kill без завершения).</summary>
        public Tween OnComplete(Action callback)
        {
            _onComplete += callback;
            return this;
        }

        /// <summary>Вызывается один раз, когда твин перестал обновляться — по завершении или по Kill.</summary>
        public Tween OnKill(Action callback)
        {
            if (IsActive)
                _onKill += callback;
            else
                callback?.Invoke();

            return this;
        }

        // ------------------------------ УПРАВЛЕНИЕ ------------------------------

        /// <summary>Остановить твин. complete = true — сначала выставить конечное значение и вызвать OnComplete.</summary>
        public void Kill(bool complete = false)
        {
            if (!IsActive)
                return;

            if (complete)
            {
                Finish();
                return;
            }

            Stop();
        }

        /// <summary>
        /// Ожидание конца твина: завершается и при обычном окончании, и при Kill.
        /// Отмена токена убивает твин и бросает OperationCanceledException.
        /// </summary>
        public UniTask AsUniTask(CancellationToken token = default)
        {
            if (!IsActive)
                return UniTask.CompletedTask;

            if (token.IsCancellationRequested)
            {
                Kill();
                return UniTask.FromCanceled(token);
            }

            var completion = new UniTaskCompletionSource();
            CancellationTokenRegistration registration = default;

            OnKill(() =>
            {
                registration.Dispose();

                if (token.IsCancellationRequested)
                    completion.TrySetCanceled(token);
                else
                    completion.TrySetResult();
            });

            if (token.CanBeCanceled)
                registration = token.Register(() => Kill());

            return completion.Task;
        }

        // ------------------------------ ОБНОВЛЕНИЕ (TweenRunner) ------------------------------

        internal void Start()
        {
            Apply(0f);
        }

        internal void Update(float deltaTime, float unscaledDeltaTime)
        {
            if (!IsActive)
                return;

            if (_hasLink && _link == null)
            {
                Stop();
                return;
            }

            _elapsed += _ignoreTimeScale ? unscaledDeltaTime : deltaTime;

            if (_elapsed >= _duration)
            {
                Finish();
                return;
            }

            Apply(_elapsed / _duration);
        }

        private void Finish()
        {
            Apply(1f);

            if (!IsActive)
                return;

            IsCompleted = true;
            Invoke(ref _onComplete, "OnComplete");
            Stop();
        }

        private void Stop()
        {
            if (!IsActive)
                return;

            IsActive = false;
            Invoke(ref _onKill, "OnKill");
            _onComplete = null;
        }

        private void Apply(float progress)
        {
            if (_hasLink && _link == null)
            {
                Stop();
                return;
            }

            try
            {
                _apply(Easing.Evaluate(_ease, progress));
            }
            catch (Exception exception)
            {
                Debug.LogError($"[Tween] Update failed, tween killed: {exception}");
                Stop();
            }
        }

        private static void Invoke(ref Action callback, string name)
        {
            Action action = callback;
            callback = null;

            try
            {
                action?.Invoke();
            }
            catch (Exception exception)
            {
                Debug.LogError($"[Tween] {name} callback failed: {exception}");
            }
        }
    }
}
