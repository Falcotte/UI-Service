using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;

namespace AngryKoala.UI.Tests
{
    public sealed class UIButtonTests
    {
        private const float _tolerance = 0.001f;
        private const float _animationDuration = 0.05f;
        private const float _animationWait = 0.15f;

        private static readonly Vector3 _restPosition = new(1f, 2f, 3f);
        private static readonly Vector3 _restScale = new(1f, 1f, 1f);
        private static readonly Vector3 _pressMoveBy = new(0f, -10f, 0f);
        private static readonly Vector3 _pressScaleBy = new(-0.1f, -0.1f, 0f);

        private readonly List<GameObject> _objects = new();

        private Transform _visual;

        private int _downCount;
        private int _upCount;
        private int _clickCount;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f;
            DOTween.KillAll();

            foreach (var gameObject in _objects)
            {
                if (gameObject != null)
                {
                    Object.DestroyImmediate(gameObject);
                }
            }

            _objects.Clear();

            yield break;
        }

        [UnityTest]
        public IEnumerator Click_PressAndReleaseInside_RaisesClickOnce()
        {
            var button = CreateButton();
            yield return Activate(button);

            button.OnPointerDown(Pointer());
            button.OnPointerUp(Pointer());

            Assert.AreEqual(1, _downCount);
            Assert.AreEqual(1, _upCount);
            Assert.AreEqual(1, _clickCount);
        }

        [UnityTest]
        public IEnumerator Click_ReleaseAfterThePointerLeft_DoesNotRaiseClick()
        {
            var button = CreateButton();
            yield return Activate(button);

            button.OnPointerDown(Pointer());
            button.OnPointerExit(Pointer());
            button.OnPointerUp(Pointer());

            Assert.AreEqual(0, _clickCount);
            Assert.AreEqual(1, _upCount);
        }

        [UnityTest]
        public IEnumerator Click_PointerLeavesAndComesBack_RaisesClick()
        {
            var button = CreateButton();
            yield return Activate(button);

            button.OnPointerDown(Pointer());
            button.OnPointerExit(Pointer());
            button.OnPointerEnter(Pointer());
            button.OnPointerUp(Pointer());

            Assert.AreEqual(1, _clickCount);
        }

        [UnityTest]
        public IEnumerator Click_RightMouseButton_IsIgnored()
        {
            var button = CreateButton();
            yield return Activate(button);

            button.OnPointerDown(Pointer(button: PointerEventData.InputButton.Right));
            button.OnPointerUp(Pointer(button: PointerEventData.InputButton.Right));

            Assert.AreEqual(0, _downCount);
            Assert.AreEqual(0, _upCount);
            Assert.AreEqual(0, _clickCount);
        }

        [UnityTest]
        public IEnumerator Click_SecondPointerWhilePressed_IsIgnored()
        {
            var button = CreateButton();
            yield return Activate(button);

            button.OnPointerDown(Pointer(pointerId: 1));
            button.OnPointerDown(Pointer(pointerId: 2));
            button.OnPointerUp(Pointer(pointerId: 2));

            Assert.AreEqual(1, _downCount);
            Assert.AreEqual(0, _upCount);
            Assert.AreEqual(0, _clickCount);

            button.OnPointerUp(Pointer(pointerId: 1));

            Assert.AreEqual(1, _clickCount);
        }

        [UnityTest]
        public IEnumerator Click_WhileDisabled_IsIgnored()
        {
            var button = CreateButton();
            yield return Activate(button);

            button.DisableButton();

            button.OnPointerDown(Pointer());
            button.OnPointerUp(Pointer());

            Assert.IsFalse(button.IsClickable);
            Assert.AreEqual(0, _downCount);
            Assert.AreEqual(0, _clickCount);
        }

        [UnityTest]
        public IEnumerator Enable_AfterDisable_AllowsClicksAgain()
        {
            var button = CreateButton();
            yield return Activate(button);

            button.DisableButton();
            button.EnableButton();

            button.OnPointerDown(Pointer());
            button.OnPointerUp(Pointer());

            Assert.IsTrue(button.IsClickable);
            Assert.AreEqual(1, _clickCount);
        }

        [UnityTest]
        public IEnumerator DisableAfterClick_BlocksTheSecondClick()
        {
            var button = CreateButton(disableAfterClick: true);
            yield return Activate(button);

            Click(button);
            Click(button);

            Assert.IsFalse(button.IsClickable);
            Assert.AreEqual(1, _clickCount);
        }

