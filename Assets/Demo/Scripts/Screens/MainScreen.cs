using AngryKoala.Services;
using UnityEngine;

namespace AngryKoala.UI.Demo
{
    public sealed class MainScreen : FadeScreen
    {
        [SerializeField] private UIButton _openTestScreenButton;
        [SerializeField] private UIButton _openTestScreenWithSubscreenButton;

        private IUIService _uiService;

        private const string _testScreenKey = "TestScreen";
        private const string _testScreenWithSubscreenKey = "TestScreenWithSubscreen";
        private const string _testSubscreenKey = "TestSubscreen";

        private void OnEnable()
        {
            _openTestScreenButton.OnClickEvent.AddListener(OpenTestScreen);
            _openTestScreenWithSubscreenButton.OnClickEvent.AddListener(OpenTestScreenWithSubscreen);
        }

        private void OnDisable()
        {
            _openTestScreenButton.OnClickEvent.RemoveListener(OpenTestScreen);
            _openTestScreenWithSubscreenButton.OnClickEvent.RemoveListener(OpenTestScreenWithSubscreen);
        }

        private void Start()
        {
            _uiService = ServiceLocator.Get<IUIService>();
        }

        private async void OpenTestScreen()
        {
            await _uiService.ShowScreenAsync(_testScreenKey);
        }

        private async void OpenTestScreenWithSubscreen()
        {
            var screen = await _uiService.ShowScreenAsync(_testScreenWithSubscreenKey);

            if (screen == null)
            {
                return;
            }

            await _uiService.ShowSubscreenAsync(_testScreenWithSubscreenKey, _testSubscreenKey);
        }
    }
}
