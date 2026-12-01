using DG.Tweening;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;

namespace AngryKoala.UI
{
    public sealed class UIButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerEnterHandler,
        IPointerExitHandler
    {
        [SerializeField] private Transform _buttonVisual;

        [SerializeField] private bool _animateOnClick = true;

        [SerializeField] private Vector3 _pressedMoveBy;
        [SerializeField] private Vector3 _pressedRotateBy;
        [SerializeField] private Vector3 _pressedScaleBy;

        [SerializeField] private float _pressDuration = 0.2f;
        [SerializeField] private float _releaseDuration = 0.2f;

        [SerializeField] private Ease _pressEase = Ease.OutQuad;
        [SerializeField] private Ease _releaseEase = Ease.OutQuad;

        [SerializeField] private bool _allowMultipleClicks = true;
        [SerializeField] private float _disableDuration = 0.2f;

        [SerializeField] private bool _disableAfterClick;

        public UnityEvent OnPointerDownEvent = new();
        public UnityEvent OnPointerUpEvent = new();
        public UnityEvent OnClickEvent = new();

        public bool IsClickable => !_isDisabled && !_isLockedAfterClick && !_isCoolingDown;

        private bool _isDisabled;
        private bool _isLockedAfterClick;
        private bool _isCoolingDown;
        private bool _isPointerDown;
        private bool _isPointerInside;
        private int _pointerId;

        private bool _hasRestPose;
        private Vector3 _initialLocalPosition;
        private Quaternion _initialLocalRotation;
        private Vector3 _initialLocalScale;

        private Tween _positionTween;
        private Tween _rotationTween;
        private Tween _scaleTween;

        private Tween _clickCooldownTween;

        private const string _tweenId = "AngryKoala.UI.Button";

        private void Awake()
        {
            EnsureRestPose();
        }

        private void OnDisable()
        {
            bool wasInFlight = _isPointerDown || IsTweenActive(_positionTween) || IsTweenActive(_rotationTween) ||
                               IsTweenActive(_scaleTween);

            _isPointerDown = false;
            _isPointerInside = false;
            _isLockedAfterClick = false;

            CancelClickCooldown();
            KillTweens();

            if (wasInFlight && _buttonVisual != null)
            {
                ResetTransformValues();
            }
        }

        private void Reset()
        {
            _buttonVisual = transform;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (!IsClickable)
            {
                return;
            }

            if (eventData.button != PointerEventData.InputButton.Left)
            {
                return;
            }

            if (_isPointerDown && eventData.pointerId != _pointerId)
            {
                return;
            }

            _isPointerDown = true;
            _isPointerInside = true;
            _pointerId = eventData.pointerId;

            if (_animateOnClick)
            {
                AnimateToPressedPose();
            }

            OnPointerDownEvent?.Invoke();
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (!_isPointerDown || eventData.pointerId != _pointerId)
            {
                return;
            }

            bool shouldClick = _isPointerInside && IsClickable;

            _isPointerDown = false;

            ReturnToRestPose();

            if (!IsClickable)
            {
                return;
            }

            OnPointerUpEvent?.Invoke();

            if (shouldClick && IsClickable && isActiveAndEnabled)
            {
                OnClickEvent?.Invoke();

                if (_disableAfterClick)
                {
                    // A listener may have deactivated the button, which would have cleared the lock already.
                    _isLockedAfterClick = isActiveAndEnabled;
                }
                else if (!_allowMultipleClicks)
                {
                    StartClickCooldown();
                }
            }
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (_isPointerDown && eventData.pointerId != _pointerId)
            {
                return;
            }

            _isPointerInside = true;

            if (_isPointerDown && IsClickable && _animateOnClick)
            {
                AnimateToPressedPose();
            }
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (_isPointerDown && eventData.pointerId != _pointerId)
            {
                return;
            }

            _isPointerInside = false;

            if (_isPointerDown && _animateOnClick)
            {
                AnimateToReleasedPose();
            }
        }

        public void SetInitialTransformValues()
        {
            if (_buttonVisual == null)
            {
                _buttonVisual = transform;
            }

            _initialLocalPosition = _buttonVisual.localPosition;
            _initialLocalRotation = _buttonVisual.localRotation;
            _initialLocalScale = _buttonVisual.localScale;
            _hasRestPose = true;
        }

        public void ResetTransformValues()
        {
            EnsureRestPose();

            _buttonVisual.localPosition = _initialLocalPosition;
            _buttonVisual.localRotation = _initialLocalRotation;
            _buttonVisual.localScale = _initialLocalScale;
        }

        public void EnableButton()
        {
            _isDisabled = false;
            _isLockedAfterClick = false;

            CancelClickCooldown();
        }

        public void DisableButton()
        {
            _isDisabled = true;

            if (!_isPointerDown)
            {
                return;
            }

            _isPointerDown = false;
            _isPointerInside = false;

            ReturnToRestPose();
        }

        internal void ConfigureAnimation(Transform buttonVisual, bool animateOnClick, Vector3 pressedMoveBy,
            Vector3 pressedRotateBy, Vector3 pressedScaleBy, float pressDuration, float releaseDuration)
        {
            _buttonVisual = buttonVisual;
            _animateOnClick = animateOnClick;
            _pressedMoveBy = pressedMoveBy;
            _pressedRotateBy = pressedRotateBy;
            _pressedScaleBy = pressedScaleBy;
            _pressDuration = pressDuration;
            _releaseDuration = releaseDuration;
        }

        internal void ConfigureClicks(bool allowMultipleClicks, float disableDuration, bool disableAfterClick)
        {
            _allowMultipleClicks = allowMultipleClicks;
            _disableDuration = disableDuration;
            _disableAfterClick = disableAfterClick;
        }

        private void EnsureRestPose()
        {
            if (_hasRestPose)
            {
                return;
            }

            SetInitialTransformValues();
        }

        private void ReturnToRestPose()
        {
            if (!_animateOnClick)
            {
                return;
            }

            AnimateToReleasedPose();
        }

        private void StartClickCooldown()
        {
            if (!isActiveAndEnabled)
            {
                return;
            }

            if (_disableDuration <= 0f)
            {
                return;
            }

            CancelClickCooldown();
            _isCoolingDown = true;

            _clickCooldownTween = DOVirtual.DelayedCall(_disableDuration, EndClickCooldown, ignoreTimeScale: true)
                .SetId(_tweenId)
                .SetLink(gameObject);
        }

        private void EndClickCooldown()
        {
            _isCoolingDown = false;
            _clickCooldownTween = null;
        }

        private void CancelClickCooldown()
        {
            if (_clickCooldownTween != null && _clickCooldownTween.IsActive())
            {
                _clickCooldownTween.Kill();
            }

            _clickCooldownTween = null;
            _isCoolingDown = false;
        }

        private void AnimateToPressedPose()
        {
            KillTweens();

            Vector3 pressedLocalPosition = _initialLocalPosition + _pressedMoveBy;
            Quaternion pressedLocalRotation = _initialLocalRotation * Quaternion.Euler(_pressedRotateBy);
            Vector3 pressedLocalScale = _initialLocalScale + _pressedScaleBy;

            _positionTween = _buttonVisual.DOLocalMove(pressedLocalPosition, _pressDuration)
                .SetEase(_pressEase)
                .SetUpdate(true)
                .SetId(_tweenId)
                .SetLink(gameObject);

            _rotationTween = _buttonVisual.DOLocalRotateQuaternion(pressedLocalRotation, _pressDuration)
                .SetEase(_pressEase)
                .SetUpdate(true)
                .SetId(_tweenId)
                .SetLink(gameObject);

            _scaleTween = _buttonVisual.DOScale(pressedLocalScale, _pressDuration)
                .SetEase(_pressEase)
                .SetUpdate(true)
                .SetId(_tweenId)
                .SetLink(gameObject);
        }

        private void AnimateToReleasedPose()
        {
            KillTweens();

            _positionTween = _buttonVisual.DOLocalMove(_initialLocalPosition, _releaseDuration)
                .SetEase(_releaseEase)
                .SetUpdate(true)
                .SetId(_tweenId)
                .SetLink(gameObject);

            _rotationTween = _buttonVisual.DOLocalRotateQuaternion(_initialLocalRotation, _releaseDuration)
                .SetEase(_releaseEase)
                .SetUpdate(true)
                .SetId(_tweenId)
                .SetLink(gameObject);

            _scaleTween = _buttonVisual.DOScale(_initialLocalScale, _releaseDuration)
                .SetEase(_releaseEase)
                .SetUpdate(true)
                .SetId(_tweenId)
                .SetLink(gameObject);
        }

        private static bool IsTweenActive(Tween tween)
        {
            return tween != null && tween.IsActive();
        }

        private void KillTweens()
        {
            if (_positionTween != null && _positionTween.IsActive())
            {
                _positionTween.Kill();
            }

            if (_rotationTween != null && _rotationTween.IsActive())
            {
                _rotationTween.Kill();
            }

            if (_scaleTween != null && _scaleTween.IsActive())
            {
                _scaleTween.Kill();
            }
        }
    }
}
