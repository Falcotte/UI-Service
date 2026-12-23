using System.Threading;
using System.Threading.Tasks;
using DG.Tweening;
using UnityEngine;

namespace AngryKoala.UI.Demo
{
    [RequireComponent(typeof(CanvasGroup))]
    public abstract class FadeScreen : UIScreen
    {
        [SerializeField] private float _fadeInDuration = 0.2f;
        [SerializeField] private float _fadeOutDuration = 0.2f;

        private CanvasGroup _canvasGroup;
        private Tween _fadeTween;

        protected override void OnBeforeShow()
        {
            base.OnBeforeShow();

            KillFade();

            // The screen may still be inactive here, before its Awake, so the group is fetched on first use.
            var canvasGroup = GetCanvasGroup();
            canvasGroup.alpha = 0f;
            canvasGroup.blocksRaycasts = false;
        }

        protected override Task OnShowAsync(CancellationToken cancellationToken)
        {
            return FadeAsync(1f, _fadeInDuration, cancellationToken);
        }

        protected override void OnShowInstant()
        {
            base.OnShowInstant();

            KillFade();
            GetCanvasGroup().alpha = 1f;
        }

        protected override void OnAfterShow()
        {
            base.OnAfterShow();

            GetCanvasGroup().blocksRaycasts = true;
        }

        protected override void OnBeforeHide()
        {
            base.OnBeforeHide();

            GetCanvasGroup().blocksRaycasts = false;
        }

        protected override Task OnHideAsync(CancellationToken cancellationToken)
        {
            return FadeAsync(0f, _fadeOutDuration, cancellationToken);
        }

        protected override void OnHideInstant()
        {
            base.OnHideInstant();

            KillFade();
            GetCanvasGroup().alpha = 0f;
        }

        private Task FadeAsync(float targetAlpha, float duration, CancellationToken cancellationToken)
        {
            KillFade();

            var canvasGroup = GetCanvasGroup();

            _fadeTween = DOTween.To(() => canvasGroup.alpha, value => canvasGroup.alpha = value, targetAlpha, duration)
                .SetUpdate(true)
                .SetLink(gameObject);

            return _fadeTween.AwaitCompletionAsync(cancellationToken);
        }

        private CanvasGroup GetCanvasGroup()
        {
            if (_canvasGroup == null)
            {
                _canvasGroup = GetComponent<CanvasGroup>();
            }

            return _canvasGroup;
        }

        private void KillFade()
        {
            if (_fadeTween is { active: true })
            {
                _fadeTween.Kill();
            }

            _fadeTween = null;
        }

        protected override void OnDestroy()
        {
            KillFade();

            base.OnDestroy();
        }
    }
}
