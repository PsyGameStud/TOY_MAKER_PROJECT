using System;
using System.Text.RegularExpressions;
using System.Threading;
using Core.Foundation.Tweening;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Core.Tests
{
    /// <summary>Твины гоняются вручную (Update), без TweenRunner и PlayerLoop.</summary>
    public class TweenTests
    {
        private static Tween Make(float duration, Action<float> apply)
        {
            var tween = new Tween(duration, apply);
            tween.Start();
            return tween;
        }

        [Test]
        public void EveryEase_StartsAtZero_EndsAtOne([Values] Ease ease)
        {
            Assert.That(Easing.Evaluate(ease, 0f), Is.EqualTo(0f).Within(1e-4f));
            Assert.That(Easing.Evaluate(ease, 1f), Is.EqualTo(1f).Within(1e-4f));
        }

        [Test]
        public void EaseShapes_AndValuesCompatibleWithDOTween()
        {
            Assert.That(Easing.Evaluate(Ease.Linear, 0.25f), Is.EqualTo(0.25f).Within(1e-6f));
            Assert.That(Easing.Evaluate(Ease.OutBack, 0.7f), Is.GreaterThan(1f));
            // Числа enum совпадают с DOTween — на них ссылаются сериализованные префабы.
            Assert.That((int)Ease.InBack, Is.EqualTo(26));
            Assert.That((int)Ease.OutBack, Is.EqualTo(27));
        }

        [Test]
        public void Lifecycle_StartProgressComplete()
        {
            float value = -1f;
            int completed = 0, killed = 0;
            Tween tween = Make(1f, v => value = v).SetEase(Ease.Linear)
                .OnComplete(() => completed++)
                .OnKill(() => killed++);

            Assert.That(value, Is.EqualTo(0f), "Start value is applied immediately.");

            tween.Update(0.5f, 0.5f);
            Assert.That(value, Is.EqualTo(0.5f).Within(1e-6f));

            tween.Update(0f, 10f);
            Assert.That(value, Is.EqualTo(0.5f).Within(1e-6f), "Scaled tween ignores unscaled time.");

            tween.Update(0.6f, 0.6f);
            Assert.That(value, Is.EqualTo(1f));
            Assert.That(tween.IsActive, Is.False);
            Assert.That(tween.IsCompleted, Is.True);
            Assert.That(completed, Is.EqualTo(1));
            Assert.That(killed, Is.EqualTo(1));

            tween.Update(1f, 1f);
            Assert.That(completed, Is.EqualTo(1), "No updates after finish.");
        }

        [Test]
        public void IgnoreTimeScale_UsesUnscaledTime()
        {
            float value = 0f;
            Tween tween = Make(1f, v => value = v).SetEase(Ease.Linear).SetIgnoreTimeScale();

            tween.Update(0f, 0.25f);

            Assert.That(value, Is.EqualTo(0.25f).Within(1e-6f));
        }

        [Test]
        public void Kill_StopsWithoutComplete_KillTrue_JumpsToEnd()
        {
            float value = 0f;
            int completed = 0, killed = 0;

            Tween plain = Make(1f, v => value = v).OnComplete(() => completed++).OnKill(() => killed++);
            plain.Kill();
            Assert.That(plain.IsActive, Is.False);
            Assert.That(plain.IsCompleted, Is.False);
            Assert.That(completed, Is.Zero);
            Assert.That(killed, Is.EqualTo(1));

            Tween toEnd = Make(1f, v => value = v).OnComplete(() => completed++);
            toEnd.Kill(complete: true);
            Assert.That(value, Is.EqualTo(1f));
            Assert.That(completed, Is.EqualTo(1));
            Assert.That(toEnd.IsCompleted, Is.True);
        }

        [Test]
        public void ZeroDuration_CompletesOnFirstUpdate()
        {
            float value = 0f;
            Tween tween = Make(0f, v => value = v);

            tween.Update(0.016f, 0.016f);

            Assert.That(tween.IsCompleted, Is.True);
            Assert.That(value, Is.EqualTo(1f));
        }

        [Test]
        public void AsUniTask_CompletesOnFinishAndKill_CancelsOnToken()
        {
            Tween finished = Make(1f, _ => { });
            UniTask finishedTask = finished.AsUniTask();
            Assert.That(finishedTask.Status, Is.EqualTo(UniTaskStatus.Pending));
            finished.Update(2f, 2f);
            Assert.That(finishedTask.Status, Is.EqualTo(UniTaskStatus.Succeeded));

            Tween killed = Make(1f, _ => { });
            UniTask killedTask = killed.AsUniTask();
            killed.Kill();
            Assert.That(killedTask.Status, Is.EqualTo(UniTaskStatus.Succeeded));

            var cancellation = new CancellationTokenSource();
            Tween cancelled = Make(1f, _ => { });
            UniTask cancelledTask = cancelled.AsUniTask(cancellation.Token);
            cancellation.Cancel();
            Assert.That(cancelled.IsActive, Is.False);
            Assert.That(cancelledTask.Status, Is.EqualTo(UniTaskStatus.Canceled));
        }

        [Test]
        public void ExceptionInUpdate_KillsTween_InsteadOfBreakingTheLoop()
        {
            LogAssert.Expect(LogType.Error, new Regex(@"\[Tween\] Update failed"));
            bool throwNow = false;
            Tween tween = Make(1f, _ =>
            {
                if (throwNow)
                    throw new InvalidOperationException("boom");
            });

            throwNow = true;
            tween.Update(0.1f, 0.1f);

            Assert.That(tween.IsActive, Is.False);
        }

        [Test]
        public void LinkedTarget_Destroyed_StopsTween()
        {
            var target = new GameObject("TweenTarget");
            float value = 0f;
            Tween tween = Make(1f, v => value = v).SetLink(target);

            UnityEngine.Object.DestroyImmediate(target);
            tween.Update(0.5f, 0.5f);

            Assert.That(tween.IsActive, Is.False);
            Assert.That(value, Is.EqualTo(0f));
        }
    }
}
