using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace AngryKoala.UI.Tests
{
    public sealed class TestScreen : UIScreen
    {
        public List<string> Calls { get; } = new();

        // Serialized, so that a value set on a template reaches the instances made from it.
        [field: SerializeField] public bool HoldShow { get; set; }
        [field: SerializeField] public bool HoldHide { get; set; }
        [field: SerializeField] public bool ThrowInShow { get; set; }
        [field: SerializeField] public bool ThrowInHide { get; set; }
        [field: SerializeField] public bool IgnoreCancellation { get; set; }

        private TaskCompletionSource<bool> _showSource;
        private TaskCompletionSource<bool> _hideSource;

        public void ReleaseShow()
        {
            _showSource?.TrySetResult(true);
        }

        public void ReleaseHide()
        {
            _hideSource?.TrySetResult(true);
        }

        protected override void OnBeforeShow()
        {
            Calls.Add("OnBeforeShow");
            base.OnBeforeShow();
        }

        protected override Task OnShowAsync(CancellationToken cancellationToken)
        {
            Calls.Add("OnShowAsync");

            if (ThrowInShow)
            {
                throw new InvalidOperationException("Test show failure");
            }

            if (!HoldShow)
            {
                return Task.CompletedTask;
            }

            _showSource = new TaskCompletionSource<bool>();

            return HoldUntilReleased(_showSource, cancellationToken);
        }

        protected override void OnShowInstant()
        {
            Calls.Add("OnShowInstant");
        }

        protected override void OnAfterShow()
        {
            Calls.Add("OnAfterShow");
            base.OnAfterShow();
        }

        protected override void OnBeforeHide()
        {
            Calls.Add("OnBeforeHide");
            base.OnBeforeHide();
        }

        protected override Task OnHideAsync(CancellationToken cancellationToken)
        {
            Calls.Add("OnHideAsync");

            if (ThrowInHide)
            {
                throw new InvalidOperationException("Test hide failure");
            }

            if (!HoldHide)
            {
                return Task.CompletedTask;
            }

            _hideSource = new TaskCompletionSource<bool>();

            return HoldUntilReleased(_hideSource, cancellationToken);
        }

        protected override void OnHideInstant()
        {
            Calls.Add("OnHideInstant");
        }

        protected override void OnAfterHide()
        {
            Calls.Add("OnAfterHide");
            base.OnAfterHide();
        }

        private Task HoldUntilReleased(TaskCompletionSource<bool> source, CancellationToken cancellationToken)
        {
            if (!IgnoreCancellation)
            {
                cancellationToken.Register(() => source.TrySetCanceled(cancellationToken));
            }

            return source.Task;
        }
    }
}
