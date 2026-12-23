using AngryKoala.Services;
using UnityEngine;

namespace AngryKoala.UI.Demo
{
    public sealed class TestScreen : FadeScreen
    {
        [SerializeField] private UIButton _closeButton;

        private IUIService _uiService;

        private void OnEnable()
        {
            _closeButton.OnClickEvent.AddListener(CloseScreen);
        }

        private void OnDisable()
        {
            _closeButton.OnClickEvent.RemoveListener(CloseScreen);
        }

        private void Start()
        {
            _uiService = ServiceLocator.Get<IUIService>();
        }

        private async void CloseScreen()
        {
            await _uiService.HideScreenAsync(ScreenKey);
        }
    }
}
