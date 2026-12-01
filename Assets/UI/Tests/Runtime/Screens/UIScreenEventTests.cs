using System;
using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace AngryKoala.UI.Tests
{
    public sealed class UIScreenEventTests
    {
        private readonly List<GameObject> _objects = new();

        [TearDown]
        public void TearDown()
        {
            foreach (var gameObject in _objects)
            {
                if (gameObject != null)
                {
                    UnityEngine.Object.DestroyImmediate(gameObject);
                }
            }

            _objects.Clear();
        }

        [UnityTest]
        public IEnumerator Events_ShowAndHide_AreRaisedInOrderWithTheScreen()
        {
            var screen = CreateScreen();

            var raisedEvents = new List<string>();
            var receivedScreens = new List<IUIScreen>();

            screen.BeforeScreenShow += receivedScreen => Record("BeforeScreenShow", receivedScreen);
            screen.AfterScreenShow += receivedScreen => Record("AfterScreenShow", receivedScreen);
            screen.BeforeScreenHide += receivedScreen => Record("BeforeScreenHide", receivedScreen);
            screen.AfterScreenHide += receivedScreen => Record("AfterScreenHide", receivedScreen);

            yield return TaskTestUtility.AwaitSuccess(screen.ShowAsync());
            yield return TaskTestUtility.AwaitSuccess(screen.HideAsync());

            CollectionAssert.AreEqual(
                new[] { "BeforeScreenShow", "AfterScreenShow", "BeforeScreenHide", "AfterScreenHide" },
                raisedEvents);

            foreach (var receivedScreen in receivedScreens)
            {
                Assert.AreSame(screen, receivedScreen);
            }

            void Record(string eventName, IUIScreen receivedScreen)
            {
                raisedEvents.Add(eventName);
                receivedScreens.Add(receivedScreen);
            }
        }

        [UnityTest]
        public IEnumerator Events_OneHandlerThrows_TheOtherHandlersStillRun()
        {
            var screen = CreateScreen();
            var secondHandlerRan = false;

            screen.AfterScreenShow += _ => throw new InvalidOperationException("Test handler failure");
            screen.AfterScreenShow += _ => secondHandlerRan = true;

            LogAssert.Expect(LogType.Exception, new Regex("InvalidOperationException"));

            yield return TaskTestUtility.AwaitSuccess(screen.ShowAsync());

            Assert.IsTrue(secondHandlerRan);
        }

        [UnityTest]
        public IEnumerator Events_HooksOverriddenWithoutCallingBase_AreStillRaised()
        {
            var screenObject = new GameObject("SilentScreen", typeof(RectTransform));
            screenObject.SetActive(false);
            _objects.Add(screenObject);

            var screen = screenObject.AddComponent<SilentOverrideTestScreen>();
            var raisedEvents = new List<string>();

            screen.BeforeScreenShow += _ => raisedEvents.Add("BeforeScreenShow");
            screen.AfterScreenShow += _ => raisedEvents.Add("AfterScreenShow");
            screen.BeforeScreenHide += _ => raisedEvents.Add("BeforeScreenHide");
            screen.AfterScreenHide += _ => raisedEvents.Add("AfterScreenHide");

            yield return TaskTestUtility.AwaitSuccess(screen.ShowAsync());
            yield return TaskTestUtility.AwaitSuccess(screen.HideAsync());

            CollectionAssert.AreEqual(
                new[] { "BeforeScreenShow", "AfterScreenShow", "BeforeScreenHide", "AfterScreenHide" },
                raisedEvents);
        }

        [UnityTest]
        public IEnumerator Initialize_NullOrWhitespaceKey_Throws()
        {
            var screen = CreateScreen();

            Assert.Throws<ArgumentException>(() => screen.Initialize(null));
            Assert.Throws<ArgumentException>(() => screen.Initialize(string.Empty));
            Assert.Throws<ArgumentException>(() => screen.Initialize("   "));

            yield return null;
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
