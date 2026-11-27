using System.Collections;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace AngryKoala.UI.Tests
{
    public sealed class UIServiceSubscreenTests : UIServiceTestBase
    {
        [UnityTest]
        public IEnumerator ShowSubscreen_ParentNotLoaded_LogsErrorAndReturnsNull()
        {
            AddParent("Parent");
            AddScreen("Sub");

            LogAssert.Expect(LogType.Error,
                new Regex("Cannot show subscreen 'Sub': screen 'Parent' is not loaded"));

            var task = Service.ShowSubscreenAsync("Parent", "Sub");
            yield return TaskTestUtility.AwaitSuccess(task);

            Assert.IsNull(task.Result);
        }

        [UnityTest]
        public IEnumerator ShowSubscreen_ParentNotVisible_LogsErrorAndReturnsNull()
        {
            AddParent("Parent");
            AddScreen("Sub");

            var loadTask = Service.LoadScreenAsync("Parent");
            yield return TaskTestUtility.AwaitSuccess(loadTask);

            LogAssert.Expect(LogType.Error, new Regex("screen 'Parent' is not visible"));

            var task = Service.ShowSubscreenAsync("Parent", "Sub");
            yield return TaskTestUtility.AwaitSuccess(task);

            Assert.IsNull(task.Result);
        }

        [UnityTest]
        public IEnumerator ShowSubscreen_ParentWithoutSubscreenRoot_LogsErrorAndReturnsNull()
        {
            AddScreen("Parent");
            AddScreen("Sub");

            var parentTask = Service.ShowScreenAsync("Parent");
            yield return TaskTestUtility.AwaitSuccess(parentTask);

            LogAssert.Expect(LogType.Error, new Regex("has no Subscreen Root"));

            var task = Service.ShowSubscreenAsync("Parent", "Sub");
            yield return TaskTestUtility.AwaitSuccess(task);

            Assert.IsNull(task.Result);
        }

        [UnityTest]
        public IEnumerator ShowSubscreen_VisibleParent_ShowsTheSubscreenUnderItsSubscreenRoot()
        {
            AddParent("Parent");
            AddScreen("Sub");

            var parentTask = Service.ShowScreenAsync<TestScreen>("Parent");
            yield return TaskTestUtility.AwaitSuccess(parentTask);

            var task = Service.ShowSubscreenAsync("Parent", "Sub");
            yield return TaskTestUtility.AwaitSuccess(task);

            var subscreen = task.Result;

            Assert.IsNotNull(subscreen);
            Assert.IsTrue(subscreen.IsVisible);
            Assert.AreEqual(parentTask.Result.SubscreenRoot, subscreen.GetGameObject().transform.parent);
        }

        [UnityTest]
        public IEnumerator ShowSubscreen_SecondSubscreenOnTheSameParent_HidesTheFirst()
        {
            AddParent("Parent");
            AddScreen("SubA");
            AddScreen("SubB");

            var parentTask = Service.ShowScreenAsync("Parent");
            yield return TaskTestUtility.AwaitSuccess(parentTask);

            var firstTask = Service.ShowSubscreenAsync("Parent", "SubA");
            yield return TaskTestUtility.AwaitSuccess(firstTask);

            var secondTask = Service.ShowSubscreenAsync("Parent", "SubB");
            yield return TaskTestUtility.AwaitSuccess(secondTask);

            Assert.IsFalse(firstTask.Result.IsVisible);
            Assert.AreEqual(InactiveRoot, firstTask.Result.GetGameObject().transform.parent);
            Assert.IsTrue(secondTask.Result.IsVisible);
        }

        [UnityTest]
        public IEnumerator HideSubscreen_ByParentKey_HidesTheActiveSubscreen()
        {
            AddParent("Parent");
            AddScreen("Sub");

            var parentTask = Service.ShowScreenAsync("Parent");
            yield return TaskTestUtility.AwaitSuccess(parentTask);

            var showTask = Service.ShowSubscreenAsync("Parent", "Sub");
            yield return TaskTestUtility.AwaitSuccess(showTask);

            var hideTask = Service.HideSubscreenAsync("Parent");
            yield return TaskTestUtility.AwaitSuccess(hideTask);

            Assert.IsFalse(showTask.Result.IsVisible);
            Assert.IsTrue(parentTask.Result.IsVisible);
        }

        [UnityTest]
        public IEnumerator HideSubscreen_ParentWithoutActiveSubscreen_DoesNothing()
        {
            AddParent("Parent");

            var parentTask = Service.ShowScreenAsync("Parent");
            yield return TaskTestUtility.AwaitSuccess(parentTask);

            var hideTask = Service.HideSubscreenAsync("Parent");
            yield return TaskTestUtility.AwaitSuccess(hideTask);

            Assert.IsTrue(parentTask.Result.IsVisible);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator HideScreen_ParentWithActiveSubscreen_HidesTheSubscreenToo()
        {
            AddParent("Parent");
            AddScreen("Sub");

            var parentTask = Service.ShowScreenAsync("Parent");
            yield return TaskTestUtility.AwaitSuccess(parentTask);

            var showTask = Service.ShowSubscreenAsync("Parent", "Sub");
            yield return TaskTestUtility.AwaitSuccess(showTask);

            var hideTask = Service.HideScreenAsync("Parent");
            yield return TaskTestUtility.AwaitSuccess(hideTask);

            var subscreen = showTask.Result;

            Assert.IsFalse(subscreen.IsVisible);
            Assert.AreEqual(InactiveRoot, subscreen.GetGameObject().transform.parent);
        }

        [UnityTest]
        public IEnumerator UnloadScreen_ParentWithActiveSubscreen_UnloadsTheSubscreenToo()
        {
            AddParent("Parent");
            AddScreen("Sub");

            var parentTask = Service.ShowScreenAsync("Parent");
            yield return TaskTestUtility.AwaitSuccess(parentTask);

            var showTask = Service.ShowSubscreenAsync("Parent", "Sub");
            yield return TaskTestUtility.AwaitSuccess(showTask);

            var unloadTask = Service.UnloadScreenAsync("Parent");
            yield return TaskTestUtility.AwaitSuccess(unloadTask);

            Assert.AreEqual(2, Loader.ReleaseCount);

            var parentAgainTask = Service.ShowScreenAsync("Parent");
            yield return TaskTestUtility.AwaitSuccess(parentAgainTask);

            var subscreenAgainTask = Service.ShowSubscreenAsync("Parent", "Sub");
            yield return TaskTestUtility.AwaitSuccess(subscreenAgainTask);

            Assert.IsNotNull(subscreenAgainTask.Result);
            Assert.AreEqual(4, Loader.InstantiateCount);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator HideScreen_OnTheSubscreenItself_ClearsTheParentTracking()
        {
            AddParent("Parent");
            AddScreen("Sub");

            var parentTask = Service.ShowScreenAsync("Parent");
            yield return TaskTestUtility.AwaitSuccess(parentTask);

            var showTask = Service.ShowSubscreenAsync("Parent", "Sub");
            yield return TaskTestUtility.AwaitSuccess(showTask);

            var subscreen = (TestScreen)showTask.Result;

            var hideTask = Service.HideScreenAsync("Sub");
            yield return TaskTestUtility.AwaitSuccess(hideTask);

            var callCount = subscreen.Calls.Count;

            var hideSubscreenTask = Service.HideSubscreenAsync("Parent");
            yield return TaskTestUtility.AwaitSuccess(hideSubscreenTask);

            Assert.AreEqual(callCount, subscreen.Calls.Count);

            var showAgainTask = Service.ShowSubscreenAsync("Parent", "Sub");
            yield return TaskTestUtility.AwaitSuccess(showAgainTask);

            Assert.AreSame(subscreen, showAgainTask.Result);
            Assert.IsTrue(showAgainTask.Result.IsVisible);
            Assert.IsTrue(parentTask.Result.IsVisible);
        }

        private TestScreen AddParent(string key)
        {
            var template = AddScreen(key);

            var subscreenRoot = new GameObject("SubscreenRoot", typeof(RectTransform));
            subscreenRoot.transform.SetParent(template.transform, false);

            template.SetSubscreenRoot((RectTransform)subscreenRoot.transform);

            return template;
        }
    }
}
