using System;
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
        private readonly List<GameObject> _objects = new();

        private Transform _visual;

        private int _downCount;
        private int _upCount;
        private int _clickCount;

        private static readonly Vector3 _restPosition = new(1f, 2f, 3f);
        private static readonly Vector3 _restScale = new(1f, 1f, 1f);
        private static readonly Vector3 _pressMoveBy = new(0f, -10f, 0f);
        private static readonly Vector3 _pressScaleBy = new(-0.1f, -0.1f, 0f);

        private const float _tolerance = 0.001f;
        private const float _animationDuration = 0.05f;
        private const float _animationWait = 0.15f;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f;
            DOTween.KillAll();

            foreach (var gameObject in _objects)
            {
                if (gameObject != null)
                {
                    UnityEngine.Object.DestroyImmediate(gameObject);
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
        public IEnumerator Press_OtherPointerEntersAndExits_IsIgnored()
        {
            var button = CreateButton();
            yield return Activate(button);

            button.OnPointerDown(Pointer(pointerId: 0));
            button.OnPointerExit(Pointer(pointerId: 1));
            button.OnPointerEnter(Pointer(pointerId: 1));
            button.OnPointerUp(Pointer(pointerId: 0));

            Assert.AreEqual(1, _clickCount);
        }

        [UnityTest]
        public IEnumerator Press_SamePointerPressesAgainAfterALostUp_StartsAFreshPress()
        {
            var button = CreateButton();
            yield return Activate(button);

            button.OnPointerDown(Pointer(pointerId: 0));
            button.OnPointerDown(Pointer(pointerId: 0));
            button.OnPointerUp(Pointer(pointerId: 0));

            Assert.AreEqual(2, _downCount);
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
        public IEnumerator EnableAndDisable_BeforeAwake_AreRespectedAfterActivation()
        {
            var button = CreateButton();

            button.DisableButton();

            yield return Activate(button);

            Assert.IsFalse(button.IsClickable);

            Click(button);

            Assert.AreEqual(0, _downCount);
            Assert.AreEqual(0, _clickCount);

            button.EnableButton();

            Click(button);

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
        public IEnumerator DisableAfterClick_ReactivatedAfterwards_IsClickableAgain()
        {
            var button = CreateButton(disableAfterClick: true);
            yield return Activate(button);

            Click(button);

            button.gameObject.SetActive(false);
            button.gameObject.SetActive(true);

            Assert.IsTrue(button.IsClickable);

            Click(button);

            Assert.AreEqual(2, _clickCount);
        }

        [UnityTest]
        public IEnumerator DisableAfterClick_EnableButton_IsClickableAgain()
        {
            var button = CreateButton(disableAfterClick: true);
            yield return Activate(button);

            Click(button);

            button.EnableButton();

            Assert.IsTrue(button.IsClickable);

            Click(button);

            Assert.AreEqual(2, _clickCount);
        }

        [UnityTest]
        public IEnumerator DisableAfterClick_ListenerDeactivatesTheButton_IsClickableWhenReactivated()
        {
            var button = CreateButton(disableAfterClick: true);
            yield return Activate(button);

            button.OnClickEvent.AddListener(() => button.gameObject.SetActive(false));

            Click(button);

            button.gameObject.SetActive(true);

            Assert.IsTrue(button.IsClickable);

            Click(button);

            Assert.AreEqual(2, _clickCount);
        }

        [UnityTest]
        public IEnumerator DisableButton_ReactivatedAfterwards_StaysDisabled()
        {
            var button = CreateButton();
            yield return Activate(button);

            button.DisableButton();

            button.gameObject.SetActive(false);
            button.gameObject.SetActive(true);

            Click(button);

            Assert.IsFalse(button.IsClickable);
            Assert.AreEqual(0, _clickCount);
        }

        [UnityTest]
        public IEnumerator Click_ListenerOfPointerUpDisablesTheButton_RaisesNoClick()
        {
            var button = CreateButton();
            yield return Activate(button);

            button.OnPointerUpEvent.AddListener(button.DisableButton);

            button.OnPointerDown(Pointer());
            button.OnPointerUp(Pointer());

            Assert.AreEqual(1, _upCount);
            Assert.AreEqual(0, _clickCount);
        }

        [UnityTest]
        public IEnumerator Click_ListenerDeactivatesTheButton_StartsNoCooldown()
        {
            var button = CreateButton(allowMultipleClicks: false);
            yield return Activate(button);

            button.OnClickEvent.AddListener(() => button.gameObject.SetActive(false));

            Click(button);

            button.gameObject.SetActive(true);

            Assert.IsTrue(button.IsClickable);

            Click(button);

            Assert.AreEqual(2, _clickCount);
        }

        [UnityTest]
        public IEnumerator Cooldown_BlocksClicksUntilTheDurationPasses()
        {
            var button = CreateButton(allowMultipleClicks: false);
            yield return Activate(button);

            Click(button);
            Click(button);

            Assert.AreEqual(1, _clickCount);

            yield return WaitUntil(() => button.IsClickable);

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

            yield return WaitUntil(() => button.IsClickable);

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
        public IEnumerator Click_DuringACooldown_PressIsIgnored()
        {
            var button = CreateButton(allowMultipleClicks: false, disableDuration: 5f);
            yield return Activate(button);

            Click(button);

            yield return WaitUntil(() => IsAt(_restPosition, _visual.localPosition));

            button.OnPointerDown(Pointer());

            yield return new WaitForSecondsRealtime(_animationWait);

            Assert.AreEqual(1, _downCount);
            AssertVector(_restPosition, _visual.localPosition);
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

            yield return WaitUntil(() => IsAt(_restPosition + _pressMoveBy, _visual.localPosition));

            AssertVector(_restPosition + _pressMoveBy, _visual.localPosition);
            AssertVector(_restScale + _pressScaleBy, _visual.localScale);
        }

        [UnityTest]
        public IEnumerator Press_ZeroDuration_ReachesThePressedPose()
        {
            var button = CreateButton(pressDuration: 0f);
            yield return Activate(button);

            button.OnPointerDown(Pointer());

            yield return WaitUntil(() => IsAt(_restPosition + _pressMoveBy, _visual.localPosition));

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

            yield return WaitUntil(() => IsAt(_restPosition + _pressMoveBy, _visual.localPosition));

            AssertVector(_restPosition + _pressMoveBy, _visual.localPosition);
        }

        [UnityTest]
        public IEnumerator Release_Animated_ReturnsTheVisualToTheRestPose()
        {
            var button = CreateButton();
            yield return Activate(button);

            button.OnPointerDown(Pointer());

            yield return WaitUntil(() => IsAt(_restPosition + _pressMoveBy, _visual.localPosition));

            button.OnPointerUp(Pointer());

            yield return WaitUntil(() => IsAt(_restPosition, _visual.localPosition));

            AssertVector(_restPosition, _visual.localPosition);
            AssertVector(_restScale, _visual.localScale);
        }

        [UnityTest]
        public IEnumerator Release_TimeScaleZero_ReturnsToTheRestPose()
        {
            var button = CreateButton();
            yield return Activate(button);

            Time.timeScale = 0f;

            button.OnPointerDown(Pointer());

            yield return WaitUntil(() => IsAt(_restPosition + _pressMoveBy, _visual.localPosition));

            button.OnPointerUp(Pointer());

            yield return WaitUntil(() => IsAt(_restPosition, _visual.localPosition));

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
            var expected = initialLocalRotation * Quaternion.Euler(rotateBy);

            button.OnPointerDown(Pointer());

            yield return WaitUntil(() => Quaternion.Angle(expected, _visual.localRotation) < 0.5f);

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

            yield return WaitUntil(() => IsAt(_restPosition + _pressMoveBy, _visual.localPosition));

            Assert.IsTrue(foreignTween.IsActive());
        }

        [UnityTest]
        public IEnumerator Press_NoVisualAssigned_MovesTheButtonsOwnTransform()
        {
            var button = CreateButton(withVisual: false);
            yield return Activate(button);

            var restPosition = button.transform.localPosition;

            button.OnPointerDown(Pointer());

            yield return WaitUntil(() => IsAt(restPosition + _pressMoveBy, button.transform.localPosition));

            AssertVector(restPosition + _pressMoveBy, button.transform.localPosition);
        }

        [UnityTest]
        public IEnumerator Disable_WhilePressed_EndsThePress()
        {
            var button = CreateButton();
            yield return Activate(button);

            button.OnPointerDown(Pointer());

            yield return WaitUntil(() => IsAt(_restPosition + _pressMoveBy, _visual.localPosition));

            button.DisableButton();

            yield return WaitUntil(() => IsAt(_restPosition, _visual.localPosition));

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

            yield return WaitUntil(() => IsAt(_restPosition + _pressMoveBy, _visual.localPosition));

            button.gameObject.SetActive(false);
            button.gameObject.SetActive(true);

            yield return null;

            AssertVector(_restPosition, _visual.localPosition);
            AssertVector(_restScale, _visual.localScale);

            Click(button);

            Assert.AreEqual(1, _clickCount);
            Assert.AreEqual(2, _downCount);
            Assert.AreEqual(1, _upCount);
        }

        [UnityTest]
        public IEnumerator Reactivate_VisualMovedWhileIdle_KeepsItsPosition()
        {
            var button = CreateButton();
            yield return Activate(button);

            var movedPosition = new Vector3(5f, 6f, 7f);
            _visual.localPosition = movedPosition;

            button.gameObject.SetActive(false);
            button.gameObject.SetActive(true);

            AssertVector(movedPosition, _visual.localPosition);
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

        [UnityTest]
        public IEnumerator NotAnimated_VisualMovedAfterAwake_IsNotSnappedBackOnRelease()
        {
            var button = CreateButton(animateOnClick: false);
            yield return Activate(button);

            var movedPosition = new Vector3(5f, 6f, 7f);
            _visual.localPosition = movedPosition;

            button.OnPointerDown(Pointer());
            button.OnPointerUp(Pointer());

            AssertVector(movedPosition, _visual.localPosition);
        }

        [UnityTest]
        public IEnumerator ResetTransformValues_BeforeAwake_LeavesTheVisualUntouched()
        {
            var button = CreateButton();

            var position = _visual.localPosition;
            var rotation = _visual.localRotation;
            var scale = _visual.localScale;

            Assert.DoesNotThrow(() => button.ResetTransformValues());

            AssertVector(position, _visual.localPosition);
            Assert.Less(Quaternion.Angle(rotation, _visual.localRotation), _tolerance);
            AssertVector(scale, _visual.localScale);

            yield break;
        }

        [UnityTest]
        public IEnumerator SetInitialTransformValues_BeforeAwake_NoVisualAssigned_DoesNotThrow()
        {
            var button = CreateButton(withVisual: false);

            Assert.DoesNotThrow(() => button.SetInitialTransformValues());

            yield break;
        }

        private UIButton CreateButton(bool animateOnClick = true, Vector3 pressedRotateBy = default,
            bool allowMultipleClicks = true, bool disableAfterClick = false, bool withVisual = true,
            Vector3 rootEulerAngles = default, float pressDuration = _animationDuration, float disableDuration = 0.1f)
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
                _pressScaleBy, pressDuration, _animationDuration);
            button.ConfigureClicks(allowMultipleClicks, disableDuration, disableAfterClick);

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

        private static IEnumerator WaitUntil(Func<bool> condition, float timeoutSeconds = 2f)
        {
            var deadline = Time.realtimeSinceStartup + timeoutSeconds;

            while (!condition() && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }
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

        private static bool IsAt(Vector3 expected, Vector3 actual)
        {
            return (expected - actual).magnitude < _tolerance;
        }

        private static void AssertVector(Vector3 expected, Vector3 actual)
        {
            Assert.Less((expected - actual).magnitude, _tolerance, $"Expected {expected} but was {actual}.");
        }
    }
}
