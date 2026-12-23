using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using AngryKoala.Services;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace AngryKoala.UI.Tests
{
    public sealed class UIServiceEdgeCaseTests : UIServiceTestBase
    {
        [UnityTest]
        public IEnumerator Load_CancelledByOneCallerWhileAnotherWaits_TheOtherGetsTheScreen()
        {
            AddScreen("A");
            Loader.HoldLoads = true;

            using var cancellationTokenSource = new CancellationTokenSource();

            var cancelledTask = Service.LoadScreenAsync("A", cancellationTokenSource.Token);
            var waitingTask = Service.LoadScreenAsync("A");

            cancellationTokenSource.Cancel();

            yield return TaskTestUtility.Await(cancelledTask);

            Assert.IsTrue(TaskTestUtility.WasCancelled(cancelledTask));
            Assert.IsFalse(waitingTask.IsCompleted);

            Loader.CompleteHeldLoads();
            yield return TaskTestUtility.AwaitSuccess(waitingTask);

            Assert.IsNotNull(waitingTask.Result);
            Assert.AreEqual(1, Loader.InstantiateCount);
            Assert.AreEqual(0, Loader.ReleaseCount);
        }

        [UnityTest]
        public IEnumerator Load_EveryCallerCancelled_LoadsTheScreenHiddenWhenItArrives()
        {
            AddScreen("A");
            Loader.HoldLoads = true;

            using var firstTokenSource = new CancellationTokenSource();
            using var secondTokenSource = new CancellationTokenSource();

            var firstTask = Service.LoadScreenAsync("A", firstTokenSource.Token);
            var secondTask = Service.LoadScreenAsync("A", secondTokenSource.Token);

            firstTokenSource.Cancel();
            secondTokenSource.Cancel();

            yield return TaskTestUtility.Await(firstTask);
            yield return TaskTestUtility.Await(secondTask);

            Assert.IsTrue(TaskTestUtility.WasCancelled(firstTask));
            Assert.IsTrue(TaskTestUtility.WasCancelled(secondTask));

            Loader.CompleteHeldLoads();
            yield return null;

            var getTask = Service.GetScreenAsync<TestScreen>("A");
            yield return TaskTestUtility.AwaitSuccess(getTask);

            var screenObject = GameObjectOf(getTask.Result);

            Assert.IsFalse(getTask.Result.IsVisible);
            Assert.AreEqual(InactiveRoot, screenObject.transform.parent);
            Assert.IsFalse(screenObject.activeSelf);
            Assert.AreEqual(1, Loader.InstantiateCount);
            Assert.AreEqual(0, Loader.ReleaseCount);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator Load_WithoutACancellationToken_WaitsForTheLoad()
        {
            AddScreen("A");
            Loader.HoldLoads = true;

            var firstTask = Service.LoadScreenAsync("A");
            var secondTask = Service.GetScreenAsync<TestScreen>("A");

            yield return null;

            Assert.IsFalse(firstTask.IsCompleted);
            Assert.IsFalse(secondTask.IsCompleted);

            Loader.CompleteHeldLoads();
            yield return TaskTestUtility.AwaitSuccess(firstTask);
            yield return TaskTestUtility.AwaitSuccess(secondTask);

            Assert.IsNotNull(firstTask.Result);
            Assert.AreSame(firstTask.Result, secondTask.Result);
            Assert.AreEqual(1, Loader.InstantiateCount);
        }

        [UnityTest]
        public IEnumerator Show_CancelledDuringTheLoad_EndsAtOnceAndDoesNotShowTheScreenWhenItArrives()
        {
            AddScreen("A");
            Loader.HoldLoads = true;

            using var cancellationTokenSource = new CancellationTokenSource();

            var showTask = Service.ShowScreenAsync("A", TransitionStyle.Animated, cancellationTokenSource.Token);

            cancellationTokenSource.Cancel();
            yield return TaskTestUtility.Await(showTask);

            Assert.IsTrue(TaskTestUtility.WasCancelled(showTask));

            Loader.CompleteHeldLoads();
            yield return null;

            var getTask = Service.GetScreenAsync<TestScreen>("A");
            yield return TaskTestUtility.AwaitSuccess(getTask);

            Assert.IsFalse(getTask.Result.IsVisible);
            Assert.IsEmpty(getTask.Result.Calls);
            Assert.AreEqual(InactiveRoot, GameObjectOf(getTask.Result).transform.parent);
            Assert.AreEqual(1, Loader.InstantiateCount);
            Assert.AreEqual(0, Loader.ReleaseCount);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator ShowSubscreen_CancelledDuringTheSubscreenLoad_EndsAtOnceAndLeavesTheParentTrackingUntouched()
        {
            AddParent("Parent");
            AddScreen("Other");
            AddScreen("Sub");

            var parentTask = Service.ShowScreenAsync("Parent");
            yield return TaskTestUtility.AwaitSuccess(parentTask);

            var otherTask = Service.ShowSubscreenAsync("Parent", "Other");
            yield return TaskTestUtility.AwaitSuccess(otherTask);

            Loader.HoldLoads = true;

            using var cancellationTokenSource = new CancellationTokenSource();

            var subscreenTask = Service.ShowSubscreenAsync("Parent", "Sub", TransitionStyle.Animated,
                cancellationTokenSource.Token);

            cancellationTokenSource.Cancel();
            yield return TaskTestUtility.Await(subscreenTask);

            Assert.IsTrue(TaskTestUtility.WasCancelled(subscreenTask));

            Loader.CompleteHeldLoads();
            yield return null;

            var getTask = Service.GetScreenAsync<TestScreen>("Sub");
            yield return TaskTestUtility.AwaitSuccess(getTask);

            Assert.IsFalse(getTask.Result.IsVisible);
            Assert.IsTrue(otherTask.Result.IsVisible);

            var results = new List<ScreenData>();
            Service.GetData(results);

            Assert.AreEqual("Parent", results.Find(data => data.Key == "Other").ParentKey);
            Assert.IsNull(results.Find(data => data.Key == "Sub").ParentKey);

            var hideTask = Service.HideSubscreenAsync("Parent");
            yield return TaskTestUtility.AwaitSuccess(hideTask);

            Assert.IsFalse(otherTask.Result.IsVisible);
            Assert.AreEqual(0, Loader.ReleaseCount);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator Unload_DuringAnInFlightLoad_ReleasesTheInstanceWhenItArrivesAndWaitersGetNull()
        {
            AddScreen("A");
            Loader.HoldLoads = true;

            var loadTask = Service.LoadScreenAsync("A");

            var unloadTask = Service.UnloadScreenAsync("A");
            yield return TaskTestUtility.AwaitSuccess(unloadTask);

            Loader.CompleteHeldLoads();
            yield return TaskTestUtility.AwaitSuccess(loadTask);
            yield return null;

            Assert.IsNull(loadTask.Result);
            Assert.AreEqual(1, Loader.ReleaseCount);
            Assert.AreEqual(0, Loader.LiveInstances.Count);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator Load_FailedThenRetried_LoadsTheScreen()
        {
            AddScreen("A");
            Loader.FailAddress(AddressOf("A"));

            LogAssert.Expect(LogType.Error, new Regex("Screen 'A' could not be loaded"));

            var failedTask = Service.LoadScreenAsync("A");
            yield return TaskTestUtility.AwaitSuccess(failedTask);

            Assert.IsNull(failedTask.Result);

            Loader.ClearFailure(AddressOf("A"));

            var retryTask = Service.LoadScreenAsync("A");
            yield return TaskTestUtility.AwaitSuccess(retryTask);

            Assert.IsNotNull(retryTask.Result);
            Assert.AreEqual(1, Loader.InstantiateCount);
        }

        [UnityTest]
        public IEnumerator Show_WrongScreenType_DoesNotShowTheScreen()
        {
            AddScreen("A");

            LogAssert.Expect(LogType.Error, new Regex("is a TestScreen, not a OtherTestScreen"));

            var wrongTask = Service.ShowScreenAsync<OtherTestScreen>("A");
            yield return TaskTestUtility.AwaitSuccess(wrongTask);

            Assert.IsNull(wrongTask.Result);

            var getTask = Service.GetScreenAsync<TestScreen>("A");
            yield return TaskTestUtility.AwaitSuccess(getTask);

            Assert.IsFalse(getTask.Result.IsVisible);
            Assert.IsEmpty(getTask.Result.Calls);
            Assert.AreEqual(0, Loader.ReleaseCount);
        }

        [UnityTest]
        public IEnumerator Hide_UnloadOnAHiddenLoadedScreen_ReleasesIt()
        {
            AddScreen("A");

            var loadTask = Service.LoadScreenAsync("A");
            yield return TaskTestUtility.AwaitSuccess(loadTask);

            var hideTask = Service.HideScreenAsync("A", ScreenHideBehaviour.Unload);
            yield return TaskTestUtility.AwaitSuccess(hideTask);

            Assert.AreEqual(1, Loader.ReleaseCount);

            var loadAgainTask = Service.LoadScreenAsync("A");
            yield return TaskTestUtility.AwaitSuccess(loadAgainTask);

            Assert.AreEqual(2, Loader.InstantiateCount);
        }

        [UnityTest]
        public IEnumerator Unload_VisibleScreen_RunsItsHideHooks()
        {
            AddScreen("A");

            var showTask = Service.ShowScreenAsync<TestScreen>("A");
            yield return TaskTestUtility.AwaitSuccess(showTask);

            var calls = showTask.Result.Calls;
            var hideEventCount = 0;
            showTask.Result.AfterScreenHide += _ => hideEventCount++;

            var unloadTask = Service.UnloadScreenAsync("A");
            yield return TaskTestUtility.AwaitSuccess(unloadTask);

            CollectionAssert.Contains(calls, "OnBeforeHide");
            CollectionAssert.Contains(calls, "OnHideInstant");
            CollectionAssert.Contains(calls, "OnAfterHide");
            Assert.AreEqual(1, hideEventCount);
            Assert.AreEqual(1, Loader.ReleaseCount);
        }

        [UnityTest]
        public IEnumerator Hide_ParentCancelledMidTransition_StillMovesItToTheInactiveRootAndHidesTheSubscreen()
        {
            AddParent("Parent");
            AddScreen("Sub");

            var parentTask = Service.ShowScreenAsync<TestScreen>("Parent");
            yield return TaskTestUtility.AwaitSuccess(parentTask);

            var subscreenTask = Service.ShowSubscreenAsync("Parent", "Sub");
            yield return TaskTestUtility.AwaitSuccess(subscreenTask);

            var parent = parentTask.Result;
            var subscreen = subscreenTask.Result;
            parent.HoldHide = true;

            using var cancellationTokenSource = new CancellationTokenSource();

            var hideTask = Service.HideScreenAsync("Parent", ScreenHideBehaviour.Deactivate,
                TransitionStyle.Animated, cancellationTokenSource.Token);
            yield return null;

            Assert.IsTrue(subscreen.IsVisible);

            cancellationTokenSource.Cancel();
            yield return TaskTestUtility.Await(hideTask);

            Assert.IsTrue(TaskTestUtility.WasCancelled(hideTask));
            Assert.IsFalse(parent.IsVisible);
            Assert.AreEqual(InactiveRoot, parent.transform.parent);
            Assert.IsFalse(parent.gameObject.activeSelf);
            Assert.IsFalse(subscreen.IsVisible);
            Assert.AreEqual(InactiveRoot, GameObjectOf(subscreen).transform.parent);
        }

        [UnityTest]
        public IEnumerator ShowSubscreen_OnAnotherParent_MovesItAndClearsTheFirstParentTracking()
        {
            AddParent("ParentA");
            AddParent("ParentB");
            AddScreen("Sub");

            var parentATask = Service.ShowScreenAsync<TestScreen>("ParentA");
            yield return TaskTestUtility.AwaitSuccess(parentATask);

            var parentBTask = Service.ShowScreenAsync<TestScreen>("ParentB");
            yield return TaskTestUtility.AwaitSuccess(parentBTask);

            var firstTask = Service.ShowSubscreenAsync("ParentA", "Sub");
            yield return TaskTestUtility.AwaitSuccess(firstTask);

            var secondTask = Service.ShowSubscreenAsync("ParentB", "Sub");
            yield return TaskTestUtility.AwaitSuccess(secondTask);

            var subscreen = secondTask.Result;

            Assert.AreSame(firstTask.Result, subscreen);
            Assert.AreEqual(parentBTask.Result.SubscreenRoot, GameObjectOf(subscreen).transform.parent);

            var hideFirstParentTask = Service.HideSubscreenAsync("ParentA");
            yield return TaskTestUtility.AwaitSuccess(hideFirstParentTask);

            Assert.IsTrue(subscreen.IsVisible);

            var hideSecondParentTask = Service.HideSubscreenAsync("ParentB");
            yield return TaskTestUtility.AwaitSuccess(hideSecondParentTask);

            Assert.IsFalse(subscreen.IsVisible);
        }

        [UnityTest]
        public IEnumerator ShowScreen_ForASubscreenKey_ClearsTheParentTracking()
        {
            AddParent("Parent");
            AddScreen("Sub");

            var parentTask = Service.ShowScreenAsync("Parent");
            yield return TaskTestUtility.AwaitSuccess(parentTask);

            var subscreenTask = Service.ShowSubscreenAsync("Parent", "Sub");
            yield return TaskTestUtility.AwaitSuccess(subscreenTask);

            var topLevelTask = Service.ShowScreenAsync("Sub");
            yield return TaskTestUtility.AwaitSuccess(topLevelTask);

            Assert.AreEqual(ScreenRoot, GameObjectOf(topLevelTask.Result).transform.parent);

            var hideSubscreenTask = Service.HideSubscreenAsync("Parent");
            yield return TaskTestUtility.AwaitSuccess(hideSubscreenTask);

            Assert.IsTrue(topLevelTask.Result.IsVisible);
        }

        [UnityTest]
        public IEnumerator ShowSubscreen_ParentHiddenWhileTheSubscreenLoads_ReturnsTheLoadedSubscreenQuietly()
        {
            AddParent("Parent");
            AddScreen("Sub");

            var parentTask = Service.ShowScreenAsync("Parent");
            yield return TaskTestUtility.AwaitSuccess(parentTask);

            Loader.HoldLoads = true;

            var subscreenTask = Service.ShowSubscreenAsync("Parent", "Sub");

            var hideTask = Service.HideScreenAsync("Parent");
            yield return TaskTestUtility.AwaitSuccess(hideTask);

            Loader.CompleteHeldLoads();
            yield return TaskTestUtility.AwaitSuccess(subscreenTask);

            Assert.IsNotNull(subscreenTask.Result);
            Assert.IsFalse(subscreenTask.Result.IsVisible);
            Assert.AreEqual(0, Loader.ReleaseCount);
            Assert.AreEqual(2, Loader.LiveInstances.Count);

            var results = new List<ScreenData>();
            Service.GetData(results);

            Assert.IsNull(results.Find(data => data.Key == "Sub").ParentKey);

            var hideSubscreenTask = Service.HideSubscreenAsync("Parent");
            yield return TaskTestUtility.AwaitSuccess(hideSubscreenTask);

            Assert.IsFalse(subscreenTask.Result.IsVisible);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator ShowSubscreen_ParentUnloadedWhileTheSubscreenLoads_ReturnsTheLoadedSubscreenQuietly()
        {
            AddParent("Parent");
            AddScreen("Sub");

            var parentTask = Service.ShowScreenAsync("Parent");
            yield return TaskTestUtility.AwaitSuccess(parentTask);

            Loader.HoldLoads = true;

            var subscreenTask = Service.ShowSubscreenAsync("Parent", "Sub");

            var unloadTask = Service.UnloadScreenAsync("Parent");
            yield return TaskTestUtility.AwaitSuccess(unloadTask);

            Loader.CompleteHeldLoads();
            yield return TaskTestUtility.AwaitSuccess(subscreenTask);

            Assert.IsNotNull(subscreenTask.Result);
            Assert.IsFalse(subscreenTask.Result.IsVisible);
            Assert.AreEqual(1, Loader.ReleaseCount);
            Assert.AreEqual(1, Loader.LiveInstances.Count);

            var results = new List<ScreenData>();
            Service.GetData(results);

            Assert.IsNull(results.Find(data => data.Key == "Sub").ParentKey);

            var hideSubscreenTask = Service.HideSubscreenAsync("Parent");
            yield return TaskTestUtility.AwaitSuccess(hideSubscreenTask);

            Assert.IsFalse(subscreenTask.Result.IsVisible);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator ShowSubscreen_ParentHiddenWhilePreviousSubscreenHides_ReturnsTheLoadedSubscreenQuietly()
        {
            AddParent("Parent");
            AddScreen("SubA");
            AddScreen("SubB");

            var parentTask = Service.ShowScreenAsync("Parent");
            yield return TaskTestUtility.AwaitSuccess(parentTask);

            var firstTask = Service.ShowSubscreenAsync("Parent", "SubA");
            yield return TaskTestUtility.AwaitSuccess(firstTask);

            Task parentHideTask = null;
            firstTask.Result.AfterScreenHide += _ => parentHideTask = Service.HideScreenAsync("Parent",
                ScreenHideBehaviour.Deactivate, TransitionStyle.Instant);

            var secondTask = Service.ShowSubscreenAsync("Parent", "SubB");
            yield return TaskTestUtility.AwaitSuccess(secondTask);

            Assert.IsNotNull(parentHideTask);
            yield return TaskTestUtility.AwaitSuccess(parentHideTask);

            Assert.IsNotNull(secondTask.Result);
            Assert.IsFalse(secondTask.Result.IsVisible);
            Assert.IsFalse(firstTask.Result.IsVisible);
            Assert.IsFalse(parentTask.Result.IsVisible);
            AssertNoSubscreenTracked();

            var hideSubscreenTask = Service.HideSubscreenAsync("Parent");
            yield return TaskTestUtility.AwaitSuccess(hideSubscreenTask);

            Assert.IsFalse(secondTask.Result.IsVisible);
            Assert.AreEqual(0, Loader.ReleaseCount);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator ShowSubscreen_ParentUnloadedWhilePreviousSubscreenHides_ReturnsTheLoadedSubscreenQuietly()
        {
            AddParent("Parent");
            AddScreen("SubA");
            AddScreen("SubB");

            var parentTask = Service.ShowScreenAsync("Parent");
            yield return TaskTestUtility.AwaitSuccess(parentTask);

            var firstTask = Service.ShowSubscreenAsync("Parent", "SubA");
            yield return TaskTestUtility.AwaitSuccess(firstTask);

            Task parentUnloadTask = null;
            firstTask.Result.AfterScreenHide += _ => parentUnloadTask = Service.UnloadScreenAsync("Parent");

            var secondTask = Service.ShowSubscreenAsync("Parent", "SubB");
            yield return TaskTestUtility.AwaitSuccess(secondTask);

            Assert.IsNotNull(parentUnloadTask);
            yield return TaskTestUtility.AwaitSuccess(parentUnloadTask);

            Assert.IsNotNull(secondTask.Result);
            Assert.IsFalse(secondTask.Result.IsVisible);
            Assert.IsFalse(firstTask.Result.IsVisible);
            AssertNoSubscreenTracked();

            var hideSubscreenTask = Service.HideSubscreenAsync("Parent");
            yield return TaskTestUtility.AwaitSuccess(hideSubscreenTask);

            Assert.IsFalse(secondTask.Result.IsVisible);
            LogAssert.NoUnexpectedReceived();
        }

        private void AssertNoSubscreenTracked()
        {
            var results = new List<ScreenData>();
            Service.GetData(results);

            foreach (var data in results)
            {
                Assert.IsNull(data.ParentKey, $"'{data.Key}' is still tracked under '{data.ParentKey}'.");
            }
        }

        [UnityTest]
        public IEnumerator Show_ExternallyDestroyedInstance_IsReloadedOnTheNextShow()
        {
            AddScreen("A");

            var firstTask = Service.ShowScreenAsync("A");
            yield return TaskTestUtility.AwaitSuccess(firstTask);

            var firstScreen = firstTask.Result;
            Object.Destroy(GameObjectOf(firstScreen));
            yield return null;

            var secondTask = Service.ShowScreenAsync("A");
            yield return TaskTestUtility.AwaitSuccess(secondTask);

            Assert.AreNotSame(firstScreen, secondTask.Result);
            Assert.IsTrue(secondTask.Result.IsVisible);
            Assert.AreEqual(2, Loader.InstantiateCount);
            Assert.AreEqual(1, Loader.ReleaseCount);
            Assert.AreEqual(1, Loader.LiveInstances.Count);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator Show_ScreenOnAChildOfThePrefabRoot_BecomesActiveInTheHierarchy()
        {
            var template = AddTemplateWithoutScreen("Nested");

            var child = new GameObject("Child", typeof(RectTransform));
            child.transform.SetParent(template.transform, false);
            child.AddComponent<TestScreen>();

            var showTask = Service.ShowScreenAsync("Nested");
            yield return TaskTestUtility.AwaitSuccess(showTask);

            var screenObject = GameObjectOf(showTask.Result);
            var instanceRoot = screenObject.transform.parent;

            Assert.IsTrue(screenObject.activeInHierarchy);
            Assert.AreEqual(ScreenRoot, instanceRoot.parent);

            var hideTask = Service.HideScreenAsync("Nested");
            yield return TaskTestUtility.AwaitSuccess(hideTask);

            Assert.IsFalse(screenObject.activeInHierarchy);
            Assert.IsFalse(instanceRoot.gameObject.activeSelf);
            Assert.AreEqual(InactiveRoot, instanceRoot.parent);
        }

        [UnityTest]
        public IEnumerator Awake_SecondService_LogsErrorAndLeavesTheFirstRegistered()
        {
            var registry = Track(ScriptableObject.CreateInstance<ScreenRegistry>());
            var secondObject = Track(new GameObject("SecondUIService"));
            secondObject.SetActive(false);

            var secondService = secondObject.AddComponent<UIService>();
            secondService.Configure(ScreenRoot.GetComponentInParent<Canvas>(), ScreenRoot, InactiveRoot, registry);

            LogAssert.Expect(LogType.Error, new Regex("another UIService is registered"));

            secondObject.SetActive(true);
            yield return null;

            Object.Destroy(secondObject);
            yield return null;

            Assert.IsTrue(ServiceLocator.TryGet<IUIService>(out var registeredService));
            Assert.AreSame(ServiceComponent, registeredService);
        }

        [UnityTest]
        public IEnumerator NoInactiveRoot_LoadsShowsAndHidesTheScreen()
        {
            ServiceComponent.Configure(ScreenRoot.GetComponentInParent<Canvas>(), ScreenRoot, null, Registry);

            AddScreen("A");

            var loadTask = Service.LoadScreenAsync("A");
            yield return TaskTestUtility.AwaitSuccess(loadTask);

            var screenObject = GameObjectOf(loadTask.Result);

            Assert.AreEqual(ScreenRoot, screenObject.transform.parent);
            Assert.IsFalse(screenObject.activeSelf);

            var showTask = Service.ShowScreenAsync("A");
            yield return TaskTestUtility.AwaitSuccess(showTask);

            Assert.IsTrue(showTask.Result.IsVisible);
            Assert.IsTrue(screenObject.activeSelf);

            var hideTask = Service.HideScreenAsync("A");
            yield return TaskTestUtility.AwaitSuccess(hideTask);

            Assert.IsFalse(showTask.Result.IsVisible);
            Assert.IsFalse(screenObject.activeSelf);
            Assert.AreEqual(ScreenRoot, screenObject.transform.parent);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator AfterScreenHide_HandlerShowingAnotherScreen_WorksWhileTheHideFinishes()
        {
            AddScreen("A");
            AddScreen("B");

            var firstTask = Service.ShowScreenAsync("A");
            yield return TaskTestUtility.AwaitSuccess(firstTask);

            System.Threading.Tasks.Task<IUIScreen> secondTask = null;
            firstTask.Result.AfterScreenHide += _ => secondTask = Service.ShowScreenAsync("B");

            var hideTask = Service.HideScreenAsync("A");
            yield return TaskTestUtility.AwaitSuccess(hideTask);

            Assert.IsNotNull(secondTask);
            yield return TaskTestUtility.AwaitSuccess(secondTask);

            Assert.IsFalse(firstTask.Result.IsVisible);
            Assert.AreEqual(InactiveRoot, GameObjectOf(firstTask.Result).transform.parent);
            Assert.IsTrue(secondTask.Result.IsVisible);
            Assert.AreEqual(ScreenRoot, GameObjectOf(secondTask.Result).transform.parent);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator Unload_DuringAnAnimatedHide_EndsTheHideAndReleasesTheInstanceOnce()
        {
            AddScreen("A");

            var showTask = Service.ShowScreenAsync<TestScreen>("A");
            yield return TaskTestUtility.AwaitSuccess(showTask);

            var screen = showTask.Result;
            var calls = screen.Calls;
            screen.HoldHide = true;

            var hideTask = Service.HideScreenAsync("A");
            yield return null;

            var unloadTask = Service.UnloadScreenAsync("A");
            yield return TaskTestUtility.AwaitSuccess(unloadTask);
            yield return TaskTestUtility.AwaitSuccess(hideTask);

            CollectionAssert.Contains(calls, "OnAfterHide");
            Assert.AreEqual(1, Loader.ReleaseCount);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator Hide_BeforeAShowFinishesLoading_LeavesTheScreenLoadedAndHidden()
        {
            AddScreen("A");
            Loader.HoldLoads = true;

            var showTask = Service.ShowScreenAsync<TestScreen>("A");

            var hideTask = Service.HideScreenAsync("A");
            yield return TaskTestUtility.AwaitSuccess(hideTask);

            Loader.CompleteHeldLoads();
            yield return TaskTestUtility.AwaitSuccess(showTask);

            Assert.IsNotNull(showTask.Result);
            Assert.IsFalse(showTask.Result.IsVisible);
            Assert.IsEmpty(showTask.Result.Calls);
            Assert.AreEqual(0, Loader.ReleaseCount);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator Hide_BeforeASubscreenShowFinishesLoading_LeavesTheSubscreenLoadedAndHidden()
        {
            AddParent("Parent");
            AddScreen("Sub");

            var parentTask = Service.ShowScreenAsync("Parent");
            yield return TaskTestUtility.AwaitSuccess(parentTask);

            Loader.HoldLoads = true;

            var showTask = Service.ShowSubscreenAsync("Parent", "Sub");

            var hideTask = Service.HideScreenAsync("Sub");
            yield return TaskTestUtility.AwaitSuccess(hideTask);

            Loader.CompleteHeldLoads();
            yield return TaskTestUtility.AwaitSuccess(showTask);

            Assert.IsNotNull(showTask.Result);
            Assert.IsFalse(showTask.Result.IsVisible);
            Assert.IsTrue(parentTask.Result.IsVisible);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator HideSubscreen_BeforeASubscreenShowFinishesLoading_LeavesTheSubscreenHidden()
        {
            AddParent("Parent");
            AddScreen("Sub");

            var parentTask = Service.ShowScreenAsync("Parent");
            yield return TaskTestUtility.AwaitSuccess(parentTask);

            Loader.HoldLoads = true;

            var showTask = Service.ShowSubscreenAsync("Parent", "Sub");

            var hideTask = Service.HideSubscreenAsync("Parent");
            yield return TaskTestUtility.AwaitSuccess(hideTask);

            Loader.CompleteHeldLoads();
            yield return TaskTestUtility.AwaitSuccess(showTask);

            Assert.IsNotNull(showTask.Result);
            Assert.IsFalse(showTask.Result.IsVisible);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator Hide_UnloadWhileADeactivateHideIsInFlight_UnloadsTheScreen()
        {
            AddScreen("A");

            var showTask = Service.ShowScreenAsync<TestScreen>("A");
            yield return TaskTestUtility.AwaitSuccess(showTask);

            var screen = showTask.Result;
            screen.HoldHide = true;

            var deactivateTask = Service.HideScreenAsync("A", ScreenHideBehaviour.Deactivate);
            yield return null;

            var unloadTask = Service.HideScreenAsync("A", ScreenHideBehaviour.Unload);
            yield return TaskTestUtility.AwaitSuccess(unloadTask);

            Assert.AreEqual(0, Loader.ReleaseCount);

            screen.ReleaseHide();
            yield return TaskTestUtility.AwaitSuccess(deactivateTask);

            Assert.AreEqual(1, Loader.ReleaseCount);

            var showAgainTask = Service.ShowScreenAsync("A");
            yield return TaskTestUtility.AwaitSuccess(showAgainTask);

            Assert.AreEqual(2, Loader.InstantiateCount);
        }

        [UnityTest]
        public IEnumerator ShowSubscreen_ParentInsideTheSubscreen_LogsErrorAndKeepsTheTracking()
        {
            AddParent("A");
            AddParent("B");

            var firstTask = Service.ShowScreenAsync("A");
            yield return TaskTestUtility.AwaitSuccess(firstTask);

            var secondTask = Service.ShowSubscreenAsync("A", "B");
            yield return TaskTestUtility.AwaitSuccess(secondTask);

            LogAssert.Expect(LogType.Error, new Regex("Cannot show subscreen 'A': screen 'B' is inside it"));

            var cycleTask = Service.ShowSubscreenAsync("B", "A");
            yield return TaskTestUtility.AwaitSuccess(cycleTask);

            Assert.IsNull(cycleTask.Result);
            Assert.IsTrue(secondTask.Result.IsVisible);

            var hideTask = Service.HideSubscreenAsync("A");
            yield return TaskTestUtility.AwaitSuccess(hideTask);

            Assert.IsFalse(secondTask.Result.IsVisible);
        }

        [UnityTest]
        public IEnumerator Unload_ParentWithADeactivatedSubscreenAndNoInactiveRoot_ReleasesBoth()
        {
            ServiceComponent.Configure(ScreenRoot.GetComponentInParent<Canvas>(), ScreenRoot, null, Registry);

            AddParent("Parent");
            AddScreen("Sub");

            var parentTask = Service.ShowScreenAsync("Parent");
            yield return TaskTestUtility.AwaitSuccess(parentTask);

            var subscreenTask = Service.ShowSubscreenAsync("Parent", "Sub");
            yield return TaskTestUtility.AwaitSuccess(subscreenTask);

            var hideSubscreenTask = Service.HideSubscreenAsync("Parent");
            yield return TaskTestUtility.AwaitSuccess(hideSubscreenTask);

            var unloadTask = Service.UnloadScreenAsync("Parent");
            yield return TaskTestUtility.AwaitSuccess(unloadTask);

            Assert.AreEqual(2, Loader.ReleaseCount);
            Assert.AreEqual(0, Loader.LiveInstances.Count);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator ShowSubscreen_ReentrantShowDuringThePreviousHide_LeavesOneVisibleTrackedSubscreen()
        {
            AddParent("Parent");
            AddScreen("SubA");
            AddScreen("SubB");
            AddScreen("SubC");

            var parentTask = Service.ShowScreenAsync("Parent");
            yield return TaskTestUtility.AwaitSuccess(parentTask);

            var firstTask = Service.ShowSubscreenAsync("Parent", "SubA");
            yield return TaskTestUtility.AwaitSuccess(firstTask);

            System.Threading.Tasks.Task<IUIScreen> thirdTask = null;
            firstTask.Result.AfterScreenHide += _ => thirdTask = Service.ShowSubscreenAsync("Parent", "SubC");

            var secondTask = Service.ShowSubscreenAsync("Parent", "SubB");
            yield return TaskTestUtility.AwaitSuccess(secondTask);

            Assert.IsNotNull(thirdTask);
            yield return TaskTestUtility.AwaitSuccess(thirdTask);

            Assert.IsFalse(firstTask.Result.IsVisible);
            Assert.IsFalse(thirdTask.Result.IsVisible);
            Assert.IsTrue(secondTask.Result.IsVisible);

            var hideTask = Service.HideSubscreenAsync("Parent");
            yield return TaskTestUtility.AwaitSuccess(hideTask);

            Assert.IsFalse(secondTask.Result.IsVisible);
            LogAssert.NoUnexpectedReceived();
        }
    }
}
