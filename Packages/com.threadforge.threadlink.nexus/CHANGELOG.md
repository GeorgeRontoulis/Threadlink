# Changelog

All notable changes to this package are documented in this file. The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and versions follow [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [5.7.1]

### Fixed

- Shutdown starts unloading every remaining scene before waiting for native cleanup. All pending unloads are awaited, and failures are reported together.

## [5.7.0]

Requires Unity 6000.7.

## [5.6.0]

### Fixed

- A pre-cancelled curtain fade leaves coverage and ongoing fades unchanged, including instant transitions. Infinite durations are rejected.

## [5.5.0]

No changes; released with the framework's shared version.

## [5.4.1]

No changes; released with the framework's shared version.

## [5.4.0]

### Fixed

- Two claims on a scene whose load was still pending could throw "Already continuation registered" when the scene backend's load accepts only one awaiter (any `async` method does). The load is now shared with `Share()`.

## [5.3.0]

No changes; released with the framework's shared version.

## [5.2.0]

No changes; released with the framework's shared version.

## [5.1.0]

### Added

- Curtains: `Nexus.UseCurtain(ISceneCurtain)` covers every transition, closing before the next scene loads and opening after presentation or failure. `FadeCurtain` is a full-screen colour fade in unscaled time with no Canvas, camera or render pipeline dependency.

### Fixed

- Hiding a scene no longer deactivates objects that were moved out of it into another scene, such as a player carried from a held scene into the next level.
- A presented Addressables scene becomes the active scene, as Build Profile scenes already did, so objects created afterwards belong to it.

## [5.0.0]

### Changed

- The scene reference picker also draws in IMGUI inspectors, such as Odin's.

## [4.1.0]

No changes; released with the framework's shared version.

## [4.0.0]

No changes; released with the framework's shared version.

## [3.0.0]

### Changed

- `TransitionOutcome` is internal; `Nexus.AddScenes`, called by generated code, is hidden from IntelliSense.

## [2.0.0]

No changes; released with the framework's shared version.

## [1.1.0]

### Added

- `SceneTransitionStarted` and `SceneTransitionFailed` on Iris, alongside `SceneChanged`.

### Changed

- Nexus boots on its own and unloads its scenes while deinitializing, while their content is still available.

## [1.0.0]

First release.

### Added

- Nexus scene transitions, holds and transition steps for Build Profile and Addressables scenes.
