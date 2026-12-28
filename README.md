# Angry Koala UI

A screen service for Unity uGUI. Screens and subscreens are loaded through Addressables by key, shown and hidden with awaitable transitions, and each screen can run its own animations. The module also has a button with DOTween press feedback and a slider prefab for progress and loading bars. It depends on the Services module to find the service.

**Use it for**

- Menus, HUDs and popups that are Addressable prefabs and are opened by a key from code.
- Screens that show a subscreen inside a parent, for example a settings screen with a tab panel.

**Do not use it for**

- Scenes. Load and unload scenes with Unity or Addressables directly.
- UI Toolkit. The module works on uGUI canvases only.

<a id="what-it-needs"></a>

## Requirements

- Unity 6000.3 or later, as declared in `package.json`.
- The Services module, `com.angrykoala.services` 2.0.0, listed in the project's `manifest.json`.
- Addressables, `com.unity.addressables` (2.7.4 in `package.json`), and uGUI, `com.unity.ugui` (2.0.0 in `package.json`). Both come from the Unity registry.
- DOTween, installed separately in the project (see Install).
- Tests need `com.unity.test-framework`. To run the module's tests from an installed copy, list `com.angrykoala.ui` under `testables` in the project's `manifest.json`.

## Install

Add the package to the project's `Packages/manifest.json`. The Services module must be listed too:

```json
"com.angrykoala.ui": "https://github.com/Falcotte/UI-Service.git?path=/Assets/UI#v1.2.0",
"com.angrykoala.services": "https://github.com/Falcotte/Service-Locator.git?path=/Assets/Services#v2.0.1"
```

Unity does not resolve git dependencies between packages. Each AngryKoala module must be listed in the project's own `manifest.json`. Addressables and uGUI come from the Unity registry through the package's dependencies.

**DOTween is required.** The project must contain DOTween (the free version, `DOTween.dll`). It is not a package dependency and is not installed by this module. The module uses only API that is in `DOTween.dll`, so the DOTween Modules setup is not needed. Without DOTween the package does not compile (`DG` is not found). If your own assembly definition uses Override References, add `DOTween.dll` to it next to `AngryKoala.UI` and `AngryKoala.Services`.

**The namespace.** The module's namespace is `AngryKoala.UI`. Inside any namespace under `AngryKoala`, the bare name `UI` means this module, not `UnityEngine.UI`. `using UnityEngine.UI;` still works; only a qualified `UI.Image` would not.

## Public interface

```csharp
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

    // Fills the list with one item per loaded or loading screen, sorted by key; Screen is null while a screen is loading.
    void GetData(List<ScreenData> results);
}

public interface IUIScreen
{
    string ScreenKey { get; }

    bool IsVisible { get; }

    event Action<IUIScreen> BeforeScreenShow;
    event Action<IUIScreen> AfterScreenShow;
    event Action<IUIScreen> BeforeScreenHide;
    event Action<IUIScreen> AfterScreenHide;

    Task ShowAsync(TransitionStyle transitionStyle = TransitionStyle.Animated,
        CancellationToken cancellationToken = default);

    Task HideAsync(TransitionStyle transitionStyle = TransitionStyle.Animated,
        CancellationToken cancellationToken = default);
}

public enum TransitionStyle { Animated, Instant }

public enum ScreenHideBehaviour { Deactivate, Unload }
```

`UIService` is the component that implements `IUIService`. Put one in the scene. `ScreenData` is the struct that `GetData` fills. It has `Key`, `Address`, `Screen`, `IsLoading`, `IsVisible` and `ParentKey`.

`ScreenRegistry` is the asset that maps keys to addresses. It has `TryGetAddress(string screenKey, out string address)` and `GetRegistrations()`. Its rows are `ScreenRegistration` values with a `Key` and an `Address`.

### Screens

