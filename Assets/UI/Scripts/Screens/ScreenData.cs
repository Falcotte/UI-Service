namespace AngryKoala.UI
{
    public readonly struct ScreenData
    {
        public string Key { get; }
        public string Address { get; }
        public IUIScreen Screen { get; }
        public bool IsLoading { get; }
        public bool IsVisible { get; }
        public string ParentKey { get; }

        internal ScreenData(string key, string address, IUIScreen screen, bool isLoading, bool isVisible,
            string parentKey)
        {
            Key = key;
            Address = address;
            Screen = screen;
            IsLoading = isLoading;
            IsVisible = isVisible;
            ParentKey = parentKey;
        }
    }
}
