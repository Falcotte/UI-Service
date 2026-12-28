# Changelog

All notable changes to this package are documented here. The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/).

## [1.2.0] - 2026-12-28

### Added

- Editor automation can call `ScreenRegistryValidator.Validate(registry)` to get the same row-by-row issues as the Screen Registry inspector. Both check that each address resolves to one prefab with a `UIScreen` on the root or a child. Entries with missing assets count toward duplicate addresses.

## [1.1.0] - 2026-12-23

### Added

- Slider prefab (menu `GameObject/Angry Koala/UI/Slider`), a `UnityEngine.UI.Slider` set up as a display bar for progress and loading: a track and an inset fill that is gone at the minimum value and slides in from the left without its round corners being squashed, no handle, not interactable.
- `Sprites/RoundedRectangle.png`, a white 9-sliced rounded rectangle that the slider's track and fill tint.
- Shader `Angry Koala/UI/Rounded Clip` and the material `Materials/SliderFill.mat`: under a `RectMask2D` an image is clipped to the mask's rectangle with round corners and a smooth edge. The slider's fill uses it.

## [1.0.0] - 2026-12-01

### Added

- `IUIService` and `UIService`, a component that loads screens and subscreens through Addressables by key and shows and hides them.
- `LoadScreenAsync`, `GetScreenAsync`, `UnloadScreenAsync`, `ShowScreenAsync`, `HideScreenAsync`, `ShowSubscreenAsync` and `HideSubscreenAsync`, with generic overloads that return the screen as its type.
- `IUIService.GetData(List<ScreenData>)`, a sorted snapshot of the loaded and loading screens, with `ScreenData`.
- `IUIScreen` and `UIScreen`, the base class of a screen with the events `BeforeScreenShow`, `AfterScreenShow`, `BeforeScreenHide` and `AfterScreenHide`, and the `SubscreenRoot`.
- `UIContainer`, the base of screens and subscreens, with awaitable `ShowAsync` and `HideAsync`, animated and instant transitions, and overridable hooks for each step.
- `TransitionStyle` (Animated, Instant) and `ScreenHideBehaviour` (Deactivate, Unload).
- `ScreenRegistry` ScriptableObject (menu `Angry Koala/UI/Screen Registry`), which maps screen keys to Addressables addresses, with an Inspector that reports blank rows, padded keys, duplicate keys, keys with a blank address and keys whose address matches no Addressables entry, and has a Refresh Addresses button.
- `UIButton`, a button with DOTween press feedback, `IsClickable`, `EnableButton` and `DisableButton`, a click cooldown and disable after click, and three UnityEvents for pointer down, pointer up and click (menu `GameObject/Angry Koala/UI/Button`).
- `DOTweenExtensions.AwaitCompletionAsync`, which awaits a DOTween tween with a cancellation token.
- UI Inspector window (menu `Angry Koala/UI/UI Inspector`), which lists the screens with their state and buttons to show, hide, load and unload them in Play Mode.
- DOTween (`DOTween.dll`) is required in the project. It is not a package dependency.
- Edit Mode tests in `Tests/Editor` and Play Mode tests in `Tests/Runtime`.
- Assembly definitions `AngryKoala.UI`, `AngryKoala.UI.Editor`, `AngryKoala.UI.Tests.Editor` and `AngryKoala.UI.Tests.Runtime`.
- `package.json` for distribution as a UPM package from `Assets/UI`, depending on `com.angrykoala.services` 2.0.0, `com.unity.addressables` 2.7.4 and `com.unity.ugui` 2.0.0.