```csharp
public abstract class UIScreen : UIContainer, IUIScreen
{
    public string ScreenKey { get; }
    public Transform SubscreenRoot { get; }

    // Raised around each show and hide, from the screen itself.
    public event Action<IUIScreen> BeforeScreenShow;
    public event Action<IUIScreen> AfterScreenShow;
    public event Action<IUIScreen> BeforeScreenHide;
    public event Action<IUIScreen> AfterScreenHide;
}

public abstract class UIContainer : MonoBehaviour
{
    public bool IsVisible { get; }

    public Task ShowAsync(TransitionStyle transitionStyle = TransitionStyle.Animated,
        CancellationToken cancellationToken = default);

    public Task HideAsync(TransitionStyle transitionStyle = TransitionStyle.Animated,
        CancellationToken cancellationToken = default);

    // Hooks, called in this order on show: OnBeforeShow, OnShowAsync or OnShowInstant, OnAfterShow.
    // On hide: OnBeforeHide, OnHideAsync or OnHideInstant, OnAfterHide.
    protected virtual void OnBeforeShow();
    protected virtual Task OnShowAsync(CancellationToken cancellationToken);
    protected virtual void OnShowInstant();
    protected virtual void OnAfterShow();
    protected virtual void OnBeforeHide();
    protected virtual Task OnHideAsync(CancellationToken cancellationToken);
    protected virtual void OnHideInstant();
    protected virtual void OnAfterHide();
}
```

`UIScreen` is the base of a screen. `UIContainer` is its base class. A screen has a `UIScreen` component on its root or on one of its children.

### Button

```csharp
public sealed class UIButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerEnterHandler,
    IPointerExitHandler
{
    public UnityEvent OnPointerDownEvent;
    public UnityEvent OnPointerUpEvent;
    public UnityEvent OnClickEvent;

    public bool IsClickable { get; }

    public void SetInitialTransformValues();
    public void ResetTransformValues();
    public void EnableButton();
    public void DisableButton();
}
```

### Tweens

```csharp
public static class DOTweenExtensions
{
    // Completes when the tween completes or is killed. Cancelling the token kills the tween and cancels the task.
    // It must be the last call on the tween: a later OnComplete or OnKill replaces its callbacks.
    public static Task AwaitCompletionAsync(this Tween tween, CancellationToken cancellationToken = default);
}
```

<a id="setup"></a>

## Scene setup

1. Add a `UIService` component to a GameObject in the scene. Set its fields:
   - **Screen Root**: the transform that visible screens are parented to.
   - **Active Canvas**: used as the root when no Screen Root is set. At least one of the two must be set.
   - **Inactive Root** (optional): where hidden screens are parked. Without it a hidden screen is deactivated where it is. Make it a deactivated GameObject, so that a loaded screen does not run `Awake` and `OnEnable` before it is first shown.
   - **Screen Registry**: the registry asset. Create it with `Create > Angry Koala > UI > Screen Registry`. Each entry maps a screen key to an Addressables address.
2. Make each screen prefab Addressable and put a component that derives from `UIScreen` on its root or on a child. The prefab's Addressables address is the registry row's Address. A prefab with several `UIScreen` components uses the first one found from the root down. A player build needs the Addressables content built.
3. Resolve the service in `Start`:

```csharp
private IUIService _uiService;

private void Start()
{
    _uiService = ServiceLocator.Get<IUIService>();
}
```

## Example

A screen that fades in and out with DOTween, and a caller that shows it and a subscreen.

```csharp
using System.Threading;
using System.Threading.Tasks;
using AngryKoala.UI;
using DG.Tweening;
using UnityEngine;

public sealed class FadeScreen : UIScreen
{
    [SerializeField] private CanvasGroup _canvasGroup;

    private Tween _fadeTween;

    private const float _fadeDuration = 0.2f;

    protected override void OnBeforeShow()
    {
        _canvasGroup.alpha = 0f;
    }

    protected override Task OnShowAsync(CancellationToken cancellationToken)
    {
        return FadeAsync(1f, cancellationToken);
    }

    protected override void OnShowInstant()
    {
        _fadeTween?.Kill();
        _canvasGroup.alpha = 1f;
    }

    protected override Task OnHideAsync(CancellationToken cancellationToken)
    {
        return FadeAsync(0f, cancellationToken);
    }

    protected override void OnHideInstant()
    {
        _fadeTween?.Kill();
        _canvasGroup.alpha = 0f;
    }

    private Task FadeAsync(float alpha, CancellationToken cancellationToken)
    {
        _fadeTween?.Kill();

        _fadeTween = DOTween.To(() => _canvasGroup.alpha, value => _canvasGroup.alpha = value, alpha, _fadeDuration)
            .SetUpdate(true)
            .SetLink(gameObject);

        return _fadeTween.AwaitCompletionAsync(cancellationToken);
    }
}
```

The fade uses `DOTween.To`, which is in `DOTween.dll`. `CanvasGroup.DOFade` is a DOTween Modules shortcut and is not available without the Modules setup. The canvas group is a serialized reference because `OnBeforeShow` can run before the screen's `Awake` on its first show. That happens when the screen was loaded under an inactive parent, such as a deactivated Inactive Root, or when its prefab root is inactive.

