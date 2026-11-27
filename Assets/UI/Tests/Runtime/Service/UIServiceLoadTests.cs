using System;
using System.Collections;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace AngryKoala.UI.Tests
{
    public sealed class UIServiceLoadTests : UIServiceTestBase
    {
        [UnityTest]
        public IEnumerator Load_NullOrWhitespaceKey_Throws()
        {
            foreach (var key in new[] { null, string.Empty, "   " })
            {
                Task task;

                try
                {
                    task = Service.LoadScreenAsync(key);
                }
                catch (ArgumentException)
                {
                    continue;
                }

                yield return TaskTestUtility.Await(task);

                Assert.IsTrue(task.IsFaulted);
                Assert.IsInstanceOf<ArgumentException>(task.Exception.GetBaseException());
            }
        }

        [UnityTest]
        public IEnumerator Load_UnknownKey_LogsErrorAndReturnsNull()
        {
            LogAssert.Expect(LogType.Error, new Regex("No screen is registered under the key 'Missing'"));

            var task = Service.LoadScreenAsync("Missing");
            yield return TaskTestUtility.AwaitSuccess(task);

            Assert.IsNull(task.Result);
        }

        [UnityTest]
        public IEnumerator Load_FirstRequest_InstantiatesInactiveUnderTheInactiveRoot()
        {
            AddScreen("A");

            var task = Service.LoadScreenAsync("A");
            yield return TaskTestUtility.AwaitSuccess(task);

            var screen = task.Result;
            var instance = screen.GetGameObject();

            Assert.AreEqual(InactiveRoot, instance.transform.parent);
            Assert.IsFalse(instance.activeSelf);
            Assert.AreEqual(1, Loader.InstantiateCount);
            Assert.AreEqual("A", screen.ScreenKey);
            Assert.IsFalse(screen.IsVisible);
        }

        [UnityTest]
        public IEnumerator Load_SecondRequest_ReturnsTheSameScreenAndInstantiatesOnce()
        {
            AddScreen("A");

            var first = Service.LoadScreenAsync("A");
            yield return TaskTestUtility.AwaitSuccess(first);

            var second = Service.LoadScreenAsync("A");
            yield return TaskTestUtility.AwaitSuccess(second);

            Assert.AreSame(first.Result, second.Result);
            Assert.AreEqual(1, Loader.InstantiateCount);
        }

        [UnityTest]
        public IEnumerator Load_TwoCallsBeforeTheLoadCompletes_InstantiatesOnce()
        {
            AddScreen("A");
            Loader.HoldLoads = true;

            var first = Service.LoadScreenAsync("A");
            var second = Service.LoadScreenAsync("A");

            Loader.CompleteHeldLoads();

            yield return TaskTestUtility.AwaitSuccess(first);
            yield return TaskTestUtility.AwaitSuccess(second);

            Assert.IsNotNull(first.Result);
            Assert.AreSame(first.Result, second.Result);
            Assert.AreEqual(1, Loader.InstantiateCount);
        }

        [UnityTest]
        public IEnumerator Load_VisibleScreen_LeavesItVisible()
        {
            AddScreen("A");

            var showTask = Service.ShowScreenAsync("A");
            yield return TaskTestUtility.AwaitSuccess(showTask);

            var loadTask = Service.LoadScreenAsync("A");
            yield return TaskTestUtility.AwaitSuccess(loadTask);

            var screen = loadTask.Result;

            Assert.IsTrue(screen.IsVisible);
            Assert.IsTrue(screen.GetGameObject().activeSelf);
            Assert.AreEqual(ScreenRoot, screen.GetGameObject().transform.parent);
        }

        [UnityTest]
        public IEnumerator Load_LoaderFails_LogsErrorAndReturnsNull()
        {
            AddScreen("Broken");
            Loader.FailAddress(AddressOf("Broken"));

            LogAssert.Expect(LogType.Error, new Regex("Screen 'Broken' could not be loaded"));

            var task = Service.LoadScreenAsync("Broken");
            yield return TaskTestUtility.AwaitSuccess(task);

            Assert.IsNull(task.Result);
        }

        [UnityTest]
        public IEnumerator Load_PrefabWithoutScreenComponent_LogsErrorReleasesTheInstanceAndReturnsNull()
        {
            AddTemplateWithoutScreen("Plain");

            LogAssert.Expect(LogType.Error, new Regex("has no component that implements IUIScreen"));

            var task = Service.LoadScreenAsync("Plain");
            yield return TaskTestUtility.AwaitSuccess(task);

            Assert.IsNull(task.Result);
            Assert.AreEqual(1, Loader.ReleaseCount);
        }

        [UnityTest]
        public IEnumerator Load_WrongScreenType_LogsErrorAndReturnsNull()
        {
            AddScreen("A");

            LogAssert.Expect(LogType.Error, new Regex("is a TestScreen, not a OtherTestScreen"));

            var wrongTask = Service.LoadScreenAsync<OtherTestScreen>("A");
            yield return TaskTestUtility.AwaitSuccess(wrongTask);

            Assert.IsNull(wrongTask.Result);

            var rightTask = Service.LoadScreenAsync<TestScreen>("A");
            yield return TaskTestUtility.AwaitSuccess(rightTask);

            Assert.IsNotNull(rightTask.Result);
            Assert.AreEqual(1, Loader.InstantiateCount);
            Assert.AreEqual(0, Loader.ReleaseCount);
        }

        [UnityTest]
        public IEnumerator Get_NotLoaded_LoadsIt()
        {
            AddScreen("A");

            var task = Service.GetScreenAsync<TestScreen>("A");
            yield return TaskTestUtility.AwaitSuccess(task);

            Assert.IsNotNull(task.Result);
            Assert.AreEqual("A", task.Result.ScreenKey);
            Assert.AreEqual(1, Loader.InstantiateCount);
        }

        [UnityTest]
        public IEnumerator Get_Loaded_ReturnsItWithoutLoadingAgain()
        {
            AddScreen("A");

            var loadTask = Service.LoadScreenAsync<TestScreen>("A");
            yield return TaskTestUtility.AwaitSuccess(loadTask);

            var getTask = Service.GetScreenAsync<TestScreen>("A");
            yield return TaskTestUtility.AwaitSuccess(getTask);

            Assert.AreSame(loadTask.Result, getTask.Result);
            Assert.AreEqual(1, Loader.InstantiateCount);
        }
    }
}
