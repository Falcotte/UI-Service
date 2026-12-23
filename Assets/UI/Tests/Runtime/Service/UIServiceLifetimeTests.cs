using System;
using System.Collections;
using AngryKoala.Services;
using NUnit.Framework;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace AngryKoala.UI.Tests
{
    public sealed class UIServiceLifetimeTests : UIServiceTestBase
    {
        [UnityTest]
        public IEnumerator Awake_RegistersTheService()
        {
            var found = ServiceLocator.TryGet<IUIService>(out var registeredService);

            Assert.IsTrue(found);
            Assert.AreSame(ServiceComponent, registeredService);

            yield return null;
        }

        [UnityTest]
        public IEnumerator Destroy_DeregistersTheService()
        {
            // The locator drops a destroyed service at the next lookup, so only the event shows who deregistered it.
            var deregisteredOnDestroy = false;

            void OnServiceDeregistered(Type type, IService service)
            {
                deregisteredOnDestroy |= type == typeof(IUIService);
            }

            ServiceLocator.OnServiceDeregistered += OnServiceDeregistered;

            Object.Destroy(ServiceComponent.gameObject);
            yield return null;

            ServiceLocator.OnServiceDeregistered -= OnServiceDeregistered;

            Assert.IsTrue(deregisteredOnDestroy);
            Assert.IsFalse(ServiceLocator.IsRegistered<IUIService>());
        }

        [UnityTest]
        public IEnumerator Destroy_ReleasesTheLoadedScreens()
        {
            AddScreen("A");
            AddScreen("B");

            var firstTask = Service.LoadScreenAsync("A");
            yield return TaskTestUtility.AwaitSuccess(firstTask);

            var secondTask = Service.ShowScreenAsync("B");
            yield return TaskTestUtility.AwaitSuccess(secondTask);

            Object.Destroy(ServiceComponent.gameObject);
            yield return null;

            Assert.AreEqual(2, Loader.ReleaseCount);
        }

        [UnityTest]
        public IEnumerator Destroy_DuringALoad_ReleasesTheInstanceWhenItArrives()
        {
            AddScreen("A");
            Loader.HoldLoads = true;

            var task = Service.ShowScreenAsync("A");

            Object.Destroy(ServiceComponent.gameObject);
            yield return null;

            Loader.CompleteHeldLoads();
            yield return TaskTestUtility.Await(task);
            yield return null;

            LogAssert.NoUnexpectedReceived();
            Assert.AreEqual(1, Loader.ReleaseCount);
            Assert.AreEqual(0, Loader.LiveInstances.Count);
            Assert.AreEqual(0, ScreenRoot.childCount);
            Assert.AreEqual(0, InactiveRoot.childCount);
        }
    }
}
