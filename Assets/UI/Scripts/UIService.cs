using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AngryKoala.Services;
using UnityEngine;

namespace AngryKoala.UI
{
    public sealed class UIService : BaseService<IUIService>, IUIService
    {
        [SerializeField] private Canvas _activeCanvas;

        [SerializeField] private Transform _screenRoot;
        [SerializeField] private Transform _inactiveRoot;

        [SerializeField] private ScreenRegistry _screenRegistry;

        internal ScreenRegistry Registry => _screenRegistry;

        private readonly Dictionary<string, ScreenEntry> _entriesByScreenKey = new(StringComparer.Ordinal);
        private readonly Dictionary<string, PendingLoad> _pendingLoadsByScreenKey = new(StringComparer.Ordinal);
        private readonly Dictionary<string, string> _activeSubscreenKeysByParentKey = new(StringComparer.Ordinal);
        private readonly Dictionary<string, int> _screenHideCountsByScreenKey = new(StringComparer.Ordinal);
        private readonly Dictionary<string, int> _subscreenHideCountsByParentKey = new(StringComparer.Ordinal);

        private IScreenLoader _screenLoader = new AddressablesScreenLoader();

        private bool _isDestroyed;

        private bool IsDestroyed => _isDestroyed || this == null;

        private sealed class ScreenEntry
        {
            public string Key { get; }
            public string Address { get; }
            public UIScreen Screen { get; }
            public GameObject Instance { get; }
            public ScreenHideBehaviour? RequestedHideBehaviour { get; set; }

            public ScreenEntry(string key, string address, UIScreen screen, GameObject instance)
            {
                Key = key;
                Address = address;
                Screen = screen;
                Instance = instance;
            }
        }

        private enum ParentStatus
        {
            Showable,
            NotLoaded,
            NotVisible,
            NoSubscreenRoot
        }

        private sealed class PendingLoad
        {
            private readonly TaskCompletionSource<ScreenEntry> _completionSource = new();

            public string Address { get; }
            public Task<ScreenEntry> Completion => _completionSource.Task;
            public bool IsInvalidated { get; set; }

            public PendingLoad(string address)
            {
                Address = address;
            }

            public void Complete(ScreenEntry entry)
            {
                _completionSource.TrySetResult(entry);
            }
        }

        protected override void Awake()
        {
            base.Awake();

            if (ServiceLocator.TryGet<IUIService>(out var registeredService) &&
                !ReferenceEquals(registeredService, this))
            {
                Debug.LogError(
                    $"{nameof(UIService)} on '{name}' must not be used: another {nameof(UIService)} is registered.",
                    this);
            }

            ValidateReferences();
        }

        private void ValidateReferences()
        {
            if (_activeCanvas == null && _screenRoot == null)
            {
                Debug.LogError(
                    $"{nameof(UIService)} on '{name}' has neither an Active Canvas nor a Screen Root assigned.", this);
            }

            if (_screenRegistry == null)
            {
                Debug.LogError($"{nameof(UIService)} on '{name}' has no Screen Registry assigned.", this);
            }
        }

        internal void SetScreenLoader(IScreenLoader screenLoader)
        {
            _screenLoader = screenLoader ?? throw new ArgumentNullException(nameof(screenLoader));
        }

        internal void Configure(Canvas activeCanvas, Transform screenRoot, Transform inactiveRoot,
            ScreenRegistry screenRegistry)
        {
            _activeCanvas = activeCanvas;
            _screenRoot = screenRoot;
            _inactiveRoot = inactiveRoot;
            _screenRegistry = screenRegistry;
        }

        public Task<IUIScreen> LoadScreenAsync(string screenKey, CancellationToken cancellationToken = default)
        {
            return LoadScreenAsync<IUIScreen>(screenKey, cancellationToken);
        }

        public async Task<TScreen> LoadScreenAsync<TScreen>(string screenKey,
            CancellationToken cancellationToken = default) where TScreen : class, IUIScreen
        {
            ValidateRequest(screenKey, nameof(screenKey), cancellationToken);

            return await LoadScreenInternal<TScreen>(screenKey, cancellationToken);
        }

        public async Task UnloadScreenAsync(string screenKey, CancellationToken cancellationToken = default)
        {
            ValidateRequest(screenKey, nameof(screenKey), cancellationToken);

            await UnloadScreenInternal(screenKey);
        }

