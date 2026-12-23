namespace AngryKoala.UI.Tests
{
    public sealed class HideOnEnableTestScreen : UIScreen
    {
        public bool HideOnEnable { get; set; }

        private void OnEnable()
        {
            if (HideOnEnable)
            {
                _ = HideAsync(TransitionStyle.Instant);
            }
        }
    }
}
