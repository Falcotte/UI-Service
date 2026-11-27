using System;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace AngryKoala.UI
{
    public interface IUIScreen
    {
        string ScreenKey { get; }

        bool IsVisible { get; }

        event Action<IUIScreen> BeforeScreenShow;
        event Action<IUIScreen> AfterScreenShow;
        event Action<IUIScreen> BeforeScreenHide;
        event Action<IUIScreen> AfterScreenHide;

        void Initialize(string screenKey);

        Task ShowAsync(TransitionStyle transitionStyle = TransitionStyle.Animated,
            CancellationToken cancellationToken = default);

        Task HideAsync(TransitionStyle transitionStyle = TransitionStyle.Animated,
            CancellationToken cancellationToken = default);

        GameObject GetGameObject();
    }
}