using System;
using System.Threading;
using Core.UI.Windows.Base.Animations;
using CustomAttributes;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;

namespace Core.UI.Windows.Base
{
    /// <summary>
    /// База окна. Показ и скрытие идут через IWindowAnimation; на время анимации окно не принимает ввод.
    /// Окно с аргументами — наследник <see cref="Window{TArgs}"/> (WindowService.Show&lt;TWindow, TArgs&gt;(args)).
    /// </summary>
    public abstract class Window : MonoBehaviour
    {
        [SerializeField] protected ContextWindowType _contextWindowType = ContextWindowType.Global;
        [Tooltip("Screen — полноэкранное окно; Popup — поверх экранов, «назад» закрывает сначала попапы.")]
        [SerializeField] protected WindowKind _kind = WindowKind.Screen;
        [Space(20)]
        [SerializeField] protected RectTransform _root;
        [SerializeField] protected CanvasGroup _canvasGroup;
        [SerializeField] protected bool _canCloseFromButton;
        [SerializeField] protected bool _ignoreHideAll;
        [Space(20)]
        [SerializeReference, SubclassSelector] private IWindowAnimation _animation;

        protected bool _isOpened;
        protected CancellationToken _destroyToken;

        private bool _isClosing;
        private bool _layoutPrepared;
        private CancellationTokenSource _transitionCts;

        private IWindowAnimation _resolvedAnimation;
        private WindowAnimationContext _animationContext;

        public bool CanCloseFromButton => _canCloseFromButton;
        public bool IgnoreHideAll => _ignoreHideAll;
        public bool IsOpened => _isOpened;
        public ContextWindowType CurrentContextWindowType => _contextWindowType;
        public WindowKind Kind => _kind;

        /// <summary>Идёт анимация показа или скрытия.</summary>
        public bool IsTransitioning { get; private set; }

        protected bool IsClosing => _isClosing;

        public event Action OnClosedWindow;

        private IWindowAnimation Animation => _resolvedAnimation ??= _animation ?? CreateDefaultAnimation();

        private WindowAnimationContext AnimationContext =>
            _animationContext ??= new WindowAnimationContext((RectTransform)transform, _root, _canvasGroup);

        protected virtual void Awake()
        {
            _destroyToken = this.GetCancellationTokenOnDestroy();
        }

        public virtual void Setup() { }

        public virtual async UniTask Show()
        {
            if (_destroyToken.IsCancellationRequested)
                return;

            if (_isOpened && !_isClosing)
                return;

            _isOpened = true;
            _isClosing = false;

            CancellationToken token = BeginTransition();
            KillTweens();

            SetTransitioning(true);

            try
            {
                if (!gameObject.activeSelf)
                {
                    PrepareLayout();
                    Animation.Prepare(AnimationContext);
                    gameObject.SetActive(true);
                    RebuildLayout();
                }

                await Animation.PlayShow(AnimationContext, token);
                SetTransitioning(false);
            }
            catch (OperationCanceledException)
            {
                // Показ прервало скрытие или уничтожение — блокировку снимет тот, кто прервал.
            }
        }

        public virtual async UniTask Hide()
        {
            if (!_isOpened || _isClosing || _destroyToken.IsCancellationRequested)
                return;

            _isClosing = true;

            CancellationToken token = BeginTransition();
            KillTweens();
            SetTransitioning(true);

            try
            {
                await Animation.PlayHide(AnimationContext, token);
            }
            catch (OperationCanceledException)
            {
                return;
            }

            _isOpened = false;
            _isClosing = false;
            SetTransitioning(false);
            gameObject.SetActive(false);
            OnClosedWindow?.Invoke();
        }

        public void SetInteractable(bool value)
        {
            if (_canvasGroup != null)
                _canvasGroup.interactable = value;
        }

        /// <summary>Растянуть окно на весь канвас — один раз, при первом показе.</summary>
        private void PrepareLayout()
        {
            if (_layoutPrepared)
                return;

            _layoutPrepared = true;
            var rectTransform = (RectTransform)transform;

            rectTransform.anchorMin = Vector2.zero;
            rectTransform.anchorMax = Vector2.one;
            rectTransform.pivot = new Vector2(0.5f, 0.5f);
            rectTransform.anchoredPosition = Vector2.zero;
            rectTransform.sizeDelta = Vector2.zero;
            rectTransform.localScale = Vector3.one;
        }

        /// <summary>
        /// Пересчитать layout сразу, в этом же кадре (раньше окно ждало два кадра).
        /// Наследник может вызвать после смены содержимого.
        /// </summary>
        protected void RebuildLayout()
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)transform);
        }

        // На время анимации окно не ловит клики: нельзя нажать кнопку исчезающего окна или дважды открыть следующее.
        private void SetTransitioning(bool value)
        {
            IsTransitioning = value;

            if (_canvasGroup != null)
                _canvasGroup.blocksRaycasts = !value;
        }

        protected void CloseWindow()
        {
            Hide().Forget();
        }

        protected virtual IWindowAnimation CreateDefaultAnimation() => new FadeWindowAnimation();

        private CancellationToken BeginTransition()
        {
            _transitionCts?.Cancel();
            _transitionCts?.Dispose();
            _transitionCts = CancellationTokenSource.CreateLinkedTokenSource(_destroyToken);
            return _transitionCts.Token;
        }

        // Анимация сама знает, какие твины запускала: окно не зависит от конкретной библиотеки твинов.
        private void KillTweens()
        {
            Animation.Kill(AnimationContext);
        }

        protected virtual void OnDestroy()
        {
            _transitionCts?.Cancel();
            _transitionCts?.Dispose();
            _transitionCts = null;

            _resolvedAnimation?.Kill(AnimationContext);
        }
    }

    public enum WindowKind
    {
        Screen,
        Popup
    }

    public enum ContextWindowType
    {
        Scene,
        Global,
        Session
    }
}
