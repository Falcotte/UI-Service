using System;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace AngryKoala.UI
{
    public abstract class UIContainer : MonoBehaviour
    {
        private enum TransitionState
        {
            None,
            Showing,
            Hiding
        }

        private enum HookOutcome
        {
            Completed,
            Skipped,
            Cancelled
        }

        public bool IsVisible { get; private set; }

        private TransitionState _transitionState;
        private CancellationTokenSource _transitionSource;
        private int _transitionVersion;
        private bool _isDestroyed;

        private bool IsDestroyed => _isDestroyed || this == null;

        public async Task ShowAsync(TransitionStyle transitionStyle = TransitionStyle.Animated,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (IsDestroyed)
            {
                return;
            }

            switch (_transitionState)
            {
                case TransitionState.Showing:
                    if (transitionStyle == TransitionStyle.Instant)
                    {
                        EndShowImmediately();
                    }

                    return;

                case TransitionState.Hiding:
                    EndHideImmediately();
                    break;
            }

            if (IsDestroyed || _transitionState != TransitionState.None || IsVisible)
            {
                return;
            }

            var version = BeginTransition(TransitionState.Showing, cancellationToken);
            var hookToken = _transitionSource.Token;

            IsVisible = true;

            RunGuarded(OnBeforeShow);

            if (!IsCurrent(version))
            {
                CompleteInterrupted(cancellationToken);
                return;
            }

            RunGuarded(NotifyBeforeShow);

            if (!IsCurrent(version))
            {
                CompleteInterrupted(cancellationToken);
                return;
            }

            gameObject.SetActive(true);

            if (!IsCurrent(version))
            {
                CompleteInterrupted(cancellationToken);
                return;
            }

            var outcome = HookOutcome.Completed;

            switch (transitionStyle)
            {
                case TransitionStyle.Instant:
                    RunGuarded(OnShowInstant);
                    break;

                case TransitionStyle.Animated:
                default:
                    outcome = await AwaitAnimatedHookAsync(OnShowAsync, hookToken, cancellationToken);
                    break;
            }

            if (!IsCurrent(version))
            {
                CompleteInterrupted(cancellationToken);
                return;
            }

            if (outcome != HookOutcome.Completed)
            {
                RunGuarded(OnShowInstant);

                if (!IsCurrent(version))
                {
                    CompleteInterrupted(cancellationToken);
                    return;
                }
            }

            FinishTransition();

            RunGuarded(OnAfterShow);

            if (IsDestroyed)
            {
                return;
            }

            RunGuarded(NotifyAfterShow);

            if (outcome == HookOutcome.Cancelled && !IsDestroyed)
            {
                throw new OperationCanceledException(cancellationToken);
            }
        }

        public async Task HideAsync(TransitionStyle transitionStyle = TransitionStyle.Animated,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (IsDestroyed)
            {
                return;
            }

            switch (_transitionState)
            {
                case TransitionState.Hiding:
                    if (transitionStyle == TransitionStyle.Instant)
                    {
                        EndHideImmediately();
                    }

                    return;

                case TransitionState.Showing:
                    EndShowImmediately();
                    break;
            }

            if (IsDestroyed || _transitionState != TransitionState.None || !IsVisible)
            {
                return;
            }

            var version = BeginTransition(TransitionState.Hiding, cancellationToken);
            var hookToken = _transitionSource.Token;

            RunGuarded(OnBeforeHide);

            if (!IsCurrent(version))
            {
                CompleteInterrupted(cancellationToken);
                return;
            }

            RunGuarded(NotifyBeforeHide);

            if (!IsCurrent(version))
            {
                CompleteInterrupted(cancellationToken);
                return;
            }

            var outcome = HookOutcome.Completed;

            switch (transitionStyle)
            {
                case TransitionStyle.Instant:
                    RunGuarded(OnHideInstant);
                    break;

                case TransitionStyle.Animated:
                default:
                    outcome = await AwaitAnimatedHookAsync(OnHideAsync, hookToken, cancellationToken);
                    break;
            }

            if (!IsCurrent(version))
            {
                CompleteInterrupted(cancellationToken);
                return;
            }

            if (outcome != HookOutcome.Completed)
            {
                RunGuarded(OnHideInstant);

                if (!IsCurrent(version))
                {
                    CompleteInterrupted(cancellationToken);
                    return;
                }
            }

            FinishTransition();

            IsVisible = false;
            gameObject.SetActive(false);

            RunGuarded(OnAfterHide);

            if (IsDestroyed)
            {
                return;
            }

            RunGuarded(NotifyAfterHide);

            if (outcome == HookOutcome.Cancelled && !IsDestroyed)
            {
                throw new OperationCanceledException(cancellationToken);
            }
        }

        protected virtual Task OnShowAsync(CancellationToken cancellationToken)
        {
            return Task.CompletedTask;
        }

        protected virtual Task OnHideAsync(CancellationToken cancellationToken)
        {
            return Task.CompletedTask;
        }

        protected virtual void OnShowInstant()
        {
        }

        protected virtual void OnHideInstant()
        {
        }

        protected virtual void OnBeforeShow()
        {
        }

        protected virtual void OnAfterShow()
        {
        }

        protected virtual void OnBeforeHide()
        {
        }

        protected virtual void OnAfterHide()
        {
        }

        internal virtual void NotifyBeforeShow()
        {
        }

        internal virtual void NotifyAfterShow()
        {
        }

        internal virtual void NotifyBeforeHide()
        {
        }

        internal virtual void NotifyAfterHide()
        {
        }

        private int BeginTransition(TransitionState transitionState, CancellationToken cancellationToken)
        {
            var transitionSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);

            DisposeTransitionSource();

            _transitionSource = transitionSource;
            _transitionState = transitionState;
            _transitionVersion++;

            return _transitionVersion;
        }

        private void FinishTransition()
        {
            _transitionState = TransitionState.None;
            DisposeTransitionSource();
        }

        private void AbandonTransition()
        {
            _transitionVersion++;
            _transitionState = TransitionState.None;

            try
            {
                _transitionSource?.Cancel();
            }
            catch (Exception exception)
            {
                Debug.LogException(exception, this);
            }

            DisposeTransitionSource();
        }

        private void DisposeTransitionSource()
        {
            _transitionSource?.Dispose();
            _transitionSource = null;
        }

        private void EndShowImmediately()
        {
            AbandonTransition();

            if (IsDestroyed)
            {
                return;
            }

            if (!gameObject.activeSelf)
            {
                gameObject.SetActive(true);
            }

            if (IsDestroyed)
            {
                return;
            }

            RunGuarded(OnShowInstant);

            if (IsDestroyed)
            {
                return;
            }

            RunGuarded(OnAfterShow);

            if (IsDestroyed)
            {
                return;
            }

            RunGuarded(NotifyAfterShow);
        }

        private void EndHideImmediately()
        {
            AbandonTransition();

            if (IsDestroyed)
            {
                return;
            }

            RunGuarded(OnHideInstant);

            if (IsDestroyed)
            {
                return;
            }

            IsVisible = false;
            gameObject.SetActive(false);

            if (IsDestroyed)
            {
                return;
            }

            RunGuarded(OnAfterHide);

            if (IsDestroyed)
            {
                return;
            }

            RunGuarded(NotifyAfterHide);
        }

        private bool IsCurrent(int version)
        {
            return !IsDestroyed && version == _transitionVersion;
        }

        private void CompleteInterrupted(CancellationToken cancellationToken)
        {
            if (!IsDestroyed && cancellationToken.IsCancellationRequested)
            {
                throw new OperationCanceledException(cancellationToken);
            }
        }

        private async Task<HookOutcome> AwaitAnimatedHookAsync(Func<CancellationToken, Task> hook,
            CancellationToken hookToken, CancellationToken cancellationToken)
        {
            try
            {
                await hook(hookToken);

                return HookOutcome.Completed;
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                return HookOutcome.Cancelled;
            }
            catch (OperationCanceledException)
            {
                return HookOutcome.Skipped;
            }
            catch (Exception exception)
            {
                if (!IsDestroyed)
                {
                    Debug.LogException(exception, this);
                }

                return HookOutcome.Skipped;
            }
        }

        private void RunGuarded(Action action)
        {
            try
            {
                action();
            }
            catch (Exception exception)
            {
                Debug.LogException(exception, this);
            }
        }

        protected virtual void OnDestroy()
        {
            _isDestroyed = true;

            AbandonTransition();
        }
    }
}
