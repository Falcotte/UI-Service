using System.Collections;
using System.Threading;
using System.Threading.Tasks;
using DG.Tweening;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace AngryKoala.UI.Tests
{
    public sealed class DOTweenExtensionsTests
    {
        private float _value;

        private const float _shortDuration = 0.1f;
        private const float _longDuration = 60f;
        private const int _killFrameCount = 3;

        [SetUp]
        public void SetUp()
        {
            _value = 0f;
        }

        [TearDown]
        public void TearDown()
        {
            DOTween.KillAll();
        }

        [UnityTest]
        public IEnumerator AwaitCompletionAsync_TweenCompletes_CompletesTheTask()
        {
            var tween = CreateTween(_shortDuration);

            yield return TaskTestUtility.AwaitSuccess(tween.AwaitCompletionAsync());

            Assert.AreEqual(1f, _value, 0.0001f);
        }

        [UnityTest]
        public IEnumerator AwaitCompletionAsync_TokenCancelled_KillsTheTweenAndCancelsTheTask()
        {
            var tween = CreateTween(_longDuration);

            using var cancellationTokenSource = new CancellationTokenSource();

            var task = tween.AwaitCompletionAsync(cancellationTokenSource.Token);
            yield return null;

            cancellationTokenSource.Cancel();
            yield return TaskTestUtility.Await(task);

            Assert.IsTrue(TaskTestUtility.WasCancelled(task));
            Assert.IsFalse(tween.active);
        }

        [UnityTest]
        public IEnumerator AwaitCompletionAsync_TokenAlreadyCancelled_KillsTheTweenAndReturnsACancelledTask()
        {
            var tween = CreateTween(_longDuration);

            using var cancellationTokenSource = new CancellationTokenSource();
            cancellationTokenSource.Cancel();

            var task = tween.AwaitCompletionAsync(cancellationTokenSource.Token);

            Assert.IsTrue(task.IsCanceled);
            Assert.IsFalse(tween.active);

            yield return null;
        }

        [UnityTest]
        public IEnumerator AwaitCompletionAsync_NullTween_ReturnsACompletedTask()
        {
            Tween tween = null;

            var task = tween.AwaitCompletionAsync();

            Assert.IsTrue(task.IsCompletedSuccessfully);

            yield return null;
        }

        [UnityTest]
        public IEnumerator AwaitCompletionAsync_InactiveTween_ReturnsACompletedTask()
        {
            var tween = CreateTween(_longDuration);
            tween.Kill();

            var task = tween.AwaitCompletionAsync();

            Assert.IsTrue(task.IsCompletedSuccessfully);

            yield return null;
        }

        [UnityTest]
        public IEnumerator AwaitCompletionAsync_TweenKilledExternally_CompletesTheTaskNormally()
        {
            var tween = CreateTween(_longDuration);

            var task = tween.AwaitCompletionAsync();
            yield return null;

            tween.Kill();

            yield return TaskTestUtility.AwaitSuccess(task);
        }

        [UnityTest]
        public IEnumerator AwaitCompletionAsync_LoopingTween_CompletesWhenAllLoopsAreDone()
        {
            var tween = CreateTween(_shortDuration).SetLoops(3);

            var task = tween.AwaitCompletionAsync();

            while (tween.active && tween.CompletedLoops() < 1)
            {
                yield return null;
            }

            if (tween.active && tween.CompletedLoops() < 3)
            {
                Assert.IsFalse(task.IsCompleted);
            }

            yield return TaskTestUtility.AwaitSuccess(task);

            Assert.IsFalse(tween.active);
        }

        [UnityTest]
        public IEnumerator AwaitCompletionAsync_LoopingTweenKilled_CompletesTheTask()
        {
            var tween = CreateTween(_shortDuration).SetLoops(-1);

            var task = tween.AwaitCompletionAsync();
            yield return null;

            Assert.IsFalse(task.IsCompleted);

            tween.Kill();

            yield return TaskTestUtility.AwaitSuccess(task);
        }

        [UnityTest]
        public IEnumerator AwaitCompletionAsync_CompletedTweenWithAutoKillOff_ReturnsACompletedTask()
        {
            var tween = CreateTween(_shortDuration).SetAutoKill(false);

            while (!tween.IsComplete())
            {
                yield return null;
            }

            Assert.IsTrue(tween.active);

            var task = tween.AwaitCompletionAsync();

            Assert.IsTrue(task.IsCompletedSuccessfully);
        }

        [UnityTest]
        public IEnumerator AwaitCompletionAsync_TokenCancelledFromAnotherThread_CancelsTheTaskAndKillsTheTween()
        {
            var tween = CreateTween(_longDuration);

            using var cancellationTokenSource = new CancellationTokenSource();

            var task = tween.AwaitCompletionAsync(cancellationTokenSource.Token);
            yield return null;

            var cancelTask = Task.Run(() => cancellationTokenSource.Cancel());

            yield return TaskTestUtility.Await(cancelTask);
            yield return TaskTestUtility.Await(task);

            for (var frame = 0; frame < _killFrameCount && tween.active; frame++)
            {
                yield return null;
            }

            Assert.IsTrue(TaskTestUtility.WasCancelled(task));
            Assert.IsFalse(tween.active);
        }

        private Tween CreateTween(float duration)
        {
            return DOTween.To(() => _value, value => _value = value, 1f, duration).SetUpdate(true);
        }
    }
}
