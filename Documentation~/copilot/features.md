# Bazaar feature index

This index helps coding agents and package users discover existing Bazaar capabilities. It is intentionally concise: verify signatures, behavior, dependencies, and version-specific details in the source before using an API. Update this file in the same change whenever a reusable package feature is added or its public API or important behavior changes.

## Install the Copilot skill

To make Copilot discover Bazaar guidance in a consuming Unity project, copy this package's `SKILL.md` to `<project-root>/.github/skills/bazaar/SKILL.md`. Copilot discovers workspace skills from the project; do not rely on a skill nested only inside the installed UPM package being auto-discovered. The skill looks up this feature index in the installed package.

## Runtime: `Bazaar`

Assembly: `Bazaar`

| Feature | Use for | API / extension points | Source |
|---|---|---|---|
| Weighted random tile | Rendering a sprite selected deterministically from weighted choices based on the tile's cell position. Non-positive weights are ignored; a missing sprite renders an empty tile. | `WeightedRandomTile`; `WeightedTileSprite` | `Runtime/Bazaar/WeightedRandomTile.cs` |
| 2D circle points | Generating arrays of points within a circle or evenly spaced on its circumference; both preserve the center's Z coordinate. An optional seed makes results reproducible without changing Unity's global random state; without one, they use its current state. Counts must be non-negative. | `BazaarMaths.MathfExtensions.PointsInRadius2D`, `PointsOnRadius2D` | `Runtime/Bazaar/BazaarMaths.cs` |
| Color adjustments | Multiplying RGB channels, setting alpha, or multiplying HSV components while preserving alpha. | `ColorExtensions.MultiplyRGB`, `SetAlpha`, `MultiplySaturation`, `MultiplyValue`, `MultiplyHue` | `Runtime/Bazaar/Extensions/ColorExtensions.cs` |
| Enumerable helpers | Selecting a uniform or weighted random item from an `IReadOnlyList<T>`, or joining an enumerable's string representations with delimiters. Weighted values must be finite, non-negative, and have a positive total. | `EnumerableExtensions.Random`, `EnumerableExtensions.ToDelimitedString` | `Runtime/Bazaar/Extensions/EnumerableExtensions.cs` |
| MonoBehaviour coroutine helpers | Invoking an action at end of frame, starting a timed progress coroutine with optional scaled/unscaled time and a custom progress function, or restarting a coroutine handle. | `MonoBehaviourExtensions.InvokeEndOnFrame`, `Animate`, `RestartCoroutine` | `Runtime/Bazaar/Extensions/MonoBehaviourExtensions.cs` |
| Roman numerals | Converting an integer in the conventional 1–3999 range to its Roman numeral representation. | `NumberExtensions.ToRoman` | `Runtime/Bazaar/Extensions/NumberExtensions.cs` |
| Named child component lookup | Finding a component on a named child or slash-separated transform path; returns null when no child or component matches. | `ObjectExtensions.GetChildComponent<T>` | `Runtime/Bazaar/Extensions/ObjectExtensions.cs` |
| String formatting and TextMesh Pro tags | Applying basic English plural rules, separating PascalCase, parsing HTML colors with a white fallback, or creating rich-text formatting, sprite, and two-line alignment tags. | `StringExtensions.ToEnglishPlural`, `SeparatePascalCase`, `ParseHtmlColorOrWhite`, `WithSizeTag`, `WithColorTag`, `WithUnderlineTag`, `WithBoldTag`, `WithStrikethroughTag`, `WithItalicTag`, `ToTmpSpriteTag`, `ToTmpTwoLineAlignTag` | `Runtime/Bazaar/Extensions/StringExtensions.cs` |
| Transform utilities | Finding the closest valid MonoBehaviour by world-space distance or destroying child GameObjects immediately outside play mode and deferred during play mode. | `TransformExtensions.GetClosest`, `TransformExtensions.DestroyChildren` | `Runtime/Bazaar/Extensions/TransformExtensions.cs` |
| Sprite animation loop | Playing a sprite sequence on a `SpriteRenderer` or UI `Image`, with optional looping, random starting frame, unscaled time, finish behavior, and frame/finish events. | `AnimationLoop`; `visualTarget`, `sprites`, `framesPerSecond`, `destroyOnFinish`, `playOnStart`, `loop`, `startAtRandomFrame`, `useUnscaledTime`; `OnFrameChange`, `OnAnimationFinished`; `Play()`, `Play(SpriteAnimationDefinition)`, `Stop()` | `Runtime/Bazaar/Animation/AnimationLoop.cs` |
| Named sprite animations | Selecting and playing named sprite sequences on a `SpriteRenderer` or UI `Image`, with an optional random starting frame. | `AnimationGroup`; `AnimationState`; `animationStates`, `defaultAnimation`, `startAtRandomFrame`; `CurrentAnimation`, `CurrentFrame`; `OnFrameChange`, `OnAnimationFinished`; `Set`, `Play`, `Stop` | `Runtime/Bazaar/Animation/AnimationGroup.cs` |
| Sprite animation assets | Reusable animation data configured as a `ScriptableObject`, including playback settings. | `SpriteAnimationDefinition`; `Sprites`, `FramesPerSecond`, `Loop`, `DestroyOnFinish`, `UseUnscaledTime` | `Runtime/Bazaar/Animation/SpriteAnimationDefinition.cs` |
| Addressable animation playback | Loading, preloading, caching, and releasing `SpriteAnimationDefinition` assets by Addressables key; async playback returns the spawned `GameObject`. | `AnimationPlayer.PlayAddressable`, `PlayAddressableAsync`, `PreloadAsync`, `ReleaseCachedDefinitions` | `Runtime/Bazaar/Animation/AnimationPlayer.cs` |
| Sound effects | Playing an `AudioClip` asset through a temporary `AudioSource`, with optional playback duration, pitch variation, mixer routing, and spatial playback at a world position. Missing clips and invalid durations throw. | `SFX`; `Clip`, `MixerGroup`, `Play` | `Runtime/Bazaar/Sound/SFX.cs` |
| JSON save data | Persisting save data under `Application.persistentDataPath` with Newtonsoft.Json, or retrieving hardcoded dummy data without changing the current save or touching the file. | `AbstractSaveData<T>`; `Current`, `NewSave`, `Save`, `Load`, `GetDummy`, `Exists`, `IsLoaded`; implement `DefaultSaveData`, `DummySaveData`, `FileName` | `Runtime/Bazaar/IO/AbstractSaveData.cs` |
| Sprite asset collection | Authoring a serialized `Dictionary<string, Sprite>` of tag names to sprites and selecting the alignment font/scale, then generating persistent UI Toolkit `SpriteAsset` and TMP `TMP_SpriteAsset` assets with font-aligned glyphs and per-texture fallback sub-assets; optionally trim fully transparent edge rows/columns with `Remove Empty Pixels` (disabled by default). Source textures must be readable, names unique ignoring case, and `Unity.TextMeshPro` referenced by both Bazaar runtime and editor assemblies. | `SpriteAssetCollection.Sprites`, `AlignmentFont`, `SpriteScale`, `RemoveEmptyPixels`, `GeneratedSpriteAsset`, `GeneratedTmpSpriteAsset`; Inspector button `Refresh Sprite Assets` | `Runtime/Bazaar/TextCore/SpriteAssetCollection.cs`, `Editor/SpriteAssetCollectionEditor.cs` |
| Sprite pixel and sheet utilities | Adjusting sprite pivots, finding pixels, converting pixel coordinates, recoloring/removing pixels, outlining, and dividing sprite sheets. | `SpriteExtensions.PivotCenter`, `CenterSprite`, `GetPixelPoint`, `TryGetPixelPoint`, `PixelPointToOffset`, `RemovePixelPoints`, `ToColor`, `AddOutline`, `DivideSpriteSheet`, `DivideSpriteSheetFlat`, `GetPixelWidth` | `Runtime/Bazaar/Extensions/SpriteExtensions.cs` |
| Subclass selector attribute | Marking a string field for a subclass selection UI in the Unity Inspector. The selected value is an assembly-qualified type name. | `SubclassSelectorAttribute(Type baseType)` | `Runtime/SubclassSelectorAttribute.cs` |
| VisualElement callbacks | Registering mouse, focus, click, and navigation-submit callbacks across UI Toolkit platforms; enter, exit, and submit actions are optional. | `VisualElementExtensions.AddCallbacks`, `VisualElementExtensions.RemoveCallbacks` | `Runtime/Bazaar/UIToolkit/VisualElementExtensions.cs` |
| UI Toolkit effects and helpers | Defining reusable effects for `VisualElement` and adding helpers for instantiation, queries, positioning, ancestor lookup, list-row styling, and panel lookup. | `IVisualElementEffect`; `UIToolkitExtensions` | `Runtime/Bazaar/UIToolkit/IVisualElementEffect.cs`, `Runtime/Bazaar/UIToolkit/UIToolkitExtensions.cs` |
| UI Toolkit lifecycle hooks | Running attach, detach, show, and hide callbacks for custom visual elements; `IsDetaching` distinguishes teardown-driven hides. | `LifecycleVisualElement`; `OnAttach`, `OnDetach`, `OnShow`, `OnHide`, `IsDetaching` | `Runtime/Bazaar/UIToolkit/LifecycleVisualElement.cs` |
| UI Toolkit scene transitions | Loading a build scene behind a full-screen fade that uses unscaled time, holds black for `0.33s`, and uses a persistent runtime UI Toolkit document cloned from `BazaarGlobals.SceneTransitionPanelSettings`. | `SceneTransition.LoadScene`; `SceneTransition.IsTransitioning`; `SceneTransition.OnSceneTransitionEnd`; `BazaarGlobals.SceneTransitionPanelSettings` | `Runtime/Bazaar/UIToolkit/SceneTransition.cs`, `Runtime/Bazaar/BazaarGlobals.cs` |
| Grid ListView | Displaying a flat item source in fixed-height rows with a configurable number of columns. Selection is disabled because ListView rows represent multiple source items. | `GridListView`; `itemsPerRow`, `itemsSource`, `makeCell`, `bindCell`, `unbindCell` | `Runtime/Bazaar/UIToolkit/GridListView.cs` |

