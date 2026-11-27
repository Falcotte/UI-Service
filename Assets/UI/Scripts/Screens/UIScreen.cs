using System;
using System.Threading;
using System.Threading.Tasks;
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

        public void Initialize(string screenKey)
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

        public GameObject GetGameObject()
        {
            return gameObject;
        }

        protected override void OnBeforeShow()
        {
            InvokeCallback(BeforeScreenShow);
        }

        protected override void OnAfterShow()
        {
            InvokeCallback(AfterScreenShow);
        }

        protected override void OnBeforeHide()
        {
            InvokeCallback(BeforeScreenHide);
        }

        protected override void OnAfterHide()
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

            try
            {
                callback?.Invoke(this);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
            }
        }

        #endregion
    }
}