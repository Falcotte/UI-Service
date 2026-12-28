# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Development Workflow

This is a Unity project. Building, running, and testing all happen inside the Unity Editor (6000.6.4f1, from `ProjectSettings/ProjectVersion.txt`). Open the project in Unity, or drive the open editor with `unity command` (see the global editor automation rules). Open the solution in your IDE for code editing with IntelliSense.

Work happens on the `development` branch. `main` is the release branch.

To open the editor inspection tool: **Angry Koala > UI > UI Inspector** (Play Mode shows the data).

Tests live in two places:

- `Assets/UI/Tests/Editor`: Edit Mode tests of the registry, its validator, the create menu of the button and the slider, and the UI Inspector.
- `Assets/UI/Tests/Runtime`: Play Mode tests, grouped into `Elements`, `Screens`, `Service` and `Utilities`. The service tests use `TestScreenLoader`, so they need no Addressables content.

Run them from the Test Runner, or through the Unity CLI with the filter `AngryKoala.UI.Tests`.

## Repository Layout

- `Assets/UI/` is the package. It holds `package.json` (`com.angrykoala.ui`, version 1.1.0), the runtime code in `Scripts/`, and the Editor code in `Scripts/Editor/`. Consumers install it from git with `?path=/Assets/UI#<tag>`.
- Inside `Scripts/`, the types are grouped into `Screens/`, `Registry/`, `Loading/`, `Elements/` and `Editor/`. `UIService`, `IUIService` and `AssemblyInfo.cs` stay at the root.
- `Assets/UI/Prefabs/` holds the element prefabs that the create menu places (`Button`, `Slider`), `Assets/UI/Sprites/` the sprite the slider's images show, `Assets/UI/Shaders/` the Rounded Clip shader and `Assets/UI/Materials/` the material of the slider's fill, which uses it. The menu finds each prefab by its GUID (`UIElementContextMenu`), so a prefab keeps its `.meta` file.
- `Assets/UI/Tests/` holds the tests as listed above.
- `Assets/Demo/` is the demo scene, its screens, prefabs and scripts. It is outside the package and is not distributed with it.
- `Packages/manifest.json` lists `com.angrykoala.services` from git, plus the Unity packages the project uses.
- `README.md` at the root is the user guide. `Assets/UI/CHANGELOG.md` is the changelog.

## Distribution

The module is a UPM package whose root is `Assets/UI`. It depends on `com.angrykoala.services` 2.0.0, `com.unity.addressables` 2.7.4 and `com.unity.ugui` 2.0.0, as declared in `package.json`. The project must also list the Services module in its own `Packages/manifest.json`, because Unity does not resolve git dependencies between packages. The minimum Unity version is 6000.3 (`package.json`). Only 6000.6.4f1 is tested. DOTween is not a dependency: the project must contain `DOTween.dll`.

## Architecture

The package lives entirely under `Assets/UI/`. Its namespace is `AngryKoala.UI`.

### Assemblies

- `AngryKoala.UI`: runtime code in `Scripts/`. References `AngryKoala.Services`, Addressables, uGUI and DOTween.
- `AngryKoala.UI.Editor`: `Scripts/Editor/`, Editor only. The registry editor, its validator, the button editor, the context menu and the UI Inspector.
- `AngryKoala.UI.Tests.Editor`: `Tests/Editor/`, Edit Mode tests.
- `AngryKoala.UI.Tests.Runtime`: `Tests/Runtime/`, Play Mode tests.

### Public API

**`IUIService`** (extends `IService`): load, unload, get, show and hide screens by key; show and hide subscreens by parent key; and `GetData(List<ScreenData>)`.

**`IUIScreen`** and **`UIScreen`** (abstract, derives from `UIContainer`): the screen's key, visibility, the four events and the hooks a screen overrides.

**`UIButton`**: a button with DOTween press feedback, three UnityEvents and a click cooldown or disable after click.

