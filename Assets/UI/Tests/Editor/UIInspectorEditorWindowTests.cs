using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace AngryKoala.UI.Tests
{
    public sealed class UIInspectorEditorWindowTests
    {
        private const string _menuPath = "Angry Koala/UI/UI Inspector";

        [Test]
        public void OpenWindow_HasTheMenuItem()
        {
            var method = typeof(UIInspectorEditorWindow).GetMethod("OpenWindow",
                BindingFlags.Static | BindingFlags.NonPublic);

            Assert.That(method, Is.Not.Null);

            var attribute = method.GetCustomAttribute<MenuItem>();

            Assert.That(attribute, Is.Not.Null);
            Assert.That(attribute.menuItem, Is.EqualTo(_menuPath));
        }

        [Test]
        public void BuildUnloadedRegistrations_SkipsBlankKeysAndListsDuplicatesOnce()
        {
            var registrations = new List<ScreenRegistration>
            {
                new() { Key = "A", Address = "a1" },
                new() { Key = "", Address = "blank" },
                new() { Key = "  ", Address = "white" },
                new() { Key = null, Address = "null" },
                new() { Key = "A", Address = "a2" },
                new() { Key = "B", Address = "b" }
            };

            var results = new List<ScreenRegistration>();
            UIInspectorEditorWindow.BuildUnloadedRegistrations(new List<ScreenData>(), registrations, results);

            Assert.That(results.Count, Is.EqualTo(2));
            Assert.That(results[0].Key, Is.EqualTo("A"));
            Assert.That(results[0].Address, Is.EqualTo("a1"));
            Assert.That(results[1].Key, Is.EqualTo("B"));
        }

        [Test]
        public void BuildUnloadedRegistrations_LeavesOutLoadedAndLoadingKeys()
        {
            var screens = new List<ScreenData>
            {
                new("A", "a", null, false, false, null),
                new("B", "b", null, true, false, null)
            };

            var registrations = new List<ScreenRegistration>
            {
                new() { Key = "A", Address = "a" },
                new() { Key = "B", Address = "b" },
                new() { Key = "C", Address = "c" }
            };

            var results = new List<ScreenRegistration>();
            UIInspectorEditorWindow.BuildUnloadedRegistrations(screens, registrations, results);

            Assert.That(results.Count, Is.EqualTo(1));
            Assert.That(results[0].Key, Is.EqualTo("C"));
        }

        [Test]
        public void BuildUnloadedRegistrations_NullRegistrations_ClearsTheResults()
        {
            var results = new List<ScreenRegistration> { new() { Key = "Stale" } };

            UIInspectorEditorWindow.BuildUnloadedRegistrations(new List<ScreenData>(), null, results);

            Assert.That(results, Is.Empty);
        }

        [Test]
        public void CountScreens_CountsLoadedVisibleAndLoading()
        {
            var screens = new List<ScreenData>
            {
                new("A", "a", null, false, true, null),
                new("B", "b", null, false, false, null),
                new("C", "c", null, false, true, "A"),
                new("D", "d", null, true, false, null)
            };

            UIInspectorEditorWindow.CountScreens(screens, out var loaded, out var visible, out var loading);

            Assert.That(loaded, Is.EqualTo(3));
            Assert.That(visible, Is.EqualTo(2));
            Assert.That(loading, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator Window_OutsidePlayMode_OpensRepaintsAndClosesWithoutErrors()
        {
            Assume.That(EditorApplication.isPlaying, Is.False);

            var window = ScriptableObject.CreateInstance<UIInspectorEditorWindow>();

            try
            {
                window.Show();
                window.Repaint();

                yield return null;

                window.Repaint();

                yield return null;

            }
            finally
            {
                window.Close();
            }

            yield return null;

            LogAssert.NoUnexpectedReceived();
        }
    }
}
