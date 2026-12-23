using System.Threading;
using System.Threading.Tasks;
using DG.Tweening;

namespace AngryKoala.UI
{
    public static class DOTweenExtensions
    {
        /// <summary>
        /// Awaits completion or kill of the tween. Cancelling the token kills the tween and cancels the task.
        /// Call it last on the tween: a later OnComplete or OnKill replaces its callbacks and the task never completes.
        /// An inactive or already completed tween returns a completed task, even if the token is cancelled.
        /// </summary>
        public static Task AwaitCompletionAsync(this Tween tween, CancellationToken cancellationToken = default)
        {
            if (tween is not { active: true } || tween.IsComplete())
            {
                return Task.CompletedTask;
            }

            if (cancellationToken.IsCancellationRequested)
            {
                tween.Kill(false);

                return Task.FromCanceled(cancellationToken);
            }

            var taskCompletionSource =
                new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            var registration = default(CancellationTokenRegistration);
            var callerThreadId = Thread.CurrentThread.ManagedThreadId;
            var callerContext = SynchronizationContext.Current;

            tween.onComplete += Finish;
            tween.onKill += Finish;

            if (cancellationToken.CanBeCanceled)
            {
                registration = cancellationToken.Register(Cancel);
            }

            return taskCompletionSource.Task;

            void Finish()
            {
                registration.Dispose();
                taskCompletionSource.TrySetResult(true);
            }

            void Cancel()
            {
                taskCompletionSource.TrySetCanceled(cancellationToken);

                if (Thread.CurrentThread.ManagedThreadId == callerThreadId)
                {
                    KillTween();
                }
                else
                {
                    callerContext?.Post(_ => KillTween(), null);
                }
            }

            void KillTween()
            {
                if (tween.active)
                {
                    tween.Kill(false);
                }
            }
        }
    }
}
