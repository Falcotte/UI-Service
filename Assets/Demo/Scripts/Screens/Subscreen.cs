using System;
using AngryKoala.Services;
using AngryKoala.UI;
using UnityEngine;

public class Subscreen : UIScreen
{
    [SerializeField] private UIButton _closeButton;

    private IUIService _uiService;

    private void OnEnable()
    {
        _uiService = ServiceLocator.Get<IUIService>();

        _closeButton.OnClickEvent.AddListener(CloseScreen);
    }

    private void OnDisable()
    {
        _closeButton.OnClickEvent.RemoveListener(CloseScreen);
    }

    private async void CloseScreen()
    {
        try
        {
            await _uiService.HideSubscreenAsync(ScreenKey);
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
        }
    }
}