using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Threading;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace AngryKoala.UI.Tests
{
    public sealed class UIContainerTests
    {
        private readonly List<GameObject> _objects = new();

        [TearDown]
        public void TearDown()
        {
            foreach (var gameObject in _objects)
            {
                if (gameObject != null)
                {
                    Object.DestroyImmediate(gameObject);
                }
            }

            _objects.Clear();
        }

        [UnityTest]
        public IEnumerator Show_Animated_CallsTheHooksInOrder()
        {
            var screen = CreateScreen();

            yield return TaskTestUtility.AwaitSuccess(screen.ShowAsync());

            CollectionAssert.AreEqual(new[] { "OnBeforeShow", "OnShowAsync", "OnAfterShow" }, screen.Calls);
            Assert.IsTrue(screen.IsVisible);
            Assert.IsTrue(screen.gameObject.activeSelf);
        }

        [UnityTest]
        public IEnumerator Hide_Animated_CallsTheHooksInOrder()
        {
            var screen = CreateScreen();

            yield return TaskTestUtility.AwaitSuccess(screen.ShowAsync());
            screen.Calls.Clear();

            yield return TaskTestUtility.AwaitSuccess(screen.HideAsync());

            CollectionAssert.AreEqual(new[] { "OnBeforeHide", "OnHideAsync", "OnAfterHide" }, screen.Calls);
            Assert.IsFalse(screen.IsVisible);
            Assert.IsFalse(screen.gameObject.activeSelf);
        }

        [UnityTest]
        public IEnumerator Show_WhenAlreadyVisible_DoesNothing()
        {
            var screen = CreateScreen();

            yield return TaskTestUtility.AwaitSuccess(screen.ShowAsync());
            var callCount = screen.Calls.Count;

            yield return TaskTestUtility.AwaitSuccess(screen.ShowAsync());

            Assert.AreEqual(callCount, screen.Calls.Count);
        }

        [UnityTest]
        public IEnumerator Hide_WhenNotVisible_DoesNothing()
        {
            var screen = CreateScreen();

            yield return TaskTestUtility.AwaitSuccess(screen.HideAsync());

            Assert.IsEmpty(screen.Calls);
        }

        [UnityTest]
        public IEnumerator Show_CancelledDuringTheTransition_EndsVisibleAndThrows()
        {
            var screen = CreateScreen();
            screen.HoldShow = true;

            using var cancellationTokenSource = new CancellationTokenSource();

            var task = screen.ShowAsync(TransitionStyle.Animated, cancellationTokenSource.Token);
            yield return null;

            cancellationTokenSource.Cancel();
            yield return TaskTestUtility.Await(task);

            Assert.IsTrue(TaskTestUtility.WasCancelled(task));
            Assert.IsTrue(screen.IsVisible);
            Assert.GreaterOrEqual(screen.Calls.Count, 2);
            Assert.AreEqual("OnShowInstant", screen.Calls[screen.Calls.Count - 2]);
            Assert.AreEqual("OnAfterShow", screen.Calls[screen.Calls.Count - 1]);
        }

        [UnityTest]
        public IEnumerator Hide_CancelledDuringTheTransition_EndsHiddenAndThrows()
        {
            var screen = CreateScreen();

            yield return TaskTestUtility.AwaitSuccess(screen.ShowAsync());
            screen.Calls.Clear();
            screen.HoldHide = true;

            using var cancellationTokenSource = new CancellationTokenSource();

            var task = screen.HideAsync(TransitionStyle.Animated, cancellationTokenSource.Token);
            yield return null;

            cancellationTokenSource.Cancel();
            yield return TaskTestUtility.Await(task);

            Assert.IsTrue(TaskTestUtility.WasCancelled(task));
            Assert.IsFalse(screen.IsVisible);
            Assert.IsFalse(screen.gameObject.activeSelf);
            Assert.GreaterOrEqual(screen.Calls.Count, 2);
            Assert.AreEqual("OnHideInstant", screen.Calls[screen.Calls.Count - 2]);
            Assert.AreEqual("OnAfterHide", screen.Calls[screen.Calls.Count - 1]);
        }

        [UnityTest]
        public IEnumerator Show_HookThrows_LogsTheExceptionAndEndsVisibleWithoutThrowing()
        {
            var screen = CreateScreen();
            screen.ThrowInShow = true;

            LogAssert.Expect(LogType.Exception, new Regex("InvalidOperationException"));

            var task = screen.ShowAsync();
            yield return TaskTestUtility.AwaitSuccess(task);

            Assert.IsTrue(screen.IsVisible);
            CollectionAssert.Contains(screen.Calls, "OnAfterShow");
        }

        [UnityTest]
        public IEnumerator Show_DestroyedDuringTheTransition_EndsQuietly()
        {
            var screen = CreateScreen();
            screen.HoldShow = true;

            var task = screen.ShowAsync();
            yield return null;

            Object.Destroy(screen.gameObject);
            yield return null;
            yield return null;

            Assert.IsTrue(task.IsCompleted);
            LogAssert.NoUnexpectedReceived();
        }

        private TestScreen CreateScreen()
        {
            var screenObject = new GameObject("TestScreen", typeof(RectTransform));
            screenObject.SetActive(false);
            _objects.Add(screenObject);

            return screenObject.AddComponent<TestScreen>();
        }
    }
}
