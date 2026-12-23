using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

namespace AngryKoala.UI.Tests
{
    public sealed class UIElementContextMenuTests
    {
        private readonly List<GameObject> _roots = new();

        private Scene _scene;
        private Object _originalSelection;
        private EventSystem _originalEventSystem;
        private int _undoGroup;

        // The Edit Mode test run happens in an untitled scene of its own. Should a saved scene be the active one
        // instead, the tests are skipped rather than creating objects in it. Every test passes a parent of its own:
        // creating a button with no parent is not tested, because it would pick a canvas from any loaded scene.
        //
        // The menu registers what it does with Undo, and the test runner reverts the undo history when the run ends.
        // Objects destroyed behind Undo's back would be brought back by that revert, in whichever scene is open by
        // then. So everything is created through Undo and removed by reverting it.
        [SetUp]
        public void SetUp()
        {
            _scene = SceneManager.GetActiveScene();
            _originalSelection = Selection.activeObject;
            _originalEventSystem = FindEventSystem();

            Undo.IncrementCurrentGroup();
            _undoGroup = Undo.GetCurrentGroup();

            if (!string.IsNullOrEmpty(_scene.path))
            {
                Assert.Ignore($"The active scene is the saved scene '{_scene.path}'. The test does not touch it.");
            }
        }

        [TearDown]
        public void TearDown()
        {
            Undo.RevertAllDownToGroup(_undoGroup);

            foreach (GameObject root in _roots)
            {
                if (root != null)
                {
                    Object.DestroyImmediate(root);
                }
            }

            _roots.Clear();

            EventSystem eventSystem = FindEventSystem();
            if (eventSystem != null && eventSystem != _originalEventSystem)
            {
                Object.DestroyImmediate(eventSystem.gameObject);
            }

            Selection.activeObject = _originalSelection;
        }

        [Test]
        public void CreateButton_UnderACanvasChild_ParentsTheButtonThere()
        {
            GameObject canvas = CreateRoot("Canvas", typeof(Canvas));
            var parent = new GameObject("Parent", typeof(RectTransform));
            Undo.RegisterCreatedObjectUndo(parent, "Create test parent");
            parent.transform.SetParent(canvas.transform, false);
            parent.layer = LayerMask.NameToLayer("UI");

            GameObject button = UIElementContextMenu.CreateButton(parent);

            Assert.IsNotNull(button);
            Assert.IsNotNull(button.GetComponent<UIButton>());
            Assert.AreSame(parent.transform, button.transform.parent);
            Assert.IsTrue(PrefabUtility.IsPartOfPrefabInstance(button));
            Assert.AreEqual(parent.layer, button.layer);
            Assert.AreEqual(1, canvas.GetComponentsInChildren<Canvas>(true).Length);
        }

        [Test]
        public void CreateButton_UnderAParentWithoutACanvas_CreatesACanvasBetween()
        {
            GameObject parent = CreateRoot("Parent");

            GameObject button = UIElementContextMenu.CreateButton(parent);

            Assert.IsNotNull(button);

            Transform canvasTransform = button.transform.parent;

            Assert.IsNotNull(canvasTransform.GetComponent<Canvas>());
            Assert.AreSame(parent.transform, canvasTransform.parent);
            Assert.AreEqual(_scene, button.scene);
        }

        [Test]
        public void CreateButton_CreatesACanvasWithNoEventSystemAround_AddsOneWithAnInputModule()
        {
            if (_originalEventSystem != null)
            {
                Assert.Ignore("An event system already exists, so the menu creates none.");
            }

            GameObject parent = CreateRoot("Parent");

            UIElementContextMenu.CreateButton(parent);

            EventSystem eventSystem = FindEventSystem();

            Assert.IsNotNull(eventSystem);
            Assert.IsNotNull(eventSystem.GetComponent<BaseInputModule>());
        }

        [Test]
        public void CreateButton_TwiceUnderTheSameParent_GivesUniqueNames()
        {
            GameObject canvas = CreateRoot("Canvas", typeof(Canvas));

            GameObject firstButton = UIElementContextMenu.CreateButton(canvas);
            GameObject secondButton = UIElementContextMenu.CreateButton(canvas);

            Assert.AreEqual("Button", firstButton.name);
            Assert.AreNotEqual(firstButton.name, secondButton.name);
            Assert.AreSame(canvas.transform, secondButton.transform.parent);
        }

        [Test]
        public void CreateButton_UndoneAfterwards_LeavesNothingBehind()
        {
            GameObject parent = CreateRoot("Parent");

            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();

            UIElementContextMenu.CreateButton(parent);

            Assert.AreEqual(1, parent.transform.childCount);

            Undo.RevertAllDownToGroup(group);

            Assert.AreEqual(0, parent.transform.childCount);
            Assert.AreSame(_originalEventSystem, FindEventSystem());
        }

        private static EventSystem FindEventSystem()
        {
            return StageUtility.GetCurrentStageHandle().FindComponentOfType<EventSystem>();
        }

        private GameObject CreateRoot(string rootName, params System.Type[] components)
        {
            var root = new GameObject(rootName, components);
            Undo.RegisterCreatedObjectUndo(root, "Create test root");
            _roots.Add(root);

            return root;
        }
    }
}
