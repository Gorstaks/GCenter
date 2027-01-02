# Changelog
## [0.2.0] - 2027-01-02
### Changed
- TrimKit is now a portable .NET Framework 4.8 app with releases (0.0.2). GCenter offers it for install and update instead of listing it as source only.
### Fixed
- Installing any ZIP or source-archive package failed with "Unable to cast COM object … IAttachmentExecute … E_NOINTERFACE". Files are extracted on a thread-pool (MTA) thread, and Attachment Services only works on an STA thread. Marking now runs on an STA thread. Since 0.1.9 this broke every script and package project, because they all install from source archives.
- Release file selection ignored repository topics, so TrimKit was treated as a ZIP package and shown as Manual. TrimKit is now a portable app in the built-in list.
## [0.1.9] - 2027-01-02
### Changed
- Script and package projects no longer publish GitHub releases. GCenter installs them from the GitHub source archive of the latest commit. The archive is pinned to that commit, and every file must match the git blob ID GitHub reports for it. The file set must match the commit exactly. The installed version is the commit time (yyyy.M.d.HHmm UTC), so packages installed from the old 0.0.x releases show as updates.
- Source checks use two GitHub API calls per project: the latest commit and its file list. ETag conditional requests make repeat checks free. Set `GH_TOKEN` for a higher quota.
- Projects without an installable release that are not packages are listed with "No release" and no install or update action. tools\UpdateTags.ps1 marks own repositories without a release as `source`. A release counts only when one of its files is named after the repository. news-portal's article archives and the Antivirus tool released from C are not GCenter packages. This fixes the live release test, which had failed since C published Antivirus-v0.0.1.
### Fixed
- Archives containing two files whose names differ only by letter case (allowed by git, not by Windows) failed to extract. Identical twins are now skipped. Twins with different content are refused.
## [0.1.8] - 2026-12-30
### Fixed
- GCenter now uses Windows TLS defaults for GitHub requests. This fixes secure channel errors during refresh, downloads and installation without requiring GCenter.exe.config.
## [0.1.7] - 2026-12-26
### Fixed
- Refresh missed releases published within 6 hours of the last check. The whole refresh was throttled, including the CDN catalog and the release-page check, which use no API quota. Refresh now always checks; the tray keeps its own 6-hour background schedule.
- The GitHub API is only the fallback: it is called when the release-page check fails (it used to show "Release unknown") or when a release has no SHA256SUMS.txt. Update All now uses the same release-page check instead of always calling the API.
## [0.1.6] - 2026-12-24
### Fixed
- A cache written by 0.9.x (no repository topics) is no longer served by the throttled update check. It grouped every project into Other and left the category tabs empty. The bundled seed catalog now carries topics as well, so offline grouping matches the live catalog.
## [0.1.5] - 2026-12-24
### Changed
- Category tabs (Security, Networking, ...) and install kinds (Setup, Portable, System tool, ...) now derive from each repository's GitHub topics instead of hardcoded project lists. Repos without matching topics land in Other.
- GGuard appears under Security and installs from its exe release; scoop-bucket is listed under Development.
- Version numbering corrected: the 0.9.x releases were really 0.1.0-0.1.4, so this release is 0.1.5. Builds running 0.9.x do not auto-update to 0.1.5 (downgrade protection); install 0.1.5 once manually.
## [0.9.4] - 2026-12-24
### Changed
- Update checks and the project catalog no longer depend on the rate-limited GitHub API. The catalog loads from `catalog.json` over GitHub's CDN, release tags come from the `/releases/latest` redirect, file lists from the expanded assets page, and SHA-256 digests from the release's `SHA256SUMS.txt`. Releases without a sums file fall back to one API call per app per check window.
- Update checks are throttled to once every 6 hours; the cached catalog is served between checks.
- `GH_TOKEN` (or `GITHUB_TOKEN`) authenticates the remaining API calls when set, and ETag conditional requests make repeat calls free.
## [0.9.3] - 2026-12-22
### Fixed
- Show project descriptions in the list and keep complete Gnyida and GorstakOS descriptions after refresh.
- Distinguish installed versions, bundled tags and checked GitHub releases. Refresh also rescans local installations when offline.
- Recognize additional Windows installations including Gorstak-published Sentinel and TrimKit. Use the original installer to update these external copies.
## [0.9.2] - 2026-12-21
### Fixed
- Self-update no longer fails with "being used by another process" when an antivirus or EDR scans the new GCenter executable. GCenter waits up to about 15 seconds for the file to be released before it verifies, renames and starts the new build.
- A failed self-update deletes its staged `GCenter-<id>.exe` copy instead of leaving it beside the executable.
## [0.9.1] - 2026-12-21
### Fixed
- Installed apps registered with the version in their Windows name, such as "Gnyida 4.2.1", are now detected. Before, they showed as not installed, so Uninstall, Update and Launch installed did not appear for them. Names like "Name v1.2" and "Name 1.2 (x64)" also match. Other products that only start with the project name, such as "Name Agent", still do not.
- Update All clears the stored uninstall command before it detects apps again.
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

