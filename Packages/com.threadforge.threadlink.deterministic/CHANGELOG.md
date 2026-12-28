# Changelog

All notable changes to this package are documented in this file. The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and versions follow [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [5.7.1]

Part of the Threadlink 5.7.1 release.

## [5.7.0]

Requires Unity 6000.7.

## [5.6.0]

### Fixed

- `FP.InverseLerp` and `FP.MoveTowards` keep the full distance across the Q32.32 range. Replays using previously saturated differences may produce different results. Update all participants together.

## [5.5.0]

### Added

- `StatelessRNG.Identity` is also a deterministic, order-sensitive 64-bit hash of its parts: start one with `new StatelessRNG.Identity(seed)`, add parts, and read the now public `Key`, to compare simulation states for replay, save and desync checks. `Identity.Add(bool)` adds 1 or 0.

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

No changes; released with the framework's shared version.

## [4.1.0]

No changes; released with the framework's shared version.

## [4.0.0]

No changes; released with the framework's shared version.

## [3.0.0]

No changes; released with the framework's shared version.

## [2.0.0]

No changes; released with the framework's shared version.

## [1.1.0]

No changes; released with the framework's shared version.

## [1.0.0]

First release.

### Added

- Fixed-point math and stateless seeded random streams.
