using System.Collections;
using System.Text.RegularExpressions;
using System.Threading;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace AngryKoala.UI.Tests
{
    public sealed class UIServiceShowHideTests : UIServiceTestBase
    {
        [UnityTest]
        public IEnumerator Show_NotLoaded_LoadsAndShowsUnderTheScreenRoot()
        {
            AddScreen("A");

            var task = Service.ShowScreenAsync("A");
            yield return TaskTestUtility.AwaitSuccess(task);

            var screen = task.Result;

            Assert.AreEqual(ScreenRoot, screen.GetGameObject().transform.parent);
            Assert.IsTrue(screen.GetGameObject().activeSelf);
            Assert.IsTrue(screen.IsVisible);
            Assert.AreEqual(1, Loader.InstantiateCount);
        }

        [UnityTest]
        public IEnumerator Show_UnknownKey_LogsErrorAndReturnsNull()
        {
            LogAssert.Expect(LogType.Error, new Regex("No screen is registered under the key 'Missing'"));

            var task = Service.ShowScreenAsync("Missing");
            yield return TaskTestUtility.AwaitSuccess(task);

            Assert.IsNull(task.Result);
        }

        [UnityTest]
        public IEnumerator Show_TwoCallsBeforeTheLoadCompletes_InstantiatesOnce()
        {
            AddScreen("A");
            Loader.HoldLoads = true;

            var first = Service.ShowScreenAsync("A");
            var second = Service.ShowScreenAsync("A");

            Loader.CompleteHeldLoads();

            yield return TaskTestUtility.AwaitSuccess(first);
            yield return TaskTestUtility.AwaitSuccess(second);

            Assert.IsNotNull(first.Result);
            Assert.AreSame(first.Result, second.Result);
            Assert.AreEqual(1, Loader.InstantiateCount);
        }

        [UnityTest]
        public IEnumerator Show_Loaded_MovesItToTheScreenRootAndShowsIt()
        {
            AddScreen("A");

            var loadTask = Service.LoadScreenAsync("A");
            yield return TaskTestUtility.AwaitSuccess(loadTask);

            Assert.AreEqual(InactiveRoot, loadTask.Result.GetGameObject().transform.parent);

            var showTask = Service.ShowScreenAsync("A");
            yield return TaskTestUtility.AwaitSuccess(showTask);

            var screen = showTask.Result;

            Assert.AreSame(loadTask.Result, screen);
            Assert.AreEqual(ScreenRoot, screen.GetGameObject().transform.parent);
            Assert.IsTrue(screen.IsVisible);
        }

        [UnityTest]
        public IEnumerator Show_Instant_SkipsTheAnimatedHook()
        {
            AddScreen("A");

            var task = Service.ShowScreenAsync<TestScreen>("A", TransitionStyle.Instant);
            yield return TaskTestUtility.AwaitSuccess(task);

            CollectionAssert.Contains(task.Result.Calls, "OnShowInstant");
            CollectionAssert.DoesNotContain(task.Result.Calls, "OnShowAsync");
        }

        [UnityTest]
        public IEnumerator Show_CancelledDuringTheTransition_ThrowsAndKeepsTheScreenUsable()
        {
            AddScreen("A");

            var loadTask = Service.LoadScreenAsync<TestScreen>("A");
            yield return TaskTestUtility.AwaitSuccess(loadTask);

            var screen = loadTask.Result;
            screen.HoldShow = true;

            using var cancellationTokenSource = new CancellationTokenSource();

            var cancelledTask = Service.ShowScreenAsync("A", TransitionStyle.Animated, cancellationTokenSource.Token);
            yield return null;

            cancellationTokenSource.Cancel();
            yield return TaskTestUtility.Await(cancelledTask);

            Assert.IsTrue(TaskTestUtility.WasCancelled(cancelledTask));
            Assert.AreEqual(0, Loader.ReleaseCount);

            screen.HoldShow = false;

            var showTask = Service.ShowScreenAsync("A");
            yield return TaskTestUtility.AwaitSuccess(showTask);

            Assert.AreSame(screen, showTask.Result);
            Assert.AreEqual(1, Loader.InstantiateCount);
        }

        [UnityTest]
        public IEnumerator Show_NotLoadedAndCancelledDuringTheTransition_KeepsTheScreenLoaded()
        {
            var template = AddScreen("A");
            template.HoldShow = true;

            using var cancellationTokenSource = new CancellationTokenSource();

            var cancelledTask = Service.ShowScreenAsync("A", TransitionStyle.Animated, cancellationTokenSource.Token);
            yield return null;

            cancellationTokenSource.Cancel();
            yield return TaskTestUtility.Await(cancelledTask);

            Assert.IsTrue(TaskTestUtility.WasCancelled(cancelledTask));
            Assert.AreEqual(0, Loader.ReleaseCount);

            var getTask = Service.GetScreenAsync<TestScreen>("A");
            yield return TaskTestUtility.AwaitSuccess(getTask);

            var screen = getTask.Result;
            screen.HoldShow = false;

            var showTask = Service.ShowScreenAsync("A");
            yield return TaskTestUtility.AwaitSuccess(showTask);

            Assert.AreSame(screen, showTask.Result);
            Assert.AreEqual(1, Loader.InstantiateCount);
        }

        [UnityTest]
        public IEnumerator Show_AlreadyCancelledToken_ThrowsAndLoadsNothing()
        {
            AddScreen("A");

            using var cancellationTokenSource = new CancellationTokenSource();
            cancellationTokenSource.Cancel();

            var task = Service.ShowScreenAsync("A", TransitionStyle.Animated, cancellationTokenSource.Token);
            yield return TaskTestUtility.Await(task);

            Assert.IsTrue(TaskTestUtility.WasCancelled(task));
            Assert.AreEqual(0, Loader.InstantiateCount);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator Hide_Deactivate_MovesTheScreenToTheInactiveRoot()
        {
            AddScreen("A");

            var showTask = Service.ShowScreenAsync("A");
            yield return TaskTestUtility.AwaitSuccess(showTask);

            var hideTask = Service.HideScreenAsync("A");
            yield return TaskTestUtility.AwaitSuccess(hideTask);

            var screen = showTask.Result;

            Assert.AreEqual(InactiveRoot, screen.GetGameObject().transform.parent);
            Assert.IsFalse(screen.GetGameObject().activeSelf);
            Assert.IsFalse(screen.IsVisible);
            Assert.AreEqual(0, Loader.ReleaseCount);
        }

        [UnityTest]
        public IEnumerator Hide_Unload_ReleasesTheInstance()
        {
            AddScreen("A");

            var showTask = Service.ShowScreenAsync("A");
            yield return TaskTestUtility.AwaitSuccess(showTask);

            var hideTask = Service.HideScreenAsync("A", ScreenHideBehaviour.Unload);
            yield return TaskTestUtility.AwaitSuccess(hideTask);

            Assert.AreEqual(1, Loader.ReleaseCount);

            var showAgainTask = Service.ShowScreenAsync("A");
            yield return TaskTestUtility.AwaitSuccess(showAgainTask);

            Assert.AreEqual(2, Loader.InstantiateCount);
        }

        [UnityTest]
        public IEnumerator Hide_NotLoaded_DoesNothing()
        {
            AddScreen("A");

            var task = Service.HideScreenAsync("A");
            yield return TaskTestUtility.AwaitSuccess(task);

            Assert.AreEqual(0, Loader.InstantiateCount);
            Assert.AreEqual(0, Loader.ReleaseCount);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator Unload_Loaded_ReleasesTheInstance()
        {
            AddScreen("A");

            var loadTask = Service.LoadScreenAsync("A");
            yield return TaskTestUtility.AwaitSuccess(loadTask);

            var unloadTask = Service.UnloadScreenAsync("A");
            yield return TaskTestUtility.AwaitSuccess(unloadTask);

            Assert.AreEqual(1, Loader.ReleaseCount);
        }

        [UnityTest]
        public IEnumerator Unload_NotLoaded_DoesNothing()
        {
            AddScreen("A");

            var task = Service.UnloadScreenAsync("A");
            yield return TaskTestUtility.AwaitSuccess(task);

            Assert.AreEqual(0, Loader.ReleaseCount);
            LogAssert.NoUnexpectedReceived();
        }
    }
}
