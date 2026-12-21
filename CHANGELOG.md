# Changelog

All notable changes are documented here. The project follows
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/).

## [1.5.0] - 2026-12-21

### Added

- Closing the Windows window now hides it to the notification area while
  audio capture and UDP sending continue.
- Closing the macOS window now hides it to the menu bar while reception and
  playback continue.
- Tray and menu-bar menus provide Show and Exit actions.

## [1.4.0] - 2026-12-21

### Added

- SoundBridge vector identity, Windows `.ico`, and macOS `.icns` icons.
- Windows 11 Per-Monitor V2 DPI manifest.
- Bundled Apple Silicon Java runtime packaging with integrity verification.
- One-click macOS diagnostic launcher and startup log.
- Protocol, architecture, privacy, and troubleshooting documentation.
- GitHub Actions builds for Windows and macOS artifacts.

### Changed

- Audio packets are 5 ms instead of 10 ms. A packet is now below the common
  Ethernet MTU, avoiding IP fragmentation.
- Windows buffering adapts from 15 ms to 40 ms based on underrun history.
- macOS prebuffers five packets (25 ms) and detects a new sender source port.
- Capture device changes automatically recover instead of leaving a stale
  error status.

### Fixed

- A macOS launcher path mismatch that placed the Java runtime one directory
  above the expected location.
- Stale sequence state after a Windows reconnect could prevent new audio from
  being played.

## [1.0.0] - 2026-12-04

- Initial direct UDP Windows-to-Mac audio prototype.