## Runtime: `Bazaar2D`

Assembly: `Bazaar2D`

| Feature | Use for | API / extension points | Source |
|---|---|---|---|
| 2D movement base | Rigidbody-based movement for entities that provide their own input; exposes movement/facing state, freeze locks, a facing-change event, and knockback. | `Movement2D`; `speed`, `canReceiveKnockback`, `Direction`, `LastDirection`, `FacingDirection`, `LastFacingDirection`, `FreezeLocks`, `OnLastFacingDirectionChange`; `Knockback`, `SetFacingDirection`; protected overrides `ReceiveInput`, `GetSpeed` | `Runtime/Bazaar/2D/Movement2D.cs` |
| Player input movement | Reading a 2D movement vector from an Input System action reference. | `PlayerMovement2D.moveAction` | `Runtime/Bazaar/2D/PlayerMovement2D.cs` |
| Input type tracking | On mobile, fixes the input type to Touch; on consoles, fixes it to Gamepad. On other platforms, starts with Gamepad if one is connected, otherwise MouseKeyboard, then tracks performed project-wide input actions. | `InputManager.CurrentInputType`, `InputManager.InputTypeChanged`; `InputType` | `Runtime/Bazaar/Input/InputManager.cs`, `Runtime/Bazaar/Input/InputType.cs` |
| 2D camera follow | Smoothly following a target with offset, distance, and Z-axis settings; static helpers move the camera or trigger a shake. | `CameraFollow2D`; `target`, `offset`, `ignoreZ`, `smoothTime`, `maxDistance`, `speedMultiplier`; `ShakeStrength`; `MoveToPosition`, `Shake` | `Runtime/Bazaar/2D/CameraFollow2D.cs` |
| Floating UI Toolkit labels | Displaying temporary text that tracks a `Vector2` world position on a UI Toolkit panel as the main camera moves, with a fade/float animation, configurable font size and text color (white by default), an optional fixed random rotation between `-maxRotation` and `maxRotation` degrees (zero by default), an optional sprite after the text, and a font defaulting to `BazaarGlobals.FloatingLabelFont`. USS hooks: `bazaar-floating-label`, `bazaar-floating-label__text`, and `bazaar-floating-label__icon`. The parent must be the attached panel root. | `FloatingLabel.Show`; optional `font`, `textColor`, `maxRotation`; `BazaarGlobals.FloatingLabelFont` | `Runtime/Bazaar/2D/FloatingLabel.cs`, `Runtime/Bazaar/BazaarGlobals.cs` |

