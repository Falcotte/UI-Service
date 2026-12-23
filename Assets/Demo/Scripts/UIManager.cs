using AngryKoala.Services;
using UnityEngine;

namespace AngryKoala.UI.Demo
{
    public sealed class UIManager : MonoBehaviour
    {
        private IUIService _uiService;

        private const string _mainScreenKey = "Main";

        private void Start()
        {
            _uiService = ServiceLocator.Get<IUIService>();

            ShowMainScreen();
        }

        private async void ShowMainScreen()
        {
            await _uiService.ShowScreenAsync(_mainScreenKey);
        }
    }
}
