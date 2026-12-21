# Changelog
## [0.9.0] - 2026-12-21
### Added
- Uninstall for installer-based apps (runs the uninstaller registered with Windows) and for managed packages (deletes the managed folder and downloads).
- Silent install for installer-based apps. GCenter detects Inno Setup, NSIS, WiX Burn and MSI installers from file signatures and uses the matching switches. Add `Name=arguments` lines to `%LOCALAPPDATA%\GCenter\silent-args.txt` to override.
- Switch to the previous kept version of a managed package, and remove old versions.
- Maintenance window: check installs, view history, remove all old versions, remove broken folders.
- Optional System Restore point before running system tool setup.
- Search filters: `is:update`, `is:installed`, `is:available`, `is:pinned`, `is:managed`, `kind:portable|setup|package|system`.
- Install history in `%LOCALAPPDATA%\GCenter\history.log`.
### Changed
- Source files moved to `src`, tests to `tests`, catalog scripts to `tools`.
- `version.txt` is the single version source. `build.ps1` stamps it into the assembly, window title and SignPath artifact configuration.
- Build & Test runs on every push and pull request. Release publishes an unreleased version after its exact commit passes Build & Test.