        public Task<TScreen> GetScreenAsync<TScreen>(string screenKey,
            CancellationToken cancellationToken = default) where TScreen : class, IUIScreen
        {
            return LoadScreenAsync<TScreen>(screenKey, cancellationToken);
        }

        public Task<IUIScreen> ShowScreenAsync(string screenKey,
            TransitionStyle transitionStyle = TransitionStyle.Animated, CancellationToken cancellationToken = default)
        {
            return ShowScreenAsync<IUIScreen>(screenKey, transitionStyle, cancellationToken);
        }

        public async Task<TScreen> ShowScreenAsync<TScreen>(string screenKey,
            TransitionStyle transitionStyle = TransitionStyle.Animated, CancellationToken cancellationToken = default)
            where TScreen : class, IUIScreen
        {
            ValidateRequest(screenKey, nameof(screenKey), cancellationToken);

            return await ShowScreenInternal<TScreen>(screenKey, transitionStyle, cancellationToken);
        }

        public async Task HideScreenAsync(string screenKey,
            ScreenHideBehaviour hideBehaviour = ScreenHideBehaviour.Deactivate,
            TransitionStyle transitionStyle = TransitionStyle.Animated,
            CancellationToken cancellationToken = default)
        {
            ValidateRequest(screenKey, nameof(screenKey), cancellationToken);

            await HideScreenInternal(screenKey, hideBehaviour, transitionStyle, cancellationToken);
        }

        public async Task<IUIScreen> ShowSubscreenAsync(string parentScreenKey, string subscreenScreenKey,
            TransitionStyle transitionStyle = TransitionStyle.Animated,
            CancellationToken cancellationToken = default)
        {
            ValidateRequest(parentScreenKey, nameof(parentScreenKey), cancellationToken);
            ValidateRequest(subscreenScreenKey, nameof(subscreenScreenKey), cancellationToken);

            if (string.Equals(parentScreenKey, subscreenScreenKey, StringComparison.Ordinal))
            {
                throw new ArgumentException("A screen cannot be its own subscreen.", nameof(subscreenScreenKey));
            }

            return await ShowSubscreenInternal(parentScreenKey, subscreenScreenKey, transitionStyle,
                cancellationToken);
        }

        public async Task HideSubscreenAsync(string parentScreenKey,
            ScreenHideBehaviour hideBehaviour = ScreenHideBehaviour.Deactivate,
            TransitionStyle transitionStyle = TransitionStyle.Animated,
            CancellationToken cancellationToken = default)
        {
            ValidateRequest(parentScreenKey, nameof(parentScreenKey), cancellationToken);

            await HideSubscreenInternal(parentScreenKey, hideBehaviour, transitionStyle, cancellationToken);
        }

        public void GetData(List<ScreenData> results)
        {
            if (results == null)
            {
                throw new ArgumentNullException(nameof(results));
            }

            results.Clear();

            foreach (var entry in _entriesByScreenKey.Values)
            {
                if (entry.Screen == null || entry.Instance == null)
                {
                    continue;
                }

                results.Add(new ScreenData(entry.Key, entry.Address, entry.Screen, false, entry.Screen.IsVisible,
                    FindParentKey(entry.Key)));
            }

            foreach (var pair in _pendingLoadsByScreenKey)
            {
                results.Add(new ScreenData(pair.Key, pair.Value.Address, null, true, false, null));
            }

            SortByKey(results);
        }

        #region Internal Methods

        private async Task<TScreen> LoadScreenInternal<TScreen>(string screenKey,
            CancellationToken cancellationToken) where TScreen : class, IUIScreen
        {
            var entry = await LoadEntryAsync(screenKey, cancellationToken);

            return entry == null ? null : GetTypedScreen<TScreen>(entry);
        }

        private async Task UnloadScreenInternal(string screenKey)
        {
            if (IsDestroyed)
            {
                return;
            }

            RegisterHideRequest(_screenHideCountsByScreenKey, screenKey);

            if (!TryGetEntry(screenKey, out var entry))
            {
                if (_pendingLoadsByScreenKey.Remove(screenKey, out var pendingLoad))
                {
                    pendingLoad.IsInvalidated = true;
                }

                return;
            }

            ClearSubscreenTracking(screenKey);

            if (entry.Screen.IsVisible)
            {
                await entry.Screen.HideAsync(TransitionStyle.Instant);
            }

            if (!IsCurrent(entry))
            {
                return;
            }

            if (_activeSubscreenKeysByParentKey.Remove(screenKey, out var subscreenKey))
            {
                await UnloadScreenInternal(subscreenKey);

                if (!IsCurrent(entry))
                {
                    return;
                }
            }

            ReleaseEntry(entry);
        }