```csharp
using System.Threading.Tasks;
using AngryKoala.Services;
using AngryKoala.UI;
using UnityEngine;

public sealed class MenuController : MonoBehaviour
{
    private IUIService _uiService;

    private async void Start()
    {
        _uiService = ServiceLocator.Get<IUIService>();

        await _uiService.ShowScreenAsync("MainMenu");
        await _uiService.ShowSubscreenAsync("MainMenu", "Settings");
    }

    public Task CloseSettingsAsync()
    {
        return _uiService.HideSubscreenAsync("MainMenu");
    }
}
```

<a id="rules"></a>

## Lifecycle

**Loading**

- Loads for one key are shared. Two calls for the same key create one instance.
- A load is not cancelled by one caller's token. That caller's call ends with `OperationCanceledException` at once; the load goes on, other callers still get the screen, and the screen stays loaded.
- `LoadScreenAsync` on a loaded screen leaves it as it is. `GetScreenAsync` is the same operation.
- A hide or unload issued while a show is still loading wins. The show returns the loaded screen without showing it. An unload makes the show return `null`.

**Show and hide**

- Showing a visible screen, or hiding a hidden one, does nothing.
- A call in the opposite direction ends a running transition at once, then runs its own.
- An `Instant` call ends a running transition in the same direction at once. An `Animated` one returns at once and leaves the running transition alone.
- A call whose transition was ended by another call completes normally. It throws only when its own token was cancelled. So a show that returns a screen does not promise the screen is still visible.
- A cancelled transition is finished in its end state: the instant hook and the after hook run, and then `OperationCanceledException` is thrown.
- An exception in a hook is logged, and the transition still reaches its end state.
- `ScreenHideBehaviour.Deactivate` keeps the screen loaded and parks it under the Inactive Root. `Unload` releases it. When two hides overlap, `Unload` wins.
- `UnloadScreenAsync` hides a visible screen instantly before it releases it.

**Subscreens**

- A parent has at most one active subscreen. It is shown under the parent's Subscreen Root.
- `ShowSubscreenAsync` takes the parent's key and the subscreen's key. `HideSubscreenAsync` takes the parent's key.
- A subscreen closes itself with `HideScreenAsync` and its own key.
- Hiding or unloading a parent hides or unloads its subscreen.
- If the parent stops being showable (hidden, unloaded or destroyed) before its subscreen can be shown, nothing is logged. The subscreen is loaded and not shown, and the call returns it.
- A parent shown again does not bring its subscreen back.
- A screen cannot be its own subscreen. Showing a parent inside its own subscreen is refused with an error.

**Writing a screen**

- Derive from `UIScreen`. Override the hooks you need. Hooks run in the order listed in Public interface.
- The instant hook must set the final look. It also runs after a cancelled or failed animated hook.
- Animated hooks must honour their token. A hook that ignores it keeps an interrupted call waiting until the hook returns. With DOTween, await `tween.AwaitCompletionAsync(cancellationToken)`, and make it the last call on the tween: a later `OnComplete` or `OnKill` replaces its callbacks.
- `OnBeforeShow` runs while the GameObject may still be inactive, and before its `Awake` on a first show from an inactive parent.
- A tween that something else kills (`DOTween.KillAll()` on a scene change, for example) completes its hook normally, so the instant hook does not run and the screen keeps the look the tween left. Do not kill a screen's transition tweens from outside.
- Show and hide screens through the service. `ShowAsync` and `HideAsync` on the screen itself skip the service's parenting and subscreen tracking.
- An `OnDestroy` override calls `base.OnDestroy()`.
- The four events are raised even when an override does not call base. One handler that throws does not stop the others.

**Button**