**Slider prefab** (`Prefabs/Slider.prefab`, menu `GameObject/Angry Koala/UI/Slider`): a `UnityEngine.UI.Slider` set up as a display bar, with no script of its own. The slider sizes `Fill Extent`. The Vertical Layout Group on it keeps `Fill` at least two corners wide (Min Width of the fill's Layout Element) and against the extent's right edge, so at low values the fill slides in from the left, where the clip hides it. The clip is the `RectMask2D` on `Fill Area`, whose rectangle the fill's material (`Materials/SliderFill.mat`, shader `Angry Koala/UI/Rounded Clip`) rounds and smooths: its Padding is the margin of the fill's sprite and the material's Clip Corner Radius is its corner. At the minimum value nothing of the fill shows. The clip needs the bar upright and at scale 1: a rotated or mirrored bar loses its fill (a `RectMask2D` limit), and a scaled one has the clip off the fill's outline.

**`ScreenRegistry`** (ScriptableObject, menu `Angry Koala/UI/Screen Registry`): maps screen keys to Addressables addresses. The Inspector and Editor automation share the checks in `Scripts/Editor/Registry/`. Call `ScreenRegistryValidator.Validate(registry)` to check key and address issues, unique address resolution and a `UIScreen` on the prefab root or a child.

**`UIService`** (`sealed`, extends `BaseService<IUIService>`): the implementation. It is a MonoBehaviour with its Active Canvas, Screen Root, Inactive Root and Screen Registry fields.

### Structure

- `UIService` owns the loaded screens (`_entriesByScreenKey`), the loads in progress (`_pendingLoadsByScreenKey`), the active subscreen of each parent, and the hide requests per key. Loads for one key share one `PendingLoad`.
- `UIContainer` holds the transition state. It handles interruption by version number: a call that comes after another one ends the running transition at once, and a cancelled transition is finished in its end state before it throws.
- `AddressablesScreenLoader` is the one place that talks to Addressables. It is internal.

## Conventions and gotchas

- **Error policy.** A bad key throws `ArgumentException`. Cancellation throws `OperationCanceledException`. A setup mistake (unknown key, failed load, prefab without a `UIScreen`, wrong requested type, subscreen parent not loaded, not visible or without a Subscreen Root when the call is made, missing registry or root) logs one error and returns `null`. A parent that stops being showable while its subscreen loads, or while the previous subscreen hides, is quiet: the loaded subscreen is returned, not shown. After the service is destroyed, calls end quietly.
- **Internals.** The runtime assembly is visible to `AngryKoala.UI.Editor`, `AngryKoala.UI.Tests.Editor` and `AngryKoala.UI.Tests.Runtime`; the Editor assembly is visible to `AngryKoala.UI.Tests.Editor` (see the two `AssemblyInfo.cs` files).
- **Seams for tests.** `IScreenLoader` is the loading seam. `UIService.Configure` and `UIService.SetScreenLoader` are internal and let a test set the roots, the registry and the loader. `UIScreen.Initialize` is internal and sets the key. Service tests use `TestScreenLoader` and need no Addressables content. Registry Editor tests use temporary assets and an isolated `ScreenAddressIndex`.
- **DOTween only through `DOTween.dll`.** Use the Transform shortcuts, `DOVirtual` and `DOTween.To`. Do not use the DOTween Modules source shortcuts, because that needs a Modules setup and an assembly reference the package does not have.
- **Unscaled time.** `UIButton` animations use `SetUpdate(true)`.
- **Documentation must match the code and the tests.** If behaviour changes, update `README.md`, `Assets/UI/CHANGELOG.md` and the tests together.

## Release

Branches: `development` is the integration branch, `main` is the release branch. A release is:

1. Set the version in `Assets/UI/package.json` and in the README's install line, and date the changelog entry in `Assets/UI/CHANGELOG.md` (replace `Unreleased` with the date).
2. Merge `development` into `main` with a merge commit (`git merge --no-ff development`).
3. Tag `vX.Y.Z` on `main`.
4. Push `main`, the tag and `development`.

The git rules are the owner's global ones.
