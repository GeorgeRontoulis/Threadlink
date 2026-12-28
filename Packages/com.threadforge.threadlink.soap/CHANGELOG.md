# Changelog

All notable changes to this package are documented in this file. The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and versions follow [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [5.7.1]

Part of the Threadlink 5.7.1 release.

## [5.7.0]

Requires Unity 6000.7.

## [5.6.0]

Updated dependencies and compatibility with Threadlink 5.6.0.

## [5.5.0]

No changes; released with the framework's shared version.

## [5.4.1]

No changes; released with the framework's shared version.

## [5.4.0]

No changes; released with the framework's shared version.

## [5.3.0]

No changes; released with the framework's shared version.

## [5.2.0]

No changes; released with the framework's shared version.

## [5.1.0]

No changes; released with the framework's shared version.

## [5.0.0]

### Added

- The package: an opt-in ScriptableObject architecture on Threadlink Vaults. Vault Runtime fields are its variables; `VaultReference<T>` reads a constant or a Vault field; `VaultEvent` and typed `VaultEvent<T>` channels deliver events to code and to `VaultEventListener` components; `VaultRuntimeSet<T>` assets track live objects; Vault binding components push field values to UnityEvents without code. Channel listeners and set contents live in the session, never in the assets, so nothing carries over between Play sessions.
