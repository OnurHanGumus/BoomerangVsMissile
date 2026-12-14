# AGENTS.md — BoomerangVsMissile

## Project Guidelines

These instructions apply across the repository.

### Technology

- Use Unity and C#. The project runs on Unity `6000.2.13f1` with URP `17.2.0` and targets Android and iOS in portrait mode at up to 120 FPS.
- Follow existing project conventions and use Unity 6 APIs for new code, including `Rigidbody.linearVelocity` and `FindFirstObjectByType<T>()` when object lookup is needed.
- Use Zenject for dependency injection where applicable. The upstream project distributes its Unity package as Extenject, with the `Zenject` C# namespace. The Git dependency is pinned to the upstream 9.3.1 prerelease commit. Its package metadata reports 9.2.0. Package declarations and resolved revisions live in the [package manifest](file:///D:/Level_Up_Projects/BoomerangVsMissile/Packages/manifest.json) and [lockfile](file:///D:/Level_Up_Projects/BoomerangVsMissile/Packages/packages-lock.json).

### Architecture

- Write code that fits the current architecture. If the architecture cannot support the requested work, explain the gap and ask for approval before changing it.
- Follow SOLID principles. Prefer composition over inheritance, keep responsibilities focused, and add abstractions only when they serve a concrete need. Reuse existing systems first.
- Prefer explicit dependency injection over new static singletons. Use constructor injection for plain C# classes and `[Inject]` methods for Unity-created components with dependencies supplied through an installer. Keep container bindings and resolution at the composition root.
- Keep cross-subsystem communication on the existing strongly typed signals. The signal classes use `MonoSingleton<T>` today. Preserve their contracts and initialization order, and ask before migrating existing managers or signals to Zenject.
- Pair `Awake` subscriptions with `OnDestroy` or `OnEnable` subscriptions with `OnDisable`, according to the listener's lifetime. Preserve default delegates and keep query signals to one authoritative responder.
- Use managers for orchestration, controllers for component behavior, commands for discrete operations, and ScriptableObjects for designer-tunable data.

### Coding Standards

- Use PascalCase for classes, structs, enums, interfaces, properties, and methods. Prefix interfaces with `I`. Use camelCase for parameters and local variables.
- Use `_camelCase` for private and protected fields and `camelCase` for serialized private fields. Prefix ScriptableObject definitions with `CD_` and suffix serializable value objects with `Data`.
- Use meaningful names, keep each method focused on a single responsibility, and avoid unnecessary code duplication.
- Follow existing MonoBehaviour organization, including `Self Variables` with public, serialized, and private regions as applicable, and `Event Subscription` when the class uses signals.
- Do not add null checks. Fix missing required wiring at its source so errors surface at the exact point of failure.
- Reuse existing asset-loading paths and keep new resource paths centralized. Preserve relevant comments and serialized UnityEvent and animator callback names.

### Performance

- Avoid unnecessary garbage allocations and LINQ in performance-critical paths such as aiming, physics, and spawning. Reuse buffers when warranted.
- Pool frequently spawned objects through the existing `PoolSignals` and `PoolManager`. Reset per-use state, motion, and temporary effects before reuse.
- Avoid unnecessary `Update` and `FixedUpdate` methods. Use events for discrete state changes and maintain the existing timing model for input and physics.
- Keep code readable and use profiling to justify optimizations that make the implementation more complex.

### Unity-Specific Rules