## Editor: `Bazaar.Editor`

Assembly: `Bazaar.Editor` (Editor-only)

| Feature | Use for | API / extension points | Source |
|---|---|---|---|
| Subclass selector drawer | Drawing the Inspector control for fields marked with `SubclassSelectorAttribute`. | Editor implementation for `SubclassSelectorAttribute` | `Editor/SubclassSelectorDrawer.cs` |

## Package notes

- The package identifier is `com.lkwarwick.bazaar`. Check the installed `package.json` for the current Unity version and dependencies.
- The runtime code uses both `Bazaar` and `Bazaar2D` namespaces. Check the source and assembly definitions; do not infer a namespace from a feature name.
- `PlayerMovement2D` uses the Unity Input System. `AnimationPlayer` uses Addressables.
- `SpriteExtensions.TryGetPixelPoint` returns `false` for a missing sprite, missing texture, or unreadable texture. Check each method's implementation for its own texture-readability and allocation behavior before using it.

## Adding or updating an entry

When a reusable package feature is added, append a row to the appropriate section above. If an existing feature changes, update its row instead of adding a duplicate. Use this format:

| Feature name | What it is for, including a useful constraint or behavior | Public types and main entry points | Package-relative source path(s) |
|---|---|---|---|
| Example feature | One concise sentence describing when to use it. | `ExampleType.Method` | `Runtime/Example/ExampleType.cs` |

Keep entries discoverable and factual. Mention only APIs that exist in the package's public source; put nuanced usage details in package documentation and keep implementation-specific caveats accurate.