        [UnityTest]
        public IEnumerator Cooldown_BlocksClicksUntilTheDurationPasses()
        {
            var button = CreateButton(allowMultipleClicks: false);
            yield return Activate(button);

            Click(button);
            Click(button);

            Assert.AreEqual(1, _clickCount);

            yield return new WaitForSecondsRealtime(0.2f);

            Click(button);

            Assert.AreEqual(2, _clickCount);
        }

        [UnityTest]
        public IEnumerator Cooldown_TimeScaleZero_StillEnds()
        {
            var button = CreateButton(allowMultipleClicks: false);
            yield return Activate(button);

            Time.timeScale = 0f;

            Click(button);
            Click(button);

            Assert.AreEqual(1, _clickCount);

            yield return new WaitForSecondsRealtime(0.2f);

            Click(button);

            Assert.AreEqual(2, _clickCount);
        }

        [UnityTest]
        public IEnumerator Cooldown_DeactivatedBeforeItEnds_IsClickableWhenReactivated()
        {
            var button = CreateButton(allowMultipleClicks: false);
            yield return Activate(button);

            Click(button);

            button.gameObject.SetActive(false);
            button.gameObject.SetActive(true);

            Assert.IsTrue(button.IsClickable);

            Click(button);

            Assert.AreEqual(2, _clickCount);
        }

        [UnityTest]
        public IEnumerator Disable_DuringACooldown_StaysDisabledAfterTheCooldown()
        {
            var button = CreateButton(allowMultipleClicks: false);
            yield return Activate(button);

            Click(button);
            button.DisableButton();

            yield return new WaitForSecondsRealtime(0.2f);

            Assert.IsFalse(button.IsClickable);

            Click(button);

            Assert.AreEqual(1, _clickCount);
        }

        [UnityTest]
        public IEnumerator Enable_DuringACooldown_EndsTheCooldown()
        {
            var button = CreateButton(allowMultipleClicks: false);
            yield return Activate(button);

            Click(button);
            button.EnableButton();
            Click(button);

            Assert.AreEqual(2, _clickCount);
        }

        [UnityTest]
        public IEnumerator Press_Animated_MovesTheVisualToThePressedPose()
        {
            var button = CreateButton();
            yield return Activate(button);

            button.OnPointerDown(Pointer());

            yield return new WaitForSecondsRealtime(_animationWait);

            AssertVector(_restPosition + _pressMoveBy, _visual.localPosition);
            AssertVector(_restScale + _pressScaleBy, _visual.localScale);
        }

        [UnityTest]
        public IEnumerator Press_TimeScaleZero_StillAnimates()
        {
            var button = CreateButton();
            yield return Activate(button);

            Time.timeScale = 0f;

            button.OnPointerDown(Pointer());

            yield return new WaitForSecondsRealtime(_animationWait);

            AssertVector(_restPosition + _pressMoveBy, _visual.localPosition);
        }

        [UnityTest]
        public IEnumerator Release_Animated_ReturnsTheVisualToTheRestPose()
        {
            var button = CreateButton();
            yield return Activate(button);

            button.OnPointerDown(Pointer());

            yield return new WaitForSecondsRealtime(_animationWait);

            button.OnPointerUp(Pointer());

            yield return new WaitForSecondsRealtime(_animationWait);

            AssertVector(_restPosition, _visual.localPosition);
            AssertVector(_restScale, _visual.localScale);
        }

        [UnityTest]
        public IEnumerator Press_UnderARotatedParent_RotatesInLocalSpace()
        {
            var rotateBy = new Vector3(0f, 0f, 10f);
            var button = CreateButton(pressedRotateBy: rotateBy, rootEulerAngles: new Vector3(0f, 0f, 45f));
            yield return Activate(button);

            var initialLocalRotation = _visual.localRotation;

            button.OnPointerDown(Pointer());

            yield return new WaitForSecondsRealtime(_animationWait);

            var expected = initialLocalRotation * Quaternion.Euler(rotateBy);

            Assert.Less(Quaternion.Angle(expected, _visual.localRotation), 0.5f);
        }