- Preserve serialized references, existing `.meta` files, and GUIDs. Move assets with their metadata. Use `FormerlySerializedAs` when an approved field rename needs to preserve serialized values.
- Get approval before modifying scenes, prefabs, or package dependencies, or making changes that could break scene references, prefab links, or save compatibility.
- Preserve Easy Save 3 keys and stored types. Some keys derive from enum member names, and the loader handles older saves, including the `Gem` fallback for money.
- Use the existing tags and layers from [TagManager.asset](file:///D:/Level_Up_Projects/BoomerangVsMissile/ProjectSettings/TagManager.asset). In gameplay, check `Clickable`, `Missile`, `Boomerang`, `BoomerangHand`, `SafeArea`, `CatchArea`, and `ScreenBox` where relevant.

### Localization

- Translate naturally and idiomatically rather than literally — especially boomerang names, flavor descriptions, combo callouts, and UI copy. Rewrite jokes, puns, and phrasing as needed so every string reads as if originally authored in the target language.
- Keep UI typography uniform across all panels and spawned prefabs via `LocalizedFontAsset` (`UI_Fonts / PrimaryFont`), including Fortune Wheel sectors, Level Selection tiles, Store tiles, and runtime-created labels. Map Latin-Extended locales lacking glyphs in `Orbitron` to `ChakraPetch_Dynamic SDF` (or an equivalent script-complete dynamic multi-atlas font), and verify glyph coverage for every new locale.
- Persist user-selected languages as BCP-47 locale codes under `SaveLoadStates.Language` in `GameOptions.es3` via `LocalizationSignals` and `LocalizationManager`, with startup fallback `EasySaveLocaleSelector -> SystemLocaleSelector -> SpecificLocaleSelector (en)`.
- When adding a locale, populate all four preloaded String Tables (`UI_Common`, `Gameplay`, `WeeklyTasks`, `Store_Boomerangs`) with `IsSmart = true` on formatted keys, wire `UI_Fonts / PrimaryFont` (keeping `UI_Fonts` non-preloaded), verify zero table gaps and zero overflows, and rebuild Addressables content.

## Project Map

| System | Entry points and behavior |
| --- | --- |
| Scenes and level flow | [MainScene](file:///D:/Level_Up_Projects/BoomerangVsMissile/Assets/Scenes/MainScene.unity) is the only enabled scene in [build settings](file:///D:/Level_Up_Projects/BoomerangVsMissile/ProjectSettings/EditorBuildSettings.asset). [LevelManager](file:///D:/Level_Up_Projects/BoomerangVsMissile/Assets/Scripts/Managers/LevelManager.cs) loads level prefabs from `Resources/Levels` and coordinates initialization, restart, and progression through `CoreGameSignals`. |
| Aiming and flight | [InputManager](file:///D:/Level_Up_Projects/BoomerangVsMissile/Assets/Scripts/Managers/InputManager.cs) publishes aim, charge, and release through `InputSignals`. [BoomerangManager](file:///D:/Level_Up_Projects/BoomerangVsMissile/Assets/Scripts/Managers/BoomerangManager.cs) coordinates throws, and [BoomerangMovementController](file:///D:/Level_Up_Projects/BoomerangVsMissile/Assets/Scripts/Controllers/Boomerang/BoomerangMovementController.cs) handles the direct outbound leg, Catmull–Rom return arcs, and emergency recall. Check the trajectory preview alongside flight changes. |
| Missiles and waves | [MissileCreatorManager](file:///D:/Level_Up_Projects/BoomerangVsMissile/Assets/Scripts/Managers/MissileCreatorManager.cs) owns wave spawning, spawn clearance, and completion. Extend [missile ability interfaces](file:///D:/Level_Up_Projects/BoomerangVsMissile/Assets/Scripts/Interfaces/IMissileAbility.cs) for damage, death, health, and movement behavior. Existing abilities include armor, cluster, exploder, Aegis, zigzag, and reward buffs. Keep that behavior in ability components and preserve wave counts when spawning cluster children. |
| Pooling and data | [PoolManager](file:///D:/Level_Up_Projects/BoomerangVsMissile/Assets/Scripts/Managers/PoolManager.cs) warms and resets pools using `CD_PoolSettings`. Tuning assets are under `Assets/Resources/Data`. ScriptableObject definitions and serializable values live under `Assets/Scripts/Data/UnityObject` and `Assets/Scripts/Data/ValueObject`. |
| Feedback | [TimeManager](file:///D:/Level_Up_Projects/BoomerangVsMissile/Assets/Scripts/Managers/TimeManager.cs) handles aiming slow motion and hit-stop. Audio, RichTap haptics, and camera shake subscribe to gameplay signals. Preserve scaled and unscaled timing where gameplay and presentation interact. |
| UI and progression | [UIManager](file:///D:/Level_Up_Projects/BoomerangVsMissile/Assets/Scripts/Managers/UIManager.cs) manages panels. Store and upgrade managers, energy, weekly tasks, rewarded ads, and fortune wheel controllers handle progression. Follow the relevant signals and Easy Save 3 commands when changing persisted state. |
| Localization | [LocalizationManager](file:///D:/Level_Up_Projects/BoomerangVsMissile/Assets/Scripts/Managers/LocalizationManager.cs), [LocalizationSignals](file:///D:/Level_Up_Projects/BoomerangVsMissile/Assets/Scripts/Signals/LocalizationSignals.cs), and [L10n](file:///D:/Level_Up_Projects/BoomerangVsMissile/Assets/Scripts/Localization/L10n.cs) wrap Unity Localization (`Assets/Localization`) with String Tables (`UI_Common`, `Gameplay`, `WeeklyTasks`, `Store_Boomerangs`) and `UI_Fonts` (`Orbitron` for `en`, `ChakraPetch_Dynamic SDF` for extended Latin locales). |
| Editor tools | `Assets/Scripts/Editor` includes the episode generator, boomerang catalog populator, hand pose editor, and [Boomerang Material Designer](file:///D:/Level_Up_Projects/BoomerangVsMissile/Assets/Scripts/Editor/BoomerangMaterialDesigner.cs) at **Tools > Boomerang > Design Boomerang Materials**. |

## Development Workflow

1. Check the working tree and trace the affected code, signals, runtime lifetimes, and serialized assets before implementing changes.
2. Change only what the user asks for and preserve their existing edits. If you foresee a potential error from a proposed change, explain the risk and request permission before making any changes.
3. Verify in Unity `6000.2.13f1`. Use the open Editor through Unity MCP when available, wait for compilation and domain reload, and inspect the Console. Run relevant tests or smoke checks for the affected path when practical. The scripts under `Assets/Scripts/Tests` are scene diagnostics.
4. Review the diff for unrelated edits and unintended serialized changes. Report the files modified, what you tested, results, and remaining limitations.
5. Get approval before committing or pushing.
