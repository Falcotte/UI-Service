using System;
using AngryKoala.Services;
using AngryKoala.UI;
using UnityEngine;

public class TestScreenWithSubscreen : UIScreen
{
    [SerializeField] private UIButton _openSubscreenButton;
    [SerializeField] private UIButton _closeSubscreenButton;

    [SerializeField] private UIButton _closeButton;

    private IUIService _uiService;

    private void OnEnable()
    {
        _uiService = ServiceLocator.Get<IUIService>();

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

    private async void OpenSubscreen()
    {
        try
        {
            await _uiService.ShowSubscreenAsync(ScreenKey, "TestSubscreen");
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
        }
    }

    private async void CloseSubscreen()
    {
        try
        {
            await _uiService.HideSubscreenAsync("TestSubscreen");
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
        }
    }

    private async void CloseScreen()
    {
        try
        {
            await _uiService.HideScreenAsync(ScreenKey);
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
        }
    }
}