        private async Task<TScreen> ShowScreenInternal<TScreen>(string screenKey, TransitionStyle transitionStyle,
            CancellationToken cancellationToken) where TScreen : class, IUIScreen
        {
            if (IsDestroyed)
            {
                return null;
            }

            if (GetActiveRoot() == null)
            {
                Debug.LogError(
                    $"Cannot show screen '{screenKey}': neither a Screen Root nor an Active Canvas is assigned.",
                    this);
                return null;
            }

            var hideCount = GetHideCount(_screenHideCountsByScreenKey, screenKey);
            var entry = await LoadEntryAsync(screenKey, cancellationToken);

            if (entry == null)
            {
                return null;
            }

            var screen = GetTypedScreen<TScreen>(entry);
            var activeRoot = GetActiveRoot();

            if (screen == null || activeRoot == null)
            {
                return null;
            }

            if (hideCount != GetHideCount(_screenHideCountsByScreenKey, screenKey))
            {
                return screen;
            }

            ClearSubscreenTracking(screenKey);

            await ShowEntryAsync(entry, activeRoot, transitionStyle, cancellationToken);

            return IsDestroyed || entry.Screen == null ? null : screen;
        }

        private async Task HideScreenInternal(string screenKey, ScreenHideBehaviour hideBehaviour,
            TransitionStyle transitionStyle, CancellationToken cancellationToken)
        {
            if (IsDestroyed)
            {
                return;
            }

            RegisterHideRequest(_screenHideCountsByScreenKey, screenKey);

            if (!TryGetEntry(screenKey, out var entry))
            {
                return;
            }

            ClearSubscreenTracking(screenKey);

            if (entry.RequestedHideBehaviour != ScreenHideBehaviour.Unload)
            {
                entry.RequestedHideBehaviour = hideBehaviour;
            }

            try
            {
                await entry.Screen.HideAsync(transitionStyle, cancellationToken);
            }
            finally
            {
                await CompleteHideAsync(entry);
            }
        }

        private async Task<IUIScreen> ShowSubscreenInternal(string parentKey, string subscreenKey,
            TransitionStyle transitionStyle, CancellationToken cancellationToken)
        {
            if (IsDestroyed || !TryGetShowableParent(parentKey, subscreenKey, out _))
            {
                return null;
            }

            var screenHideCount = GetHideCount(_screenHideCountsByScreenKey, subscreenKey);
            var subscreenHideCount = GetHideCount(_subscreenHideCountsByParentKey, parentKey);

            var subscreenEntry = await LoadEntryAsync(subscreenKey, cancellationToken);

            if (subscreenEntry == null)
            {
                return null;
            }

            if (GetParentStatus(parentKey, out var parentEntry) != ParentStatus.Showable)
            {
                return subscreenEntry.Screen;
            }

            if (parentEntry.Instance.transform.IsChildOf(subscreenEntry.Instance.transform))
            {
                Debug.LogError(
                    $"Cannot show subscreen '{subscreenKey}': screen '{parentKey}' is inside it.", this);
                return null;
            }

            if (screenHideCount != GetHideCount(_screenHideCountsByScreenKey, subscreenKey) ||
                subscreenHideCount != GetHideCount(_subscreenHideCountsByParentKey, parentKey))
            {
                return subscreenEntry.Screen;
            }

            while (_activeSubscreenKeysByParentKey.TryGetValue(parentKey, out var trackedSubscreenKey) &&
                   !string.Equals(trackedSubscreenKey, subscreenKey, StringComparison.Ordinal))
            {
                _activeSubscreenKeysByParentKey.Remove(parentKey);

                await HideScreenInternal(trackedSubscreenKey, ScreenHideBehaviour.Deactivate,
                    TransitionStyle.Instant, CancellationToken.None);

                if (!IsCurrent(subscreenEntry))
                {
                    return null;
                }

                if (GetParentStatus(parentKey, out parentEntry) != ParentStatus.Showable)
                {
                    return subscreenEntry.Screen;
                }
            }

            ClearSubscreenTracking(subscreenKey);
            _activeSubscreenKeysByParentKey[parentKey] = subscreenKey;

            await ShowEntryAsync(subscreenEntry, parentEntry.Screen.SubscreenRoot, transitionStyle,
                cancellationToken);

            return IsDestroyed || subscreenEntry.Screen == null ? null : subscreenEntry.Screen;
        }

        private Task HideSubscreenInternal(string parentKey, ScreenHideBehaviour hideBehaviour,
            TransitionStyle transitionStyle, CancellationToken cancellationToken)
        {
            if (IsDestroyed)
            {
                return Task.CompletedTask;
            }

            RegisterHideRequest(_subscreenHideCountsByParentKey, parentKey);

            if (!_activeSubscreenKeysByParentKey.Remove(parentKey, out var subscreenKey))
            {
                return Task.CompletedTask;
            }

            return HideScreenInternal(subscreenKey, hideBehaviour, transitionStyle, cancellationToken);
        }

        #endregion

        private async Task<ScreenEntry> LoadEntryAsync(string screenKey, CancellationToken cancellationToken)
        {
            if (IsDestroyed)
            {
                return null;
            }

            if (TryGetEntry(screenKey, out var loadedEntry))
            {
                return loadedEntry;
            }

            if (!_pendingLoadsByScreenKey.TryGetValue(screenKey, out var pendingLoad) &&
                !TryStartLoad(screenKey, out pendingLoad))
            {
                return null;
            }

            var entry = await WaitAsync(pendingLoad.Completion, cancellationToken);

            cancellationToken.ThrowIfCancellationRequested();

            if (entry == null || !IsCurrent(entry))
            {
                return null;
            }

            return entry;
        }

        private bool TryStartLoad(string screenKey, out PendingLoad pendingLoad)
        {
            pendingLoad = null;

            if (_screenRegistry == null)
            {
                Debug.LogError($"Cannot load screen '{screenKey}': no Screen Registry is assigned.", this);
                return false;
            }

            if (!_screenRegistry.TryGetAddress(screenKey, out var address))
            {
                Debug.LogError($"No screen is registered under the key '{screenKey}'.", this);
                return false;
            }

            if (string.IsNullOrWhiteSpace(address))
            {
                Debug.LogError($"The screen '{screenKey}' is registered without an address.", this);
                return false;
            }

            var parent = _inactiveRoot != null ? _inactiveRoot : GetActiveRoot();

            if (parent == null)
            {
                Debug.LogError(
                    $"Cannot load screen '{screenKey}': neither a Screen Root nor an Active Canvas is assigned.",
                    this);
                return false;
            }

            pendingLoad = new PendingLoad(address);
            _pendingLoadsByScreenKey[screenKey] = pendingLoad;

            _ = RunLoadAsync(screenKey, address, parent, pendingLoad);

            return true;
        }

        private async Task RunLoadAsync(string screenKey, string address, Transform parent, PendingLoad pendingLoad)
        {
            ScreenEntry entry = null;

            try
            {
                entry = await InstantiateEntryAsync(screenKey, address, parent, pendingLoad);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception, this);
            }

            if (_pendingLoadsByScreenKey.TryGetValue(screenKey, out var currentLoad) &&
                ReferenceEquals(currentLoad, pendingLoad))
            {
                _pendingLoadsByScreenKey.Remove(screenKey);
            }

            pendingLoad.Complete(entry);
        }

        private async Task<ScreenEntry> InstantiateEntryAsync(string screenKey, string address, Transform parent,
            PendingLoad pendingLoad)
        {
            GameObject instance = null;
            Exception loaderException = null;

            try
            {
                instance = await _screenLoader.InstantiateAsync(address, parent);
            }
            catch (Exception exception)
            {
                loaderException = exception;
            }

            if (_pendingLoadsByScreenKey.TryGetValue(screenKey, out var currentLoad) &&
                ReferenceEquals(currentLoad, pendingLoad))
            {
                _pendingLoadsByScreenKey.Remove(screenKey);
            }

            if (IsDestroyed || pendingLoad.IsInvalidated)
            {
                if (instance != null)
                {
                    ReleaseInstance(instance);
                }

                return null;
            }

            if (loaderException != null)
            {
                Debug.LogError(
                    $"Screen '{screenKey}' could not be loaded (address '{address}'): {loaderException.Message}",
                    this);
                return null;
            }

            if (instance == null)
            {
                Debug.LogError($"Screen '{screenKey}' could not be loaded (address '{address}').", this);
                return null;
            }

            instance.SetActive(false);

            var screen = instance.GetComponentInChildren<UIScreen>(true);

            if (screen == null)
            {
                Debug.LogError($"Screen '{screenKey}' (address '{address}') has no UIScreen component.", this);
                ReleaseInstance(instance);
                return null;
            }

            if (screen.gameObject != instance)
            {
                screen.gameObject.SetActive(false);
            }

            screen.Initialize(screenKey);

            var entry = new ScreenEntry(screenKey, address, screen, instance);
            _entriesByScreenKey[screenKey] = entry;

            return entry;
        }

