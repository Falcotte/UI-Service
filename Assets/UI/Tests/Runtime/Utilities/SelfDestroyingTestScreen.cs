using System.Collections.Generic;
using UnityEngine;

namespace AngryKoala.UI.Tests
{
    public sealed class SelfDestroyingTestScreen : UIScreen
    {
        public List<string> Calls { get; } = new();

        public bool DestroyInBeforeShow { get; set; }
        public bool DestroyInHideInstant { get; set; }

        protected override void OnBeforeShow()
        {
            Calls.Add("OnBeforeShow");

            if (DestroyInBeforeShow)
            {
                DestroyImmediate(gameObject);
            }
        }

        protected override void OnShowInstant()
        {
            Calls.Add("OnShowInstant");
        }

        protected override void OnAfterShow()
        {
            Calls.Add("OnAfterShow");
        }

        protected override void OnBeforeHide()
        {
            Calls.Add("OnBeforeHide");
        }

        protected override void OnHideInstant()
        {
            Calls.Add("OnHideInstant");

            if (DestroyInHideInstant)
            {
                DestroyImmediate(gameObject);
            }
        }

        protected override void OnAfterHide()
        {
            Calls.Add("OnAfterHide");
        }
    }
}
