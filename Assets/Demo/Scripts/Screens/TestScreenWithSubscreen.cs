using AngryKoala.Services;
using UnityEngine;

namespace AngryKoala.UI.Demo
{
    public sealed class TestScreenWithSubscreen : FadeScreen
    {
        [SerializeField] private UIButton _openSubscreenButton;
        [SerializeField] private UIButton _closeSubscreenButton;

        [SerializeField] private UIButton _closeButton;

        private IUIService _uiService;

        private const string _testSubscreenKey = "TestSubscreen";

        private void OnEnable()
        {
            _openSubscreenButton.OnClickEvent.AddListener(OpenSubscreen);
            _closeSubscreenButton.OnClickEvent.AddListener(CloseSubscreen);

            _closeButton.OnClickEvent.AddListener(CloseScreen);
        }

        private void OnDisable()
        {
            _openSubscreenButton.OnClickEvent.RemoveListener(OpenSubscreen);
            _closeSubscreenButton.OnClickEvent.RemoveListener(CloseSubscreen);

            _closeButton.OnClickEvent.RemoveListener(CloseScreen);
        }

        private void Start()
        {
            _uiService = ServiceLocator.Get<IUIService>();
        }

        private async void OpenSubscreen()
        {
            await _uiService.ShowSubscreenAsync(ScreenKey, _testSubscreenKey);
        }

        private async void CloseSubscreen()
        {
            await _uiService.HideSubscreenAsync(ScreenKey);
        }

        private async void CloseScreen()
        {
            await _uiService.HideScreenAsync(ScreenKey);
        }
    }
}
