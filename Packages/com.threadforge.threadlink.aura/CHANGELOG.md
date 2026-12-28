# Changelog

All notable changes to this package are documented in this file. The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and versions follow [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [5.7.1]

Part of the Threadlink 5.7.1 release.

## [5.7.0]

Requires Unity 6000.7. The headless one-shot check waits for audio completion with a real-time deadline.

## [5.6.0]

### Fixed

- Voice and category fades reject non-finite gains and durations. Reconfiguring a category supersedes any pending volume fade.

## [5.5.0]

No changes; released with the framework's shared version.

## [5.4.1]

### Fixed

- Unity 6000.6.12 reported "Script error (AuraEngine): Start() can not take parameters." Aura's private playback method shared the `Start` message name; it is renamed, so nothing changes for callers.

## [5.4.0]

### Added

- `Aura.PlayOneShot(cue[, position | emitter])` (and `AuraEngine.PlayOneShot`): plays a cue the caller never controls, such as a footstep or an impact, and returns whether a voice started. It respects category and cue voice limits like `Play`, but returns no `PlaybackHandle`, so its bookkeeping is pooled and a warm call allocates nothing.
- The **Audio** Workspace page: every audio cue in the project grouped by category and edited beside the list, with **New** (in the design folder's `Audio`), Duplicate, Delete, each cue's validation state and a button to Aura's settings. The Audio validator reports cues Aura would refuse to play.

## [5.3.0]

No changes; released with the framework's shared version.

## [5.2.0]

### Added

- Aura owns the game's `AudioListener`. It creates one at startup on a hidden object that persists across scenes, so a project needs no listener of its own, and disables every other enabled listener it finds at startup and after each scene load (with a warning naming it), giving them back at shutdown. Place it with `Aura.FollowListener(transform)`, which keeps it on a transform until the transform is destroyed, or `Aura.DriveListener(position, rotation)` (or position or rotation alone) for a pose set each frame. `Aura.Listener` and `Aura.ListenerTarget` report it, and the Runtime monitor shows its pose and target.

### Changed

- `Aura.UseListener(listener)` is obsolete: it now makes Aura's listener follow that listener's transform and disables the listener passed in.
- Playing a sound with Aura's listener disabled or destroyed throws, naming the cause.

## [5.1.0]

No changes; released with the framework's shared version.

## [5.0.0]

### Changed

- The audio category dropdown also draws in IMGUI inspectors, such as Odin's.

### Fixed

- The package no longer contains a folder `.meta` file without its folder, which Unity reported in projects that installed it.

## [4.1.0]

### Added

- **Audio Zone** (`AudioZone`): lowers audio categories as the listener approaches, optionally playing a looping cue at its position. `Aura.ZoneLowering(category)` reports the current lowering.

## [4.0.0]

No changes; released with the framework's shared version.

## [3.0.0]

### Changed

- `AudioCue.Category` is the cue's `AudioCategory`; the serialized name is `CategoryName` (was the `Category` string field). `CategoryId` is removed. Existing cues keep their category.
- `AuraPlaylist.StartPlaylist` is `Play`. `PlaybackHandle` is created only by Aura.

## [2.0.0]

No changes; released with the framework's shared version.

## [1.1.0]

### Added

- `MusicChanged`, `VolumeChanged` and `MuteChanged` on Iris.

### Changed

- Aura and scene music use the two-phase lifecycle: the content library is reached while initializing, not on the first mapped cue.

## [1.0.0]

First release.

### Added

- Aura audio: cues, categories, voice limits, fades, music channel, playlists, ambience and scene music.