        private bool TryGetEntry(string screenKey, out ScreenEntry entry)
        {
            if (!_entriesByScreenKey.TryGetValue(screenKey, out entry))
            {
                return false;
            }

            if (entry.Screen != null && entry.Instance != null)
            {
                return true;
            }

            ReleaseEntry(entry);
            entry = null;

            return false;
        }

        private bool IsCurrent(ScreenEntry entry)
        {
            return !IsDestroyed && TryGetEntry(entry.Key, out var currentEntry) &&
                   ReferenceEquals(currentEntry, entry);
        }

        private TScreen GetTypedScreen<TScreen>(ScreenEntry entry) where TScreen : class, IUIScreen
        {
            if (entry.Screen is TScreen typedScreen)
            {
                return typedScreen;
            }

            Debug.LogError(
                $"Screen '{entry.Key}' is a {entry.Screen.GetType().Name}, not a {typeof(TScreen).Name}.", this);

            return null;
        }

        private bool TryGetShowableParent(string parentKey, string subscreenKey, out ScreenEntry parentEntry)
        {
            var parentStatus = GetParentStatus(parentKey, out parentEntry);

            switch (parentStatus)
            {
                case ParentStatus.NotLoaded:
                    Debug.LogError(
                        $"Cannot show subscreen '{subscreenKey}': screen '{parentKey}' is not loaded.", this);
                    break;

                case ParentStatus.NotVisible:
                    Debug.LogError(
                        $"Cannot show subscreen '{subscreenKey}': screen '{parentKey}' is not visible.", this);
                    break;

                case ParentStatus.NoSubscreenRoot:
                    Debug.LogError(
                        $"Cannot show subscreen '{subscreenKey}': screen '{parentKey}' has no Subscreen Root.", this);
                    break;
            }

            return parentStatus == ParentStatus.Showable;
        }

        private ParentStatus GetParentStatus(string parentKey, out ScreenEntry parentEntry)
        {
            if (!TryGetEntry(parentKey, out parentEntry))
            {
                return ParentStatus.NotLoaded;
            }

            if (!parentEntry.Screen.IsVisible)
            {
                return ParentStatus.NotVisible;
            }

            return parentEntry.Screen.SubscreenRoot == null ? ParentStatus.NoSubscreenRoot : ParentStatus.Showable;
        }

        private Task ShowEntryAsync(ScreenEntry entry, Transform parent, TransitionStyle transitionStyle,
            CancellationToken cancellationToken)
        {
            entry.RequestedHideBehaviour = null;

            if (entry.Instance.transform.parent != parent)
            {
                entry.Instance.transform.SetParent(parent, false);
            }

            if (entry.Instance != entry.Screen.gameObject)
            {
                entry.Instance.SetActive(true);
            }

            return entry.Screen.ShowAsync(transitionStyle, cancellationToken);
        }

        private async Task CompleteHideAsync(ScreenEntry entry)
        {
            if (!IsCurrent(entry) || entry.Screen.IsVisible)
            {
                return;
            }

            var hideBehaviour = entry.RequestedHideBehaviour ?? ScreenHideBehaviour.Deactivate;
            entry.RequestedHideBehaviour = null;

            await HideSubscreenInternal(entry.Key, hideBehaviour, TransitionStyle.Instant, CancellationToken.None);

            if (!IsCurrent(entry) || entry.Screen.IsVisible)
            {
                return;
            }

            switch (hideBehaviour)
            {
                case ScreenHideBehaviour.Deactivate:
                    DeactivateEntry(entry);
                    break;

                case ScreenHideBehaviour.Unload:
                    ReleaseEntry(entry);
                    break;
            }
        }

        private void DeactivateEntry(ScreenEntry entry)
        {
            entry.Instance.SetActive(false);

            if (_inactiveRoot != null)
            {
                entry.Instance.transform.SetParent(_inactiveRoot, false);
            }
        }

