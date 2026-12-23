using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace AngryKoala.UI.Tests
{
    public sealed class UIElementContextMenuTests
    {
        private readonly List<GameObject> _roots = new();

        private Scene _scene;
        private Object _originalSelection;
        private EventSystem _originalEventSystem;
        private int _undoGroup;

        private const float _tolerance = 0.01f;

        // The transparent margin around the shape in Sprites/RoundedRectangle.png, in pixels of the sprite.
        private const float _fillSpriteMargin = 2f;
        private const string _roundedClipShaderName = "Angry Koala/UI/Rounded Clip";
        private const string _clipRadiusProperty = "_ClipRadius";

        // The Edit Mode test run happens in an untitled scene of its own. Should a saved scene be the active one
        // instead, the tests are skipped rather than creating objects in it. Every test passes a parent of its own:
        // creating an element with no parent is not tested, because it would pick a canvas from any loaded scene.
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

        [Test]
        public void CreateSlider_UnderACanvasChild_ParentsTheSliderThere()
        {
            GameObject canvas = CreateRoot("Canvas", typeof(Canvas));
            var parent = new GameObject("Parent", typeof(RectTransform));
            Undo.RegisterCreatedObjectUndo(parent, "Create test parent");
            parent.transform.SetParent(canvas.transform, false);
            parent.layer = LayerMask.NameToLayer("Ignore Raycast");

            GameObject slider = UIElementContextMenu.CreateSlider(parent);

            Assert.IsNotNull(slider);
            Assert.IsTrue(slider.TryGetComponent(out Slider _));
            Assert.AreSame(parent.transform, slider.transform.parent);
            Assert.IsTrue(PrefabUtility.IsPartOfPrefabInstance(slider));
            Assert.AreEqual(1, canvas.GetComponentsInChildren<Canvas>(true).Length);

            foreach (Transform child in slider.GetComponentsInChildren<Transform>(true))
            {
                Assert.AreEqual(parent.layer, child.gameObject.layer, $"{child.name} is on another layer.");
            }
        }

        [Test]
        public void CreateSlider_TwiceUnderTheSameParent_GivesUniqueNames()
        {
            GameObject canvas = CreateRoot("Canvas", typeof(Canvas));

            GameObject firstSlider = UIElementContextMenu.CreateSlider(canvas);
            GameObject secondSlider = UIElementContextMenu.CreateSlider(canvas);

            Assert.AreEqual("Slider", firstSlider.name);
            Assert.AreNotEqual(firstSlider.name, secondSlider.name);
            Assert.AreSame(canvas.transform, secondSlider.transform.parent);
        }

        [Test]
        public void CreateSlider_IsADisplayBarThatTakesNoTouches()
        {
            GameObject canvas = CreateRoot("Canvas", typeof(Canvas));

            var slider = UIElementContextMenu.CreateSlider(canvas).GetComponent<Slider>();

            Assert.IsFalse(slider.interactable);
            Assert.AreEqual(Selectable.Transition.None, slider.transition);
            Assert.AreEqual(Navigation.Mode.None, slider.navigation.mode);
            Assert.IsNull(slider.handleRect);
            Assert.IsNotNull(slider.fillRect);
            Assert.AreEqual(Slider.Direction.LeftToRight, slider.direction);

            // The track and the fill.
            Graphic[] graphics = slider.GetComponentsInChildren<Graphic>(true);

            Assert.AreEqual(2, graphics.Length);

            foreach (Graphic graphic in graphics)
            {
                Assert.IsFalse(graphic.raycastTarget, $"{graphic.name} is a raycast target.");
            }
        }

        [Test]
        public void CreateSlider_ClipsTheFillToARoundedAreaOnTheFillsOutline()
        {
            GameObject canvas = CreateRoot("Canvas", typeof(Canvas));

            var slider = UIElementContextMenu.CreateSlider(canvas).GetComponent<Slider>();
            var clip = slider.GetComponentInChildren<RectMask2D>(true);
            Image fillImage = GetFillImage(slider);

            Assert.IsNotNull(clip);
            Assert.IsTrue(clip.isActiveAndEnabled);
            Assert.IsTrue(fillImage.transform.IsChildOf(clip.transform));
            Assert.IsTrue(fillImage.maskable);
            Assert.AreEqual(Image.Type.Sliced, fillImage.type);

            // The clip is a rectangle. The fill's material is what rounds its corners and smooths its edge.
            Material fillMaterial = fillImage.material;

            Assert.AreEqual(_roundedClipShaderName, fillMaterial.shader.name);
            Assert.IsFalse(ShaderUtil.ShaderHasError(fillMaterial.shader));

            // The sprite's border is its transparent margin plus its corner. The clip is drawn in by that margin and
            // rounded by that corner, so it lies on the outline of a fill that covers the whole area.
            float clipRadius = fillMaterial.GetFloat(_clipRadiusProperty);
            float border = GetRoundEndsWidth(slider) * 0.5f;
            float margin = _fillSpriteMargin / (fillImage.pixelsPerUnit * fillImage.pixelsPerUnitMultiplier);
            Vector4 padding = clip.padding;

            Assert.Greater(clipRadius, 0f);
            Assert.AreEqual(margin, padding.x, _tolerance);
            Assert.AreEqual(border, padding.x + clipRadius, _tolerance);
            Assert.AreEqual(padding.x, padding.y, _tolerance);
            Assert.AreEqual(padding.x, padding.z, _tolerance);
            Assert.AreEqual(padding.x, padding.w, _tolerance);
        }

        [Test]
        public void CreateSlider_AtItsMinimumValue_KeepsTheWholeFillOutsideTheArea()
        {
            GameObject canvas = CreateRoot("Canvas", typeof(Canvas));

            var slider = UIElementContextMenu.CreateSlider(canvas).GetComponent<Slider>();
            RectTransform area = slider.GetComponentInChildren<RectMask2D>(true).rectTransform;
            RectTransform fill = GetFillImage(slider).rectTransform;

            SetValue(slider, slider.minValue);

            Assert.AreEqual(GetRoundEndsWidth(slider), fill.rect.width, _tolerance);
            Assert.LessOrEqual(GetRightEdge(fill, area), area.rect.xMin + _tolerance);
        }

        [Test]
        public void CreateSlider_BelowTheWidthOfItsRoundEnds_SlidesTheFillInWithoutSquashingIt()
        {
            GameObject canvas = CreateRoot("Canvas", typeof(Canvas));

            var slider = UIElementContextMenu.CreateSlider(canvas).GetComponent<Slider>();
            RectTransform area = slider.GetComponentInChildren<RectMask2D>(true).rectTransform;
            RectTransform fill = GetFillImage(slider).rectTransform;

            float roundEndsWidth = GetRoundEndsWidth(slider);
            float visibleWidth = roundEndsWidth * 0.5f;

            Assert.Greater(roundEndsWidth, 0f);

            SetValue(slider, Mathf.Lerp(slider.minValue, slider.maxValue, visibleWidth / area.rect.width));

            Assert.AreEqual(roundEndsWidth, fill.rect.width, _tolerance);
            Assert.AreEqual(area.rect.height, fill.rect.height, _tolerance);
            Assert.AreEqual(area.rect.xMin + visibleWidth, GetRightEdge(fill, area), _tolerance);
        }

        [Test]
        public void CreateSlider_AboveTheWidthOfItsRoundEnds_GrowsTheFillFromTheLeftOfTheArea()
        {
            GameObject canvas = CreateRoot("Canvas", typeof(Canvas));

            var slider = UIElementContextMenu.CreateSlider(canvas).GetComponent<Slider>();
            RectTransform area = slider.GetComponentInChildren<RectMask2D>(true).rectTransform;
            RectTransform fill = GetFillImage(slider).rectTransform;

            SetValue(slider, Mathf.Lerp(slider.minValue, slider.maxValue, 0.5f));

            Assert.AreEqual(area.rect.xMin, GetLeftEdge(fill, area), _tolerance);
            Assert.AreEqual(area.rect.width * 0.5f, fill.rect.width, _tolerance);

            SetValue(slider, slider.maxValue);

            Assert.AreEqual(area.rect.xMin, GetLeftEdge(fill, area), _tolerance);
            Assert.AreEqual(area.rect.width, fill.rect.width, _tolerance);
            Assert.AreEqual(area.rect.height, fill.rect.height, _tolerance);
        }

        // The slider sizes the rect its fill sits in, and that rect's layout group then places the fill. Outside
        // a rendered frame the layout has to be asked for.
        private static void SetValue(Slider slider, float value)
        {
            slider.value = value;
            LayoutRebuilder.ForceRebuildLayoutImmediate(slider.fillRect);
        }

        private static Image GetFillImage(Slider slider)
        {
            return slider.fillRect.GetComponentInChildren<Image>(true);
        }

        // The narrowest the fill can be drawn before its sliced round ends would be squashed.
        private static float GetRoundEndsWidth(Slider slider)
        {
            Image fillImage = GetFillImage(slider);
            Vector4 border = fillImage.sprite.border;

            return (border.x + border.z) / (fillImage.pixelsPerUnit * fillImage.pixelsPerUnitMultiplier);
        }

        private static float GetLeftEdge(RectTransform rectTransform, RectTransform relativeTo)
        {
            var corners = new Vector3[4];
            rectTransform.GetWorldCorners(corners);

            return relativeTo.InverseTransformPoint(corners[0]).x;
        }

        private static float GetRightEdge(RectTransform rectTransform, RectTransform relativeTo)
        {
            var corners = new Vector3[4];
            rectTransform.GetWorldCorners(corners);

            return relativeTo.InverseTransformPoint(corners[2]).x;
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