- `UIButton` gives press feedback with DOTween on unscaled time. Only the left mouse button is used, and one pointer at a time.
- The three UnityEvents are `OnPointerDownEvent`, `OnPointerUpEvent` and `OnClickEvent`.
- `IsClickable` is false while the button is disabled, locked after a click, or cooling down.
- **Allow Multiple Clicks** off with **Disable Duration** gives a cooldown after each click.
- **Disable After Click** locks the button after a click. It is clickable again when the object is enabled again, or when `EnableButton` is called. An explicit `DisableButton` sticks until `EnableButton` is called.
- `SetInitialTransformValues` records the rest pose, and `ResetTransformValues` returns to it.
- Create one with `GameObject > Angry Koala > UI > Button`. Its label is a TextMesh Pro text with the default font, so the project needs the TMP Essential Resources (`Window > TextMeshPro > Import TMP Essential Resources`).
- **Pressed Move By**, **Pressed Rotate By** and **Pressed Scale By** are zero by default, so a new button shows no press feedback until they are set. Move and scale are added to the rest pose, and rotation is applied on top of it: a scale of -0.1 shrinks the button by 0.1.
- `UIButton` is not a `UnityEngine.UI.Button`. It has no navigation and no `interactable`. It needs a Graphic with Raycast Target on its object or on a child, a `GraphicRaycaster` on the canvas and an EventSystem with an input module in the scene. Without an EventSystem it gets no events and logs nothing. The create menu adds an EventSystem only when it also creates the canvas, outside Prefab Mode, and the scene has none.

**Slider**

- The slider is a prefab, `Prefabs/Slider.prefab`, with no script of its own. Create one with `GameObject > Angry Koala > UI > Slider`. It is a `UnityEngine.UI.Slider` set up as a display bar for progress and loading: not interactable, no handle, no navigation, and none of its graphics is a raycast target.
- Set it from code. `slider.value` jumps, and a tween on the value moves it: `DOTween.To(() => slider.value, value => slider.value = value, target, duration)`. `DOValue` is a DOTween Modules shortcut and is not available without the Modules setup. The prefab counts from 0 to 1; set `minValue` and `maxValue` to count in other units. Its value is 0.5, so a new bar shows half full until code sets it.
- It is built from `Background`, the track, and `Fill Area > Fill Extent > Fill`. `Background` and `Fill` show the sliced sprite `Sprites/RoundedRectangle.png`, which is white, so **Color** sets the look: the track is dark grey and the fill is white until they are changed. A game with bar art of its own sets its sprites on the two images and their **Color** to white.
- The fill sits 4 units inside the track, and the value sets where it ends. At the minimum value nothing of it shows, and at the maximum it covers the whole area. It is never drawn narrower than its two round corners (16 units), so the corners are not squashed at low values: below that width the whole fill slides in from the left edge of the area, and the clip of the area hides the part that is not in yet. The bar fills from left to right, and it is set up for that direction only.
- The slider sizes `Fill Extent`. The Vertical Layout Group on it keeps `Fill` as wide as the extent, but no narrower than **Min Width** of the fill's Layout Element, and holds it against the extent's right edge. On screen the layout runs before the frame is drawn. One case is a frame late: when a layout group around the bar resizes it and the value does not change, the fill follows in the next frame. Code that reads the fill's rect right after it sets the value calls `LayoutRebuilder.ForceRebuildLayoutImmediate(slider.fillRect)` first.
- Resize it with its RectTransform. The corners do not follow the size: **Pixels Per Unit Multiplier** of each image sets them, and a higher value gives a smaller corner. `Background` has 2 and `Fill` has 3, which gives corners of 11 and about 7 units. Keep the bar at least 24 units tall with these values, or the corners flatten. For a thinner bar, raise the multipliers. Like Unity's own slider, the bar reports no size to a layout group: inside one that controls the size of its children, give the bar a Layout Element with the size it should have.
- The smallest width of the fill is the left border of its sprite plus the right one, divided by the multiplier: 48 / 3 = 16 here. When the multiplier or the sprite of `Fill` changes, set **Min Width** of `Fill` to that width.
- `Fill Area` clips the fill with a `RectMask2D`, and the fill's material, `Materials/SliderFill.mat`, turns that rectangle into one with round corners and a smooth edge. Its shader is `Angry Koala/UI/Rounded Clip` (`Shaders/RoundedClip.shader`), which is UI/Default with that one difference. **Softness** of the `RectMask2D` is not used.
- Two values put the clip on the outline of the fill, both in canvas units. **Padding** of the `RectMask2D` is the transparent margin of the fill's sprite, and **Clip Corner Radius** of the material is its corner: 2 / 3 and 22 / 3 here, from 2 and 22 pixels of the sprite at multiplier 3. When the multiplier or the sprite of `Fill` changes, set both again. A bar with other corners gets a copy of the material with its own radius.
- The clip is a rectangle with round corners, so a fill with another outline is cut to that shape while it slides in. Inside another `RectMask2D`, such as a scroll view, the clip is the overlap of the two rectangles: the fill of a bar that is partly scrolled out is rounded where the outer mask cuts it, and reaches up to one pixel past it.
- Keep the bar upright. A `RectMask2D` works only for a rectangle that is neither rotated nor mirrored on its canvas: when the bar, or anything between it and its canvas, is rotated or has a negative scale, the fill is not drawn at all or is cut in the wrong place. A bar in another direction is not made by turning this one.
- Size the bar with its width and height, not with **Scale**. Padding and Clip Corner Radius do not follow a scale on the bar or on a parent, so at a scale other than 1 the clip is off the outline of the fill: the end that slides in has the wrong corner, and below 1 a full bar is trimmed a little. While a screen scales in or out that lasts as long as the tween. The scale of the canvas itself, as a Canvas Scaler sets it, is not such a scale and changes nothing.
- These sizes hold on a canvas with **Reference Pixels Per Unit** at 100, its default, and for a sprite of 100 pixels per unit.

