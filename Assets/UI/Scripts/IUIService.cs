using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AngryKoala.Services;

namespace AngryKoala.UI
{
    public interface IUIService : IService
    {
        Task<IUIScreen> LoadScreenAsync(string screenKey, CancellationToken cancellationToken = default);

        Task<TScreen> LoadScreenAsync<TScreen>(string screenKey, CancellationToken cancellationToken = default)
            where TScreen : class, IUIScreen;

        Task UnloadScreenAsync(string screenKey, CancellationToken cancellationToken = default);

        Task<TScreen> GetScreenAsync<TScreen>(string screenKey, CancellationToken cancellationToken = default)
            where TScreen : class, IUIScreen;

        Task<IUIScreen> ShowScreenAsync(string screenKey, TransitionStyle transitionStyle = TransitionStyle.Animated,
            CancellationToken cancellationToken = default);

        Task<TScreen> ShowScreenAsync<TScreen>(string screenKey,
            TransitionStyle transitionStyle = TransitionStyle.Animated, CancellationToken cancellationToken = default)
            where TScreen : class, IUIScreen;

        Task HideScreenAsync(string screenKey, ScreenHideBehaviour hideBehaviour = ScreenHideBehaviour.Deactivate,
            TransitionStyle transitionStyle = TransitionStyle.Animated, CancellationToken cancellationToken = default);

        Task<IUIScreen> ShowSubscreenAsync(string parentScreenKey, string subscreenScreenKey,
            TransitionStyle transitionStyle = TransitionStyle.Animated, CancellationToken cancellationToken = default);

        Task HideSubscreenAsync(string parentScreenKey, ScreenHideBehaviour hideBehaviour = ScreenHideBehaviour.Deactivate,
            TransitionStyle transitionStyle = TransitionStyle.Animated, CancellationToken cancellationToken = default);

        /// <summary>Fills the list with one item per loaded or loading screen, sorted by key; Screen is null while a screen is loading.</summary>
        void GetData(List<ScreenData> results);
    }
}