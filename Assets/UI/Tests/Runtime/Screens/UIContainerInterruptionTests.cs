using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace AngryKoala.UI.Tests
{
    public sealed class UIContainerInterruptionTests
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
        public IEnumerator Hide_WhileShowIsInFlight_EndsTheShowOnceThenHides()
        {
            var screen = CreateScreen();
            screen.HoldShow = true;

            var showTask = screen.ShowAsync();
            yield return null;

            var hideTask = screen.HideAsync();

            yield return TaskTestUtility.AwaitSuccess(showTask);
            yield return TaskTestUtility.AwaitSuccess(hideTask);

            CollectionAssert.AreEqual(
                new[]
                {
                    "OnBeforeShow", "OnShowAsync", "OnShowInstant", "OnAfterShow", "OnBeforeHide", "OnHideAsync",
                    "OnAfterHide"
                },
                screen.Calls);
            Assert.IsFalse(screen.IsVisible);
            Assert.IsFalse(screen.gameObject.activeSelf);
        }

        [UnityTest]
        public IEnumerator Show_WhileHideIsInFlight_EndsTheHideOnceThenShows()
        {
            var screen = CreateScreen();

            yield return TaskTestUtility.AwaitSuccess(screen.ShowAsync());
            screen.Calls.Clear();
            screen.HoldHide = true;

            var hideTask = screen.HideAsync();
            yield return null;

            var showTask = screen.ShowAsync();

            yield return TaskTestUtility.AwaitSuccess(hideTask);
            yield return TaskTestUtility.AwaitSuccess(showTask);

            CollectionAssert.AreEqual(
                new[]
                {
                    "OnBeforeHide", "OnHideAsync", "OnHideInstant", "OnAfterHide", "OnBeforeShow", "OnShowAsync",
                    "OnAfterShow"
                },
                screen.Calls);
            Assert.IsTrue(screen.IsVisible);
            Assert.IsTrue(screen.gameObject.activeSelf);
        }

        [UnityTest]
        public IEnumerator Show_WhileShowIsInFlight_ReturnsAtOnce()
        {
            var screen = CreateScreen();
            screen.HoldShow = true;

            var firstTask = screen.ShowAsync();
            yield return null;

            var secondTask = screen.ShowAsync();

            Assert.IsTrue(secondTask.IsCompleted);
            Assert.IsTrue(screen.IsVisible);
            CollectionAssert.AreEqual(new[] { "OnBeforeShow", "OnShowAsync" }, screen.Calls);

            screen.ReleaseShow();
            yield return TaskTestUtility.AwaitSuccess(firstTask);

            CollectionAssert.AreEqual(new[] { "OnBeforeShow", "OnShowAsync", "OnAfterShow" }, screen.Calls);
        }

        [UnityTest]
        public IEnumerator Hide_WhileHideIsInFlight_ReturnsAtOnce()
        {
            var screen = CreateScreen();

            yield return TaskTestUtility.AwaitSuccess(screen.ShowAsync());
            screen.Calls.Clear();
            screen.HoldHide = true;

            var firstTask = screen.HideAsync();
            yield return null;

            var secondTask = screen.HideAsync();

            Assert.IsTrue(secondTask.IsCompleted);
            CollectionAssert.AreEqual(new[] { "OnBeforeHide", "OnHideAsync" }, screen.Calls);

            screen.ReleaseHide();
            yield return TaskTestUtility.AwaitSuccess(firstTask);

            CollectionAssert.AreEqual(new[] { "OnBeforeHide", "OnHideAsync", "OnAfterHide" }, screen.Calls);
        }

        [UnityTest]
        public IEnumerator Show_InstantWhileAnimatedShowIsInFlight_EndsTheShowOnSpot()
        {
            var screen = CreateScreen();
            screen.HoldShow = true;

            var afterShowCount = 0;
            screen.AfterScreenShow += _ => afterShowCount++;

            var animatedTask = screen.ShowAsync();
            yield return null;

            var instantTask = screen.ShowAsync(TransitionStyle.Instant);

            Assert.IsTrue(instantTask.IsCompleted);
            Assert.AreEqual(1, afterShowCount);

            yield return TaskTestUtility.AwaitSuccess(animatedTask);

            CollectionAssert.AreEqual(
                new[] { "OnBeforeShow", "OnShowAsync", "OnShowInstant", "OnAfterShow" },
                screen.Calls);
            Assert.AreEqual(1, afterShowCount);
            Assert.IsTrue(screen.IsVisible);
            Assert.IsTrue(screen.gameObject.activeSelf);
        }

        [UnityTest]
        public IEnumerator Hide_InstantWhileAnimatedHideIsInFlight_EndsTheHideOnSpot()
        {
            var screen = CreateScreen();

            yield return TaskTestUtility.AwaitSuccess(screen.ShowAsync());
            screen.Calls.Clear();
            screen.HoldHide = true;

            var afterHideCount = 0;
            screen.AfterScreenHide += _ => afterHideCount++;

            var animatedTask = screen.HideAsync();
            yield return null;

            var instantTask = screen.HideAsync(TransitionStyle.Instant);

            Assert.IsTrue(instantTask.IsCompleted);
            Assert.IsFalse(screen.IsVisible);
            Assert.IsFalse(screen.gameObject.activeSelf);
            Assert.AreEqual(1, afterHideCount);

            yield return TaskTestUtility.AwaitSuccess(animatedTask);

            CollectionAssert.AreEqual(
                new[] { "OnBeforeHide", "OnHideAsync", "OnHideInstant", "OnAfterHide" },
                screen.Calls);
            Assert.AreEqual(1, afterHideCount);
        }

        [UnityTest]
        public IEnumerator Hide_HookThrows_LogsTheExceptionAndEndsHiddenWithoutThrowing()
        {
            var screen = CreateScreen();

            yield return TaskTestUtility.AwaitSuccess(screen.ShowAsync());
            screen.Calls.Clear();
            screen.ThrowInHide = true;

            LogAssert.Expect(LogType.Exception, new Regex("InvalidOperationException"));

            yield return TaskTestUtility.AwaitSuccess(screen.HideAsync());

            Assert.IsFalse(screen.IsVisible);
            Assert.IsFalse(screen.gameObject.activeSelf);
            CollectionAssert.AreEqual(new[] { "OnBeforeHide", "OnHideAsync", "OnHideInstant", "OnAfterHide" },
                screen.Calls);
        }

        [UnityTest]
        public IEnumerator Show_InterruptedWithItsTokenCancelled_Throws()
        {
            var screen = CreateScreen();
            screen.HoldShow = true;
            screen.IgnoreCancellation = true;

            using var cancellationTokenSource = new CancellationTokenSource();

            var showTask = screen.ShowAsync(TransitionStyle.Animated, cancellationTokenSource.Token);
            yield return null;

            var hideTask = screen.HideAsync();
            cancellationTokenSource.Cancel();
            screen.ReleaseShow();

            yield return TaskTestUtility.Await(showTask);
            yield return TaskTestUtility.AwaitSuccess(hideTask);

            Assert.IsTrue(TaskTestUtility.WasCancelled(showTask));
            Assert.AreEqual(1, screen.Calls.FindAll(call => call == "OnAfterShow").Count);
            Assert.IsFalse(screen.IsVisible);
        }

        [UnityTest]
        public IEnumerator Show_InterruptedWithoutCancellation_ReturnsNormally()
        {
            var screen = CreateScreen();
            screen.HoldShow = true;
            screen.IgnoreCancellation = true;

            var showTask = screen.ShowAsync();
            yield return null;

            var hideTask = screen.HideAsync();
            screen.ReleaseShow();

            yield return TaskTestUtility.AwaitSuccess(showTask);
            yield return TaskTestUtility.AwaitSuccess(hideTask);

            Assert.AreEqual(1, screen.Calls.FindAll(call => call == "OnAfterShow").Count);
            Assert.IsFalse(screen.IsVisible);
        }

        [UnityTest]
        public IEnumerator Hide_InstantWhileShowIsInFlight_EndsTheShowThenHides()
        {
            var screen = CreateScreen();
            screen.HoldShow = true;

            var showTask = screen.ShowAsync();
            yield return null;

            var hideTask = screen.HideAsync(TransitionStyle.Instant);

            yield return TaskTestUtility.AwaitSuccess(showTask);
            yield return TaskTestUtility.AwaitSuccess(hideTask);

            CollectionAssert.AreEqual(
                new[]
                {
                    "OnBeforeShow", "OnShowAsync", "OnShowInstant", "OnAfterShow", "OnBeforeHide", "OnHideInstant",
                    "OnAfterHide"
                },
                screen.Calls);
            Assert.IsFalse(screen.IsVisible);
            Assert.IsFalse(screen.gameObject.activeSelf);
        }

        [UnityTest]
        public IEnumerator Show_InstantWhileHideIsInFlight_EndsTheHideThenShows()
        {
            var screen = CreateScreen();

            yield return TaskTestUtility.AwaitSuccess(screen.ShowAsync());
            screen.Calls.Clear();
            screen.HoldHide = true;

            var hideTask = screen.HideAsync();
            yield return null;

            var showTask = screen.ShowAsync(TransitionStyle.Instant);

            yield return TaskTestUtility.AwaitSuccess(hideTask);
            yield return TaskTestUtility.AwaitSuccess(showTask);

            CollectionAssert.AreEqual(
                new[]
                {
                    "OnBeforeHide", "OnHideAsync", "OnHideInstant", "OnAfterHide", "OnBeforeShow", "OnShowInstant",
                    "OnAfterShow"
                },
                screen.Calls);
            Assert.IsTrue(screen.IsVisible);
            Assert.IsTrue(screen.gameObject.activeSelf);
        }

        [UnityTest]
        public IEnumerator Show_AfterScreenHideHandlerShowsAgainWhileAShowInterruptsTheHide_RunsOneShow()
        {
            var screen = CreateScreen();

            yield return TaskTestUtility.AwaitSuccess(screen.ShowAsync());
            screen.Calls.Clear();
            screen.HoldHide = true;

            Task nestedShowTask = null;

            screen.AfterScreenHide += _ => nestedShowTask ??= screen.ShowAsync();

            var hideTask = screen.HideAsync();
            yield return null;

            var showTask = screen.ShowAsync();

            yield return TaskTestUtility.AwaitSuccess(hideTask);
            yield return TaskTestUtility.AwaitSuccess(showTask);
            yield return TaskTestUtility.AwaitSuccess(nestedShowTask);

            CollectionAssert.AreEqual(
                new[]
                {
                    "OnBeforeHide", "OnHideAsync", "OnHideInstant", "OnAfterHide", "OnBeforeShow", "OnShowAsync",
                    "OnAfterShow"
                },
                screen.Calls);
            Assert.IsTrue(screen.IsVisible);
            Assert.IsTrue(screen.gameObject.activeSelf);
        }

        [UnityTest]
        public IEnumerator Show_BeforeScreenShowHandlerHidesInstantly_EndsHiddenWithoutLateEvents()
        {
            var screen = CreateScreen();
            var raisedEvents = new List<string>();
            Task hideTask = null;

            screen.BeforeScreenShow += _ =>
            {
                raisedEvents.Add("BeforeScreenShow");
                hideTask = screen.HideAsync(TransitionStyle.Instant);
            };
            screen.AfterScreenShow += _ => raisedEvents.Add("AfterScreenShow");
            screen.BeforeScreenHide += _ => raisedEvents.Add("BeforeScreenHide");
            screen.AfterScreenHide += _ => raisedEvents.Add("AfterScreenHide");

            yield return TaskTestUtility.AwaitSuccess(screen.ShowAsync());
            yield return TaskTestUtility.AwaitSuccess(hideTask);
            yield return null;

            CollectionAssert.AreEqual(
                new[] { "BeforeScreenShow", "AfterScreenShow", "BeforeScreenHide", "AfterScreenHide" },
                raisedEvents);
            CollectionAssert.AreEqual(
                new[] { "OnBeforeShow", "OnShowInstant", "OnAfterShow", "OnBeforeHide", "OnHideInstant", "OnAfterHide" },
                screen.Calls);
            Assert.IsFalse(screen.IsVisible);
            Assert.IsFalse(screen.gameObject.activeSelf);
        }

        [UnityTest]
        public IEnumerator Show_ScreenHidesItselfInOnEnable_EndsHidden()
        {
            var screenObject = new GameObject("HideOnEnableScreen", typeof(RectTransform));
            screenObject.SetActive(false);
            _objects.Add(screenObject);

            var screen = screenObject.AddComponent<HideOnEnableTestScreen>();
            screen.HideOnEnable = true;

            yield return TaskTestUtility.AwaitSuccess(screen.ShowAsync());
            yield return null;

            Assert.IsFalse(screen.IsVisible);
            Assert.IsFalse(screen.gameObject.activeSelf);
        }

        [UnityTest]
        public IEnumerator Show_DestroyedImmediatelyInsideAHook_EndsQuietly()
        {
            var screenObject = new GameObject("SelfDestroyingScreen", typeof(RectTransform));
            screenObject.SetActive(false);
            _objects.Add(screenObject);

            var screen = screenObject.AddComponent<SelfDestroyingTestScreen>();
            screen.DestroyInBeforeShow = true;

            var task = screen.ShowAsync();
            yield return TaskTestUtility.AwaitSuccess(task);

            CollectionAssert.AreEqual(new[] { "OnBeforeShow" }, screen.Calls);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator Hide_DestroyedImmediatelyInsideAHook_EndsQuietly()
        {
            var screenObject = new GameObject("SelfDestroyingScreen", typeof(RectTransform));
            screenObject.SetActive(false);
            _objects.Add(screenObject);

            var screen = screenObject.AddComponent<SelfDestroyingTestScreen>();

            yield return TaskTestUtility.AwaitSuccess(screen.ShowAsync(TransitionStyle.Instant));
            screen.Calls.Clear();
            screen.DestroyInHideInstant = true;

            var task = screen.HideAsync(TransitionStyle.Instant);
            yield return TaskTestUtility.AwaitSuccess(task);

            CollectionAssert.AreEqual(new[] { "OnBeforeHide", "OnHideInstant" }, screen.Calls);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator Hide_DestroyedDuringTheTransition_EndsQuietly()
        {
            var screen = CreateScreen();

            yield return TaskTestUtility.AwaitSuccess(screen.ShowAsync());
            screen.Calls.Clear();
            screen.HoldHide = true;

            var task = screen.HideAsync();
            yield return null;

            Object.Destroy(screen.gameObject);
            yield return null;
            yield return null;

            Assert.IsTrue(task.IsCompletedSuccessfully);
            CollectionAssert.AreEqual(new[] { "OnBeforeHide", "OnHideAsync" }, screen.Calls);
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
