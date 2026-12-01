using System;
using UnityEngine;

namespace AngryKoala.UI
{
    public abstract class UIScreen : UIContainer, IUIScreen
    {
        public string ScreenKey { get; private set; }

        [SerializeField] private RectTransform _subscreenRoot;

        public Transform SubscreenRoot => _subscreenRoot;

        public event Action<IUIScreen> BeforeScreenShow;
        public event Action<IUIScreen> AfterScreenShow;
        public event Action<IUIScreen> BeforeScreenHide;
        public event Action<IUIScreen> AfterScreenHide;

        internal void Initialize(string screenKey)
        {
            if (string.IsNullOrWhiteSpace(screenKey))
            {
                throw new ArgumentException("Screen key cannot be null or whitespace.", nameof(screenKey));
            }

            ScreenKey = screenKey;
        }

        internal void SetSubscreenRoot(RectTransform subscreenRoot)
        {
            _subscreenRoot = subscreenRoot;
        }

        internal override void NotifyBeforeShow()
        {
            InvokeCallback(BeforeScreenShow);
        }

        internal override void NotifyAfterShow()
        {
            InvokeCallback(AfterScreenShow);
        }

        internal override void NotifyBeforeHide()
        {
            InvokeCallback(BeforeScreenHide);
        }

        internal override void NotifyAfterHide()
        {
            InvokeCallback(AfterScreenHide);
        }

        #region Utility

        private void InvokeCallback(Action<IUIScreen> callback)
        {
            if (callback == null)
            {
                return;
            }

            foreach (var handler in callback.GetInvocationList())
            {
                try
                {
                    ((Action<IUIScreen>)handler).Invoke(this);
                }
                catch (Exception exception)
                {
                    Debug.LogException(exception, this);
                }
            }
        }

        #endregion
    }
}