## Errors

- `ArgumentException` is thrown for a key that is null or whitespace, and by `ShowSubscreenAsync` when both keys are the same. `OperationCanceledException` is thrown when a call's token is cancelled.
- A setup mistake logs one error and the call returns `null`. This covers an unknown key, a failed load, a prefab without a `UIScreen`, a screen that is not the requested type, a subscreen whose parent is not loaded, not visible or without a Subscreen Root when the call is made, and a missing registry or root.
- After the service is destroyed, calls end quietly.
- A `null` result means a setup mistake, and the console says which one. Fix the setup; do not guard every call.

## Inspector

**UI Inspector** is opened from **Angry Koala > UI > UI Inspector**. In Play Mode it shows the service, the registry, the number of loaded, visible and loading screens, and each screen with its key, type, state, subscreen parent and address. Each screen has **Show**, **Hide** and **Unload** buttons. The window also lists the registered screens that are not loaded, each with a **Load** and a **Show** button. Auto-refresh keeps the list up to date.

**Screen Registry** shows the list of key and address pairs. It warns about blank keys, leading or trailing whitespace and duplicate keys (the first one wins). Each nonblank key needs an address that matches exactly one Addressables entry, including case. The entry must point to a prefab with a `UIScreen` on its root or a child, including inactive children. Multiple keys can share one address. **Refresh Addresses** checks the entries and prefab assets again.

For automation, reference `AngryKoala.UI.Editor` in an Editor assembly and call `AngryKoala.UI.ScreenRegistryValidator.Validate(registry)`. It returns an empty list on success. Each `ScreenRegistryIssue` has a `Code`, `Severity`, one-based `Row`, `Key`, `Address`, `AssetPath` when available and a `Message` with the suggested fix. Missing settings, unresolved or ambiguous addresses and invalid targets are errors. An entry with a stale GUID reports `MissingAsset` and still counts when checking for duplicate addresses. The validator reads the project's Addressables settings and assets without instantiating screens. It checks entry addresses only and does not verify built content.

`IUIService.GetData` gives the same snapshot to code, sorted by key.

## Tests

The module has Edit Mode tests in `Assets/UI/Tests/Editor` for the registry, its validator, the create menu of the button and the slider, and the UI Inspector. They have 64 tests. The validator tests create temporary assets and use an isolated address index, leaving the project's Addressables settings unchanged.

It has Play Mode tests in `Assets/UI/Tests/Runtime`, grouped as `Elements`, `Screens`, `Service` and `Utilities`. They have 156 tests. The service tests load screens through `TestScreenLoader`, so they need no Addressables content.

Run them from the Test Runner, or filter them by `AngryKoala.UI.Tests`.

## Demo

The demo is in `Assets/Demo`, outside the package. Open `Assets/Demo/Scenes/DemoScene.unity`. The demo's screens are `MainScreen`, `TestScreen`, `TestScreenWithSubscreen` and `TestSubscreen`, and each has a prefab under `Assets/Demo/Prefabs/Screens`. They derive from `FadeScreen`, a base class with a DOTween fade. `UIManager` shows the main screen at start, and the screens' own buttons open and close the others. The demo project uses the Input System package and no render pipeline.

## Verified platforms

The Game Development Template uses this package in the Unity 6000.6.4f1 Editor. Device behavior is unverified. The verified project uses Addressables 2.11.2 and uGUI 2.6.0. Their declared minimums of 2.7.4 and 2.0.0 remain unverified.