        private void ReleaseEntry(ScreenEntry entry)
        {
            var childEntries = new List<ScreenEntry>();

            if (entry.Instance != null)
            {
                foreach (var otherEntry in _entriesByScreenKey.Values)
                {
                    if (!ReferenceEquals(otherEntry, entry) && otherEntry.Instance != null &&
                        otherEntry.Instance.transform.IsChildOf(entry.Instance.transform))
                    {
                        childEntries.Add(otherEntry);
                    }
                }
            }

            if (_entriesByScreenKey.TryGetValue(entry.Key, out var currentEntry) &&
                ReferenceEquals(currentEntry, entry))
            {
                _entriesByScreenKey.Remove(entry.Key);
            }

            _activeSubscreenKeysByParentKey.Remove(entry.Key);
            ClearSubscreenTracking(entry.Key);

            ReleaseInstance(entry.Instance);

            foreach (var childEntry in childEntries)
            {
                if (_entriesByScreenKey.TryGetValue(childEntry.Key, out currentEntry) &&
                    ReferenceEquals(currentEntry, childEntry))
                {
                    ReleaseEntry(childEntry);
                }
            }
        }

        private void ReleaseInstance(GameObject instance)
        {
            try
            {
                _screenLoader.Release(instance);
            }
            catch (Exception exception)
            {
                Debug.LogError("A screen instance could not be released.", this);
                Debug.LogException(exception, this);
            }
        }

        private void ClearSubscreenTracking(string subscreenKey)
        {
            var parentKey = FindParentKey(subscreenKey);

            if (parentKey != null)
            {
                _activeSubscreenKeysByParentKey.Remove(parentKey);
            }
        }

        private string FindParentKey(string subscreenKey)
        {
            foreach (var pair in _activeSubscreenKeysByParentKey)
            {
                if (string.Equals(pair.Value, subscreenKey, StringComparison.Ordinal))
                {
                    return pair.Key;
                }
            }

            return null;
        }

        private Transform GetActiveRoot()
        {
            if (_screenRoot != null)
            {
                return _screenRoot;
            }

            return _activeCanvas != null ? _activeCanvas.transform : null;
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();

            _isDestroyed = true;

            foreach (var pendingLoad in _pendingLoadsByScreenKey.Values)
            {
                pendingLoad.IsInvalidated = true;
            }

            var entries = new List<ScreenEntry>(_entriesByScreenKey.Values);

            _pendingLoadsByScreenKey.Clear();
            _entriesByScreenKey.Clear();
            _activeSubscreenKeysByParentKey.Clear();

            foreach (var entry in entries)
            {
                ReleaseInstance(entry.Instance);
            }
        }

        #region Utility

        private static void SortByKey(List<ScreenData> results)
        {
            for (var index = 1; index < results.Count; index++)
            {
                var item = results[index];
                var position = index - 1;

                while (position >= 0 && CompareData(results[position], item) > 0)
                {
                    results[position + 1] = results[position];
                    position--;
                }

                results[position + 1] = item;
            }
        }

        private static int CompareData(ScreenData first, ScreenData second)
        {
            var keyComparison = string.CompareOrdinal(first.Key, second.Key);

            if (keyComparison != 0)
            {
                return keyComparison;
            }

            return first.IsLoading.CompareTo(second.IsLoading);
        }

        private static int GetHideCount(Dictionary<string, int> hideCounts, string key)
        {
            return hideCounts.TryGetValue(key, out var hideCount) ? hideCount : 0;
        }

        private static void RegisterHideRequest(Dictionary<string, int> hideCounts, string key)
        {
            hideCounts[key] = GetHideCount(hideCounts, key) + 1;
        }

        private static Task<TResult> WaitAsync<TResult>(Task<TResult> task, CancellationToken cancellationToken)
        {
            if (task.IsCompleted || !cancellationToken.CanBeCanceled)
            {
                return task;
            }

            return WaitUntilCancelledAsync(task, cancellationToken);
        }

        private static async Task<TResult> WaitUntilCancelledAsync<TResult>(Task<TResult> task,
            CancellationToken cancellationToken)
        {
            var cancellationSource = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);

            using (cancellationToken.Register(
                       static state => ((TaskCompletionSource<bool>)state).TrySetResult(true), cancellationSource))
            {
                var completedTask = await Task.WhenAny(task, cancellationSource.Task);

                if (!ReferenceEquals(completedTask, task))
                {
                    cancellationToken.ThrowIfCancellationRequested();
                }

                return await task;
            }
        }

        private static void ValidateRequest(string key, string parameterName, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(key))
            {
                throw new ArgumentException("Screen key cannot be null or whitespace.", parameterName);
            }

            cancellationToken.ThrowIfCancellationRequested();
        }

        #endregion
    }
}