        [UnityTest]
        public IEnumerator Press_LeavesOtherTweensOnTheVisualAlone()
        {
            var button = CreateButton();
            yield return Activate(button);

            var value = 0f;
            var foreignTween = DOTween.To(() => value, x => value = x, 1f, 5f).SetTarget(_visual);

            button.OnPointerDown(Pointer());

            yield return new WaitForSecondsRealtime(_animationWait);

            Assert.IsTrue(foreignTween.IsActive());
        }

        [UnityTest]
        public IEnumerator Awake_NoVisualAssigned_UsesItsOwnTransform()
        {
            var button = CreateButton(withVisual: false);
            yield return Activate(button);

            var restPosition = button.transform.localPosition;

            button.OnPointerDown(Pointer());

            yield return new WaitForSecondsRealtime(_animationWait);

            AssertVector(restPosition + _pressMoveBy, button.transform.localPosition);
        }

        [UnityTest]
        public IEnumerator Disable_WhilePressed_EndsThePress()
        {
            var button = CreateButton();
            yield return Activate(button);

            button.OnPointerDown(Pointer());

            yield return new WaitForSecondsRealtime(_animationWait);

            button.DisableButton();

            yield return new WaitForSecondsRealtime(_animationWait);

            AssertVector(_restPosition, _visual.localPosition);
            AssertVector(_restScale, _visual.localScale);

            button.EnableButton();
            button.OnPointerUp(Pointer());

            Assert.AreEqual(0, _clickCount);

            Click(button);

            Assert.AreEqual(1, _clickCount);
        }

        [UnityTest]
        public IEnumerator DeactivateAndReactivate_WhilePressed_StartsAtRest()
        {
            var button = CreateButton();
            yield return Activate(button);

            button.OnPointerDown(Pointer());

            yield return new WaitForSecondsRealtime(_animationWait);

            button.gameObject.SetActive(false);
            button.gameObject.SetActive(true);

            yield return null;

            AssertVector(_restPosition, _visual.localPosition);
            AssertVector(_restScale, _visual.localScale);

            Click(button);

            Assert.AreEqual(1, _clickCount);
        }

        [UnityTest]
        public IEnumerator NotAnimated_PressAndRelease_LeavesTheVisualInPlace()
        {
            var button = CreateButton(animateOnClick: false);
            yield return Activate(button);

            button.OnPointerDown(Pointer());

            yield return new WaitForSecondsRealtime(_animationWait);

            AssertVector(_restPosition, _visual.localPosition);

            button.OnPointerUp(Pointer());

            AssertVector(_restPosition, _visual.localPosition);
            Assert.AreEqual(1, _clickCount);
        }

        private UIButton CreateButton(bool animateOnClick = true, Vector3 pressedRotateBy = default,
            bool allowMultipleClicks = true, bool disableAfterClick = false, bool withVisual = true,
            Vector3 rootEulerAngles = default)
        {
            _downCount = 0;
            _upCount = 0;
            _clickCount = 0;

            var root = new GameObject("Button");
            root.SetActive(false);
            root.transform.eulerAngles = rootEulerAngles;
            _objects.Add(root);

            var visual = new GameObject("Visual").transform;
            visual.SetParent(root.transform, false);
            visual.localPosition = _restPosition;
            visual.localScale = _restScale;

            var button = root.AddComponent<UIButton>();
            button.ConfigureAnimation(withVisual ? visual : null, animateOnClick, _pressMoveBy, pressedRotateBy,
                _pressScaleBy, _animationDuration, _animationDuration);
            button.ConfigureClicks(allowMultipleClicks, 0.1f, disableAfterClick);

            button.OnPointerDownEvent.AddListener(() => _downCount++);
            button.OnPointerUpEvent.AddListener(() => _upCount++);
            button.OnClickEvent.AddListener(() => _clickCount++);

            _visual = withVisual ? visual : root.transform;

            return button;
        }

        private static IEnumerator Activate(UIButton button)
        {
            button.gameObject.SetActive(true);

            yield return null;
        }

        private static PointerEventData Pointer(int pointerId = 0,
            PointerEventData.InputButton button = PointerEventData.InputButton.Left)
        {
            return new PointerEventData(null) { button = button, pointerId = pointerId };
        }

        private static void Click(UIButton button)
        {
            button.OnPointerDown(Pointer());
            button.OnPointerUp(Pointer());
        }

        private static void AssertVector(Vector3 expected, Vector3 actual)
        {
            Assert.Less((expected - actual).magnitude, _tolerance, $"Expected {expected} but was {actual}.");
        }
    }
}
