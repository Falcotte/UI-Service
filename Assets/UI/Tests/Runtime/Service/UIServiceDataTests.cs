using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace AngryKoala.UI.Tests
{
    public sealed class UIServiceDataTests : UIServiceTestBase
    {
        [UnityTest]
        public IEnumerator GetData_NothingLoaded_IsEmpty()
        {
            AddScreen("Home");

            var results = new List<ScreenData>();
            Service.GetData(results);

            Assert.That(results, Is.Empty);

            yield return null;
        }

        [UnityTest]
        public IEnumerator GetData_LoadedHiddenScreen_ReportsItAsHidden()
        {
            AddScreen("Home");

            var task = Service.LoadScreenAsync("Home");
            yield return TaskTestUtility.AwaitSuccess(task);

            var results = new List<ScreenData>();
            Service.GetData(results);

            Assert.That(results.Count, Is.EqualTo(1));
            Assert.That(results[0].Key, Is.EqualTo("Home"));
            Assert.That(results[0].Address, Is.EqualTo(AddressOf("Home")));
            Assert.That(results[0].Screen, Is.SameAs(task.Result));
            Assert.That(results[0].IsLoading, Is.False);
            Assert.That(results[0].IsVisible, Is.False);
            Assert.That(results[0].ParentKey, Is.Null);
        }

        [UnityTest]
        public IEnumerator GetData_VisibleScreen_ReportsItAsVisible()
        {
            AddScreen("Home");

            var task = Service.ShowScreenAsync("Home", TransitionStyle.Instant);
            yield return TaskTestUtility.AwaitSuccess(task);

            var results = new List<ScreenData>();
            Service.GetData(results);

            Assert.That(results.Count, Is.EqualTo(1));
            Assert.That(results[0].IsVisible, Is.True);
            Assert.That(results[0].IsLoading, Is.False);
        }

        [UnityTest]
        public IEnumerator GetData_PendingLoad_ReportsItAsLoadingThenAsLoaded()
        {
            AddScreen("Home");
            Loader.HoldLoads = true;

            var task = Service.LoadScreenAsync("Home");
            yield return null;

            var results = new List<ScreenData>();
            Service.GetData(results);

            Assert.That(results.Count, Is.EqualTo(1));
            Assert.That(results[0].Key, Is.EqualTo("Home"));
            Assert.That(results[0].Address, Is.EqualTo(AddressOf("Home")));
            Assert.That(results[0].IsLoading, Is.True);
            Assert.That(results[0].IsVisible, Is.False);
            Assert.That(results[0].Screen, Is.Null);

            Loader.CompleteHeldLoads();
            yield return TaskTestUtility.AwaitSuccess(task);

            Service.GetData(results);

            Assert.That(results.Count, Is.EqualTo(1));
            Assert.That(results[0].IsLoading, Is.False);
            Assert.That(results[0].Screen, Is.SameAs(task.Result));
        }

        [UnityTest]
        public IEnumerator GetData_Subscreen_ReportsParentKeyAndLosesItWhenHidden()
        {
            AddParent("Parent");
            AddScreen("Sub");

            var parentTask = Service.ShowScreenAsync("Parent", TransitionStyle.Instant);
            yield return TaskTestUtility.AwaitSuccess(parentTask);

            var subscreenTask = Service.ShowSubscreenAsync("Parent", "Sub", TransitionStyle.Instant);
            yield return TaskTestUtility.AwaitSuccess(subscreenTask);

            var results = new List<ScreenData>();
            Service.GetData(results);

            Assert.That(results.Count, Is.EqualTo(2));
            Assert.That(results[0].Key, Is.EqualTo("Parent"));
            Assert.That(results[0].ParentKey, Is.Null);
            Assert.That(results[1].Key, Is.EqualTo("Sub"));
            Assert.That(results[1].ParentKey, Is.EqualTo("Parent"));
            Assert.That(results[1].IsVisible, Is.True);

            var hideTask = Service.HideSubscreenAsync("Parent", ScreenHideBehaviour.Deactivate,
                TransitionStyle.Instant);
            yield return TaskTestUtility.AwaitSuccess(hideTask);

            Service.GetData(results);

            Assert.That(results.Count, Is.EqualTo(2));
            Assert.That(results[1].Key, Is.EqualTo("Sub"));
            Assert.That(results[1].ParentKey, Is.Null);
            Assert.That(results[1].IsVisible, Is.False);
        }

        [UnityTest]
        public IEnumerator GetData_UnloadedScreen_Disappears()
        {
            AddScreen("Home");
            AddScreen("Settings");

            yield return TaskTestUtility.AwaitSuccess(Service.LoadScreenAsync("Home"));
            yield return TaskTestUtility.AwaitSuccess(Service.LoadScreenAsync("Settings"));

            yield return TaskTestUtility.AwaitSuccess(Service.UnloadScreenAsync("Home"));

            var results = new List<ScreenData>();
            Service.GetData(results);

            Assert.That(results.Count, Is.EqualTo(1));
            Assert.That(results[0].Key, Is.EqualTo("Settings"));
        }

        [UnityTest]
        public IEnumerator GetData_ScreenDestroyedFromOutside_IsSkippedWithoutThrowing()
        {
            AddScreen("Home");
            AddScreen("Settings");

            var task = Service.LoadScreenAsync("Home");
            yield return TaskTestUtility.AwaitSuccess(task);
            yield return TaskTestUtility.AwaitSuccess(Service.LoadScreenAsync("Settings"));

            Object.DestroyImmediate(GameObjectOf(task.Result));

            var releaseCount = Loader.ReleaseCount;
            var results = new List<ScreenData>();

            Assert.DoesNotThrow(() => Service.GetData(results));
            Assert.That(results.Count, Is.EqualTo(1));
            Assert.That(results[0].Key, Is.EqualTo("Settings"));
            Assert.That(Loader.ReleaseCount, Is.EqualTo(releaseCount));
        }

        [UnityTest]
        public IEnumerator GetData_ParentUnloaded_SubscreenRowAndParentKeyAreGone()
        {
            AddParent("Parent");
            AddScreen("Sub");

            yield return TaskTestUtility.AwaitSuccess(Service.ShowScreenAsync("Parent", TransitionStyle.Instant));
            yield return TaskTestUtility.AwaitSuccess(
                Service.ShowSubscreenAsync("Parent", "Sub", TransitionStyle.Instant));

            yield return TaskTestUtility.AwaitSuccess(Service.UnloadScreenAsync("Parent"));

            var results = new List<ScreenData>();
            Service.GetData(results);

            Assert.That(results, Is.Empty);
        }

        [UnityTest]
        public IEnumerator GetData_LoadedAndPendingScreens_AreSortedByKey()
        {
            AddScreen("Charlie");
            AddScreen("alpha");
            AddScreen("Bravo");
            AddScreen("Delta");

            yield return TaskTestUtility.AwaitSuccess(Service.LoadScreenAsync("Charlie"));
            yield return TaskTestUtility.AwaitSuccess(Service.LoadScreenAsync("alpha"));

            Loader.HoldLoads = true;
            var bravoTask = Service.LoadScreenAsync("Bravo");
            var deltaTask = Service.LoadScreenAsync("Delta");
            yield return null;

            var results = new List<ScreenData>();
            Service.GetData(results);

            var keys = new List<string>();

            foreach (var data in results)
            {
                keys.Add(data.Key);
            }

            Assert.That(keys, Is.EqualTo(new[] { "Bravo", "Charlie", "Delta", "alpha" }));

            Loader.CompleteHeldLoads();
            yield return TaskTestUtility.AwaitSuccess(bravoTask);
            yield return TaskTestUtility.AwaitSuccess(deltaTask);
        }

        [UnityTest]
        public IEnumerator GetData_NullList_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => Service.GetData(null));

            yield return null;
        }

        [UnityTest]
        public IEnumerator GetData_ClearsTheListFirst()
        {
            AddScreen("Home");

            yield return TaskTestUtility.AwaitSuccess(Service.LoadScreenAsync("Home"));

            var results = new List<ScreenData>
            {
                new("Stale", "stale", null, false, false, null),
                new("Stale2", "stale2", null, true, false, null)
            };

            Service.GetData(results);

            Assert.That(results.Count, Is.EqualTo(1));
            Assert.That(results[0].Key, Is.EqualTo("Home"));
        }
    }
}
