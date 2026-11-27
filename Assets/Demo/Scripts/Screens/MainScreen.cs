using System;
using AngryKoala.Services;
using AngryKoala.UI;
using UnityEngine;

public class MainScreen : UIScreen
{
    [SerializeField] private UIButton _openTestScreenButton;
    [SerializeField] private UIButton _openTestScreenWithSubscreenButton;

    private IUIService _uiService;

    private void OnEnable()
    {
        _uiService = ServiceLocator.Get<IUIService>();

        _openTestScreenButton.OnClickEvent.AddListener(OpenTestScreen);
        _openTestScreenWithSubscreenButton.OnClickEvent.AddListener(OpenTestScreenWithSubscreen);
    }

    private void OnDisable()
    {
        _openTestScreenButton.OnClickEvent.RemoveListener(OpenTestScreen);
        _openTestScreenWithSubscreenButton.OnClickEvent.RemoveListener(OpenTestScreenWithSubscreen);
    }

    private async void OpenTestScreen()
    {
        try
        {
            await _uiService.ShowScreenAsync("TestScreen");
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
        }
    }

    private async void OpenTestScreenWithSubscreen()
    {
        try
        {
            await _uiService.ShowScreenAsync("TestScreenWithSubscreen");
            await _uiService.ShowSubscreenAsync("TestScreenWithSubscreen", "TestSubscreen");
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
        }
    }
}