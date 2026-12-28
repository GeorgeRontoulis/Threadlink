# Changelog

All notable changes to this package are documented in this file. The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and versions follow [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [5.7.1]

### Fixed

- Static state now declares its lifetime for Play Mode with domain reload disabled, including editor registrations, shared definitions and explicitly disposed sessions.
- Session shutdown no longer reports requests awaiting backend cleanup as held. They stay visible in the Runtime monitor until cleanup completes.

## [5.7.0]

### Changed

- Requires Unity 6000.7 with Addressables 4.2.0 and Collections 6.7.0.

### Added

- Chronos provides a read-only simulation clock and a scoped external time source. Simulation time remains continuous when control changes.
- Subsystems can retain disposable startup resources for reverse-order cleanup on failed startup or normal deinitialization.
- Iris Update frames carry an unscaled delta. External drivers can supply real and scaled time separately.

### Fixed

- A restored playtime keeps every tick and saturates at the maximum duration. Nested frame updates cannot count the same interval again.
- A hidden session cannot add a subsystem over the active session. Boot cannot bypass dependency checks through Add, and shutdown cannot queue registrations for another session.
- Chronos playtime follows the frame driver during external updates.

## [5.6.0]

### Fixed

- A session now announces shutdown once even if a listener calls Dispose. Nested sessions must close in reverse creation order after startup.
- Iris defers new listeners during async delivery, skips removed listeners and waits for started work on cancellation. Posted shutdown no longer dispatches a frame on a closed bus.
- ID generation rejects name collisions before writing and escapes line breaks in string literals and documentation.

### Changed

- Iris avoids copying listener arrays for sequential async delivery. Iris and Vault skip compaction when no listener was removed. Unchanged ID ledgers are left alone.

## [5.5.0]

No changes; released with the framework's shared version.

## [5.4.1]

No changes; released with the framework's shared version.

## [5.4.0]

### Added

- `VaultDefinition`: a definition the game reads as it is, straight from the asset, for data a system compiles or reads while it runs, such as a level generator's recipe or a controller's tuning. Unlike `VaultAsset<T>`, which prepares once into an immutable value for the session, an edit in Play mode applies at once. It keeps the rest of Vault authoring: a permanent identity, a schema derived from its type, an authored version with explicit migrations, its own checks in `ValidateAuthoring`, and the Vault page, which lists it and notes in Play mode that edits apply at once.
- Copied Vault assets receive their own identity. Duplicating an asset in the Project window, or copying its file, copied its identity, which Vault then rejected as a duplicate; on import, an asset whose identity an older asset already holds now gets a new one, with a log line naming both. Assets imported together that share one are still reported by the Vault validator, since there is no telling which is the copy.
- `task.Share()` for `UniTask` and `UniTask<T>` (namespace `Threadforge.Threadlink`): a task that any number of consumers can await, before or after it completes, with results, failures and cancellation reaching every one. UniTask's `.Preserve()` only memoizes a completed task; while the task is pending, a second awaiter of an `async` method throws "Already continuation registered".
- `AssetBrowserPage<T>`: a Workspace page base that lists every asset of one type, filtered and grouped, and edits the selected one beside the list, with **New**, Ping, Duplicate and Delete, like the Vault page. Override `Description`, `NewAssetFolder`, `GroupOf`, `AddHeader` and `AddDetails` to shape it.

### Fixed

- Content: a load or release awaited by several consumers while it was still pending could throw "Already continuation registered" for all but the first. Pending loads and releases are now shared with `Share()`.

## [5.3.0]

### Removed

- `FieldHashMap<TKey, TValue>`, `ThreadlinkHashMap<TKey, TValue>` and `RefArray<T>`, added in 5.2.0. Unity serializes `Dictionary<TKey, TValue>` fields marked `[SerializeField]`; polymorphic values go in a `[Serializable]` class with a `[SerializeReference]` field, since `[SerializeReference]` cannot mark a dictionary. The Toolkit page shows both. Assets that stored a `FieldHashMap` keep its data under the old layout (`keys`, `count`, `values`), which a dictionary field reads as three entries with default keys, even when the map was empty: before changing the field's type, read each map's entries, then afterwards set the field's `key`/`value` entries through a `SerializedObject` (or clear it) and save the asset.

## [5.2.0]

### Added

- Toolkit helpers (`Runtime/Toolkit`), for the boilerplate most games write themselves: `SceneBehaviour` (a `MonoBehaviour` that caches its `Transform` as `CachedTransform` and can `Discard` itself), `AnimationEventsReceiver` (forwards animation events to subscribers), `FieldHashMap<TKey, TValue>` (a dictionary serialized as a list, edited in the Editor and read at runtime), `RefArray<T>`, the `ushort2` vector, and extensions: `SetFlag`, `ClearFlag` and `HasFlagUnsafe` on enums without boxing, `IsSimilarTo` for floats and vectors, `DisposeSafely` for `UnsafeList<T>`, and `CacheSibling<T>` to fill a component field from the same GameObject once.
- `AnimatorHashes`, a generated enum of every Animator parameter and state short name in the project's Animator Controllers, whose values are `Animator.StringToHash` of the name, so a hash is chosen from a list instead of typed. It is generated like the other ID domains: Animator Controllers under `Assets` are watched, regenerating follows the **Regenerate** setting, names that collide after sanitizing get the hash as a suffix, and removed names stay as `[Obsolete]` members in the ledger.

### Changed

- The core package depends on `com.unity.modules.animation` and the core assembly references `Unity.Mathematics`.

## [5.1.0]

### Added

- Content ID names: in the Editor and development builds, `ContentAssetId`, `ContentPrefabId` and `ContentSceneId` print their asset's name from `ToString()` and give it through `TryGetName(out name)`. The generated `ContentAssets`, `ContentPrefabs` and `ContentScenes` register the names with `ContentNames`; release builds carry none, and an ID then prints its kind and value as before. Regenerate IDs (**Threadlink ▸ Generate IDs**) to add the registration to existing projects.
- Owner-passing Iris overloads: `Iris.Subscribe<TOwner, T>(owner, (owner, value) => …)` and `Iris.OnUpdate`, `OnFixedUpdate` and `OnLateUpdate` with `(owner, deltaTime) => …`. A `static` lambda reaches its owner without capturing, so subscribing allocates nothing on the caller's side.

## [5.0.0]

### Added

- `[SerializeReferenceButton]`: a searchable type picker for `[SerializeReference]` fields and lists, offering None and every concrete `[Serializable]` type that fits and is compiled into players, and keeping shared field values when the type changes. `ManagedReferenceTypes` exposes the type list and assignment to tools.
- `IdGenerationMode` and the **Regenerate** setting on the Code Generation page: Automatic generation waits until sources stop changing (`GeneratedIds.Delay`, 2 seconds by default) and no text field is being edited; Manual generation runs only on request, with pending changes shown on the page and in ID domain Inspectors (`GeneratedIds.Pending`, `Changed`).
- Odin Inspector compatibility: every Threadlink property drawer also draws in IMGUI, so it works in inspectors Odin draws, and Vault definitions draw their fields through Odin when it is installed.
- Runtime Vault fields (`VaultFieldPersistence.Runtime`): game state that starts every session at its authored value and changes with `Vault.Set<T>` or `TrySet<T>`, returns to it with `Reset` or `ResetAll`, and reports itself with `IsRuntime`. Runtime values live in the session, never in the asset, and belong to the Vault they are set on; reads and writes allocate nothing once a field has been set. Fields default to **Authored**, read-only at runtime. The Inspector shows each field's persistence beside its value, and the Runtime monitor counts the Vaults and fields set this session.
- Runtime field subscriptions: `Vault.Subscribe<T>(field, callback)` and `Subscribe<T>(field, owner, callback)` call back with the new value whenever a Runtime field changes (set to a different value, reset or restored), until the `SubscriptionToken` is disposed, the owner is destroyed or the session ends. The `VaultChanged` Iris event reports every change and is published only while something listens to it. Notifying allocates nothing.
- `VaultInstance` (`Vault.CreateInstance()`, `CreateInstance(owner)`): one entity's own Runtime fields over a Vault's shared authored data, with the Vault's read, write, reset, subscribe and save API, ending when disposed, when its owner is destroyed or with the session.
- `Vault.Capture()` and `Restore(snapshot)`, also on instances: a `VaultSnapshot` of the Runtime fields changed this session, keyed by the fields' stable integer values, and a restore that skips and counts entries that no longer fit (`VaultRestoreResult`). Snapshots hold numbers, text, true/false, vectors, colors and rotations.
- Timeline integration (`Threadforge.Threadlink.Timeline`, with `com.unity.timeline` installed): `VaultMarker` sets Runtime fields when the playhead reaches it, on a `VaultTrack` bound to a `VaultReceiver`, which applies markers to its Vault or to an assigned `VaultInstance`. Markers apply only while a session runs; values a Vault cannot take are logged and the rest still apply.
- `VaultAnimationEvents` (**Add Component ▸ Threadlink ▸ Vault Animation Events**): animation events whose function is `ReceiveVault` pass their Vault, Animator and `AnimationEvent` to subscribers as a `VaultAnimationEvent`.
- Live Runtime values: in Play mode a Vault's Inspector, and the Vault page, shows each Runtime field's current value beside its authored value with changed fields highlighted, and the Runtime monitor lists each changed Vault's changed values. In the Editor, `VaultField.ToString()` returns the field's generated name, so messages name fields.
- **Migrate All** on the Vault page: applies the explicit authoring migration of every definition that needs one, with Undo, and saves them.
- `com.threadforge.threadlink.soap`, an optional package for the ScriptableObject architecture on Vaults (see its changelog).

### Changed

- `VaultFieldSetAsset` is now `Vault` (**Create ▸ Threadlink ▸ Vault**), Threadlink's designer-built data container, at schema version 2. Field sets from 4.1 open as version 1 Vaults that read no fields and fail validation until migrated: **Migrate All** on the Vault page, or **Apply Explicit Authoring Migration** in the Inspector, converts each field to an Authored field keyed by its stable value from the project's Vault field ID domains and ledger. A field set that names an unknown field is left unchanged and the migration names it. The Vault subsystem that prepares typed definitions is now `VaultAPI`: `VaultAPI.Get(definition)` and `VaultAPI.Prepare(definition)` replace `Vault.Get` and `Vault.Prepare`.
- `VaultField` is the stable integer value of its ID domain entry (`new VaultField(int)`, `Value`, `IsAssigned`) and serializable, so renaming an entry keeps every Vault and saved reference that uses it. `VaultFields` is generated with those values; ledgers written with name-based fields are upgraded when IDs regenerate.
- `Vault` stores its fields in a Unity-serialized dictionary from `VaultField` to `VaultValue`, each value stored with `[SerializeReference]` so it keeps only its own data. Built-in kinds are nested in `VaultValue` (`Integer`, `Float`, `Text`, `Vector3`, `Color`, `Rotation`, `ObjectReference` and others); projects add kinds by deriving from `VaultValue<T>` or `VaultValue.Stored<T>`. `VaultField` fields show a dropdown of the project's Vault fields, and values show a kind picker with single-line values beside it.
- Vaults are read directly from the asset: `Get<T>`, `TryGet<T>`, `Contains` and `Find`, falling back to the parent Vault, without allocating. `Vault` derives from `VaultAuthoring` and its authored data is read-only at runtime: it has no public way to change it, its parent has no public setter, and the Inspector shows it read-only in Play mode. The Vault validator warns about a value kind that holds a mutable reference type.
- `VaultAuthoring` holds the identity, authored version, validation and migration shared by every Vault asset; `VaultAsset<T>` adds preparation into a runtime value. Existing assets keep their data. A new asset records its type's current schema version when it is created (`VaultAuthoring.Awake`; call the base method when overriding it).
- Content ID, Vault field, Vault value, `[MinMaxRange]`, `AnimatorHash` and ID domain entry drawers have IMGUI paths beside their UI Toolkit ones.
- Editing an ID domain, engineering setting or other source no longer regenerates and recompiles on every change: `GeneratedIds.Request()` waits for edits to settle, and `GenerateAll()` imports its files together so scripts compile once. **Generate now** in an ID domain's Inspector generates every ID.

### Removed

- `VaultFieldSet` and preparing field sets with `Vault.Get`: Vaults have no runtime copy. Read the `Vault` asset instead.
- The authoring `Set`, `Remove` and public `Parent` setter of field sets; Vaults are authored in the Inspector, and `Vault.Set` changes only Runtime fields.
- `VaultValueKind` and `VaultFieldSetAsset.Entry`: a Vault value's kind is its `VaultValue` type.

### Fixed

- The package no longer contains a folder `.meta` file without its folder, which Unity reported in projects that installed it.

## [4.1.0]

### Added

- `VaultFieldSetAsset` (**Create ▸ Threadlink ▸ Vault ▸ Field Set**): a Vault definition designers build without code, a list of `VaultFields` keys with typed values (numbers, text, vectors, colors, rotations, Unity object references), optionally inheriting from a parent set. Read it with `Vault.Get(set).Get<T>(VaultFields.Name)`.
- Generated Vault mapping: in a `partial` class deriving from `VaultAsset<T>`, Threadlink generates `BuildRuntime` from the serialized fields; in a `partial` `VaultVariant<T>`, it generates an override field per value with `BuildDefault` and `ApplyOverrides`. When `T` is an empty `partial` type, Threadlink generates its read-only properties and constructor from the definition's fields. Diagnostics TL0002 to TL0004 explain a definition it cannot map.
- The Workspace's **Vault** page is a browser: search, create, duplicate and delete definitions, and edit the selected one beside the list. **Assets ▸ Threadlink ▸ Open in Vault Page** and the Inspector's context menu open a definition there.
- `ProjectSetup` and the Hub's **Set Up Project**: the `Threadlink User` folders, a `Threadlink.User` assembly for project code and a `Threadlink.User.Generated` assembly for generated IDs, each referencing the installed Threadlink runtime assemblies. The **Project setup** validator reports what is missing.
- `VaultFieldSet.Count` and `Contains`; field sets also hold Unity vectors, colors, rotations and object references.
- `WorkspaceWindow.Refresh()` rebuilds the current page of open workspaces.
- Chronos: game time for the session. `Chronos.Pause()` returns a claim, and the game is paused while any claim is held; `TimeScale` is the scale while not paused; `Playtime`, `SetPlaytime` and `CountsPlaytime` count real time played. `PauseChanged` is announced on Iris.
- `Iris.DriveFramesExternally()` with `RunUpdate`, `RunFixedUpdate` and `RunLateUpdate`, for simulations that decide when frames happen.
- `Content.AssetsOf<T>()`: the mapped assets of a type, without loading them. Applying the Content mapping records each asset's main type in `ContentSettings.AssetTypes`.
- The **Scenes** dropdown in the main toolbar opens any Build Profile or Addressables scene (`ScenesToolbar`).
- `[MinMaxRange(min, max)]` draws a `Vector2` or `Vector2Int` as a range slider; `AnimatorHash` holds an Animator parameter or state by name and hash.

### Changed

- `VaultAsset<T>.Schema` defaults to a GUID derived from the runtime type `T`, and `SchemaVersion` to 1; override them only to pin the schema or to version the authoring layout.
- Generating IDs gives the generated folder its own assembly, `Threadlink.User.Generated`, when no assembly definition compiles it, and adds any missing Threadlink runtime references to the assembly that does.

## [4.0.0]

### Added

- Workspace **Configuration** page: every configuration asset by category (Threadlink settings, Addressables, input, Localization, rendering) with Select, Create, Move to folder and a folder choice per asset kind.
- Asset folders (`AssetLocations`): new configuration assets go to the engineering or design configs folder, `Threadlink User/Engineering/Configs` and `Threadlink User/Design/Configs` by default, or a folder chosen per kind. The choices are stored in `ProjectSettings/ThreadlinkAssetLocations.asset`.
- `ConfigSource` and `ConfigAsset` for packages and projects to add their own configuration assets, and `ConfigUI` rows for Workspace pages.
- Workspace **Rendering** page: the active pipeline, the default and per-quality-level pipeline assets, installing the Universal or High Definition Render Pipeline, creating pipeline assets, and moving pipeline and renderer assets (`RenderPipelineKind`).
- Addressables settings can be created in the engineering configs folder from the Workspace.

### Changed

- `ThreadlinkSettingsAssets.Folder` is replaced by `ThreadlinkSettingsAssets.Location(type)`. Settings assets are found wherever they are in Assets, and new ones are created in their location's folder.
- `ThreadlinkSettingsAssets.Preload` is public.

### Fixed

- Opening a Threadlink page in Project Settings no longer leaves Unity's other settings pages with the Threadlink background. The theme applies to the page's own element (`ThreadlinkTheme.Host`), not to the root the Settings window shares between pages.

## [3.0.0]

### Changed

- Content loading moves from `Threadlink` to its own class: `Content.LoadAsync`, `LoadAllAsync`, `InstantiateAsync`, `LoadSceneAsync`, `Content.Map` (was `MapContent`) and `Content.UseBackend` (was `UseContentBackend`).
- `Iris.Publish` delivers to every listener and logs a listener that throws instead of stopping. `Iris.Notify` is removed; `Iris.TryNotify` is `Iris.TryPublish`.
- `Threadlink.Begin` is `Threadlink.BeginOperation`; `DiagnosticsOptions.Traces` is `RecordTraces`.
- `VaultRecord<T>.Version` is `SchemaVersion`, as on every Vault source.
- `InlineLayout.HEADER_BYTES` and `NativeAllocator.DEFAULT_ALIGNMENT` are `HeaderBytes` and `DefaultAlignment`.

### Removed

- `Threadlink.Get<T>()`: `Add<T>()` returns the subsystem already present.
- `Threadlink.Current`: use `Threadlink.Instance`, `TryGetSingleton` or `IsDeployed`.
- `ResourceRequest<T>.Release()`: dispose the request, or await `ReleaseAsync()`.
- `VaultFieldSet.Get<T>(string)`: read fields by their generated `VaultField`.
- `EventBus`, `AsyncEventBus` and `Iris.Bus`/`AwaitedBus` are internal.

## [2.0.0]

### Removed

- `OnInitialize`, `OnShutdown` and `Require<T>()`, obsolete since 1.1.0. Set up a subsystem in `OnSubsystemBoot`, use other subsystems through their `Instance` in `OnSubsystemInit`, and mirror both in `OnSubsystemDeinit` and `OnSubsystemShutdown`.
- `ResourceOwner` and `StableId`, which nothing in the framework used. Dispose resources with `using`, or bind subscriptions and content to their game object with the owner-bound APIs.

## [1.1.0]

### Added

- Two-phase startup: every subsystem boots (`OnSubsystemBoot`: its own state and Iris subscriptions), then every one initializes (`OnSubsystemInit`: connects to the others through `Instance`, in any order). Shutdown mirrors it with `OnSubsystemDeinit` and `OnSubsystemShutdown`. No subsystem declares a startup order.
- Iris boots and initializes before every other subsystem and is the one subsystem available while others boot. Using any other subsystem from `OnSubsystemBoot` fails with the fix in the message.
- Framework events on Iris: `ThreadlinkReady`, `SubsystemFailed`, `SessionEnding` and `ContentLoadFailed`.
- `Iris.TryNotify` delivers a notification when Iris is available and returns false otherwise.
- `SubsystemState` gains `Booting` and `Booted`. `Threadlink.DeployIsolated()` sessions start a subsystem another one uses on first use.

### Changed

- `TryGetSingleton` never starts a subsystem, and is true from the initialization phase on.
- The Runtime monitor's graph shows the subsystems each one uses while it initializes ("Uses").

### Deprecated

- `OnInitialize`, `OnShutdown` and `Require<T>()`. They still work: a subsystem that overrides `OnInitialize` is initialized as soon as another uses it, and `Require` still rejects cycles.

### Fixed

- A test session with Iris inside Play mode no longer removes the running session's frame callbacks when it ends.
- Content mapped while a subsystem boots joins the running catalog.

## [1.0.0]

First release.

### Added

- The Threadlink core: subsystem registration by source generator, synchronous deployment before the first scene, demand-driven dependencies with cycle detection, isolated cores for tests and tools.
- Iris: synchronous events, awaited events and requests on UniTask (zero-allocation pooled async), frame callbacks, owner-bound subscriptions.
- Content loading by generated IDs through Addressables, with owner-bound requests. The Content mapping (Workspace ▸ Content) ticks Addressables entries; three read-only dictionaries in Content settings map `ContentAssetId`, `ContentPrefabId` and `ContentSceneId` to Addressables references, generated as `ContentAssets`, `ContentPrefabs` and `ContentScenes`. Prefabs load or instantiate as a GameObject or a root component; Addressables labels generate `ContentLabels`. Addressables stays the source of truth for groups and delivery.
- Vault: typed definitions (`VaultAsset<T>`, `VaultVariant<T>`) with overrides, validation and typed field keys.
- Generated typed IDs for scenes, input, audio categories and achievements, and project-defined ID domains (enumerations, random domains and Vault fields) with stable values and tombstones.
- Engineering settings in Project Settings ▸ Threadlink, read-only in the Inspector and preloaded in players.
- The Workspace: Hub, Runtime monitor with animated data-flow lines, Code Generation, Content, Vault and Validation pages, in the Threadlink theme.
- Memory toolkits: native allocation, hashing and inline collections.
