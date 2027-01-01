# GCenter

[Download GCenter.exe](https://github.com/Gorstaks/GCenter/releases/latest/download/GCenter.exe) to browse, install and update Gorstaks projects on Windows. The desktop app needs .NET Framework 4.8 and a writable folder. You can browse the cached catalog offline. Downloads need a connection.

**Closing the window can leave GCenter running.** Use the tray menu to review automatic updates or exit. An installer already in progress may still finish. Each package can have different permissions, services and uninstall behavior. Review those before choosing [Update All](#update-all).

[Manage projects](#managing-projects) · [Removal and maintenance](#uninstall-silent-install-and-maintenance)

## Install

Download the latest version from [GitHub Releases](https://github.com/Gorstaks/GCenter/releases/latest).

Choose one installation method in PowerShell. Add the Gorstaks bucket once per Windows account, then run the install command.

**WinGet**

```powershell
winget install --id Gorstaks.GCenter --exact --source winget
```

**Scoop**

```powershell
scoop bucket add gorstaks https://github.com/Gorstaks/scoop-bucket
scoop install gorstaks/gcenter
```

**Chocolatey** (administrator PowerShell)

```powershell
choco install gorstaks-gcenter
```

Chocolatey currently lists 0.9.3. Its version number differs from the GitHub release series. Check [GitHub Releases](https://github.com/Gorstaks/GCenter/releases/latest) for the current build.

Use the same manager for updates.

- `winget upgrade --id Gorstaks.GCenter --exact --source winget`
- `scoop update gorstaks/gcenter`
- `choco upgrade gorstaks-gcenter`

For a Scoop copy, leave GCenter automatic updates off and update through Scoop.

## Tray and automatic updates

Close or minimize GCenter to keep it in the Windows notification area. Double-click the icon to reopen it. Right-click for **Check for updates now**, **Automatic updates**, **Last automatic check**, or **Exit**. Launch with the --tray argument to start with the window hidden. Right-click the hedgehog tray icon and check **Start with Windows** to open GCenter in the tray at sign-in. This creates a GCenter shortcut in your Windows Startup folder pointing to the current executable with --tray. Uncheck the option to remove it. Choose a stable location for the executable first.

Automatic updates are opt-in per Windows user. Select **Auto updates** in the sidebar or **Automatic updates** on the tray menu. When enabled, GCenter checks when it starts and every six hours while running. The check uses public GitHub releases. Turning the option off cancels pending automatic work. An installer already running can finish. Results are saved in %LOCALAPPDATA%\GCenter\last-check.txt.

Only supported installed apps and packages with known versions qualify. The updater verifies the release file and uses Windows Attachment Services. Only enable it if you trust the Gorstaks account to publish executable code, including unsigned installers. GitHub checksums are not independent publisher signatures.

- Conventional installers run in unattended mode with no automatic reboot. Windows can still request elevation or block execution. Detected open apps are deferred. GTalk may need an installer download to compare its product version.
- Managed portable apps and packages switch to the new version. System tools still require Run setup to change Windows settings, accounts or services.
- GCenter replaces itself last and reopens in the tray if the window was hidden. A backup remains beside the executable. After a self-update the next automatic check is scheduled six hours later.

## Update All

Select **Update All** at the bottom of the sidebar. GCenter checks registered Windows apps and managed packages across the whole catalog, regardless of search or category. It reuses GitHub checks from the last five minutes to conserve API requests. Use **Refresh** first to force fresh checks.

Review the list, then choose **Start updates**. Downloads and installations run one at a time. Windows installers still ask for confirmation. Decline one installer to skip it, or use **Cancel remaining updates** during a download to stop the queue. Completed updates are retained. Individual failures are reported without blocking later items.

GTalk can require an installer download to check its product version. System tool updates replace package files only. Use **Run setup** separately to apply system changes. Manual Update All shows results before its own update and asks before restarting. Apps outside the supported catalog and untracked portable copies are excluded.

## Updating GCenter

Starting with 0.5.0, startup and **Refresh** check the latest stable release of GCenter first. Choose **GCenter updates** in the sidebar, then **Update GCenter** when available. Confirm the replacement and restart. The previous executable remains beside it as a uniquely named .bak file. If replacement or starting the new process fails, GCenter attempts to put the old executable back. A crash after the new process starts requires manual recovery. Close GCenter before restoring a backup.

Version 0.4.0 requires one manual upgrade. Use Download on the GCenter project in that version and run the new file from a writable folder.

## Managing projects

Use **Install**, **Install package**, or **Update** for the selected project. **Download** saves an individual release asset without installing it. GitHub and README links open a browser.

| Release type | How it works |
| --- | --- |
| Behavedr, Ceprkac, GBrowser, GIDE, Gnyida, GTalk | Confirm the Windows installer and complete its prompts. GCenter checks registered uninstall entries. GTalk release tags have differed from file versions, so Check installer compares the downloaded version. |
| Benchmark, DriversGet, GVPN, Harmony | Keeps versioned portable applications, including the DriversGet configuration. Use Launch installed to run the selected version. GVPN can install drivers and change networking on first launch. |
| Guardian, NanoAV, PasswordRotator, ScriptKiddieShield, Sentinel, SentinelTwo | Installs a managed copy. Run setup separately to apply system changes. These tools can affect account access, networking, services and policies. Read each project's instructions, including any required uninstall steps, before confirming. |
| ZIP archives and single-file packages | Extracts or stores files and tracks the active version. Open files to use them. Hrvatski also offers Run setup. Script collections, extensions, templates and deployment bundles require their own configuration. |
| GorstakOS | Download only. GCenter does not flash drives or install an operating system. |
| Script and package projects without a release | **Install package** downloads the GitHub source archive of the latest commit. Every file must match the commit's git blob IDs before it is installed. The version is the commit time. |
| Other projects without a release | Listed with "No release" and no install action. |

Managed versions refer to the files installed by GCenter. They do not prove a system service or configuration has been updated. Existing unmanaged portable copies are separate. Old package folders remain available. Changes inside an old folder are not migrated automatically.

GCenter stores apps under %LOCALAPPDATA%\GCenter\Apps and downloads under %LOCALAPPDATA%\GCenter\Downloads. It switches the current package only after completion. Release assets require a matching GitHub SHA-256 digest and supported filename. Windows Attachment Services checks downloaded files. Digest verification establishes consistency with GitHub metadata, not publisher identity.

Only public Gorstaks repositories are listed. Catalog snapshots are available offline. Downloads and updates require GitHub access and are subject to API rate limits. Catalog.html is a separate browser catalog.

## Uninstall, silent install and maintenance

- **Uninstall** removes the selected app. Installer-based apps run the uninstaller registered with Windows after you confirm the exact command. Managed portable apps, packages and system tools have their folder under %LOCALAPPDATA%\GCenter\Apps and their downloads deleted. System tools keep any services, tasks, firewall rules and policies applied by Run setup, so follow the project's own uninstall steps first. GCenter will not remove itself.
- **Silent install** installs or updates an installer-based app without its wizard. GCenter identifies the installer (Inno Setup, NSIS, WiX Burn or MSI) from signatures in the file and uses matching switches. If it cannot tell, it stops. Add a line `Name=arguments` to %LOCALAPPDATA%\GCenter\silent-args.txt to set switches for an app yourself. Windows can still ask for elevation.
- **Switch version** returns a managed package to the previous kept version. Update All and automatic updates offer the newer release again. **Remove old versions** deletes the kept versions of one package.
- **Maintenance** in the sidebar checks every managed package for broken or missing versions, shows the install history, removes all old versions, and removes broken folders.
- **System Restore point.** Before Run setup on a system tool, GCenter offers to create a restore point. Windows asks for administrator approval, and by default allows one point every 24 hours.
- **History** is stored in %LOCALAPPDATA%\GCenter\history.log.
- **Search filters.** Type `is:update`, `is:installed`, `is:available`, `is:pinned`, `is:managed`, or `kind:portable`, `kind:setup`, `kind:package`, `kind:system` in the search box. Other words match the project name.

## Development

Source is in src, tests in tests and catalog maintenance scripts in tools. Run build.ps1 on Windows with .NET Framework 4.8. It writes GCenter.exe to the repository root. version.txt is the single version source. build.ps1 stamps it into the assembly, window title and SignPath configuration (`build.ps1 -StampOnly` stamps without compiling). Add a section for the version to docs\CHANGELOG.md.

## Releases

Pushes and pull requests to main run **Build & Test** (version stamp and changelog checks, compile, layout, smoke, tray, replacement, uninstall and package tests). When a push passes, **Release** builds the exact commit and, if version.txt names a version with no GitHub release yet, publishes `v<version>` with GCenter.exe, SHA256SUMS.txt and the changelog section as notes. It then downloads the release and checks the bytes against the build. Existing releases are never changed. To ship a new version, bump version.txt, add its changelog section, run build.ps1, and push. The release stays unsigned until the SignPath workflow is approved. tools\UpdateSeed.ps1 and tools\UpdateTags.ps1 refresh the bundled catalog and release inventory. tools\Catalog.ps1 regenerates Catalog.html. Optional install.ps1 copies GCenter.exe to the current user's Programs directory.

tests\TestLayout.ps1 checks WPF controls and version logic. tests\TestManaged.ps1 uses authenticated GitHub CLI to check the live release matrix and tests package transactions, archive path handling and rollback with temporary files. tests\TestUninstall.ps1 checks uninstall command parsing, path containment, version switching, pruning and installer detection offline. tests\TestPackages.ps1 verifies a live GIDE download and checksum mismatch rejection. Run each test in a fresh PowerShell 7 process. Windows CI additionally exercises desktop startup, tray hide and restore, the embedded hedgehog icon, temporary shortcut creation and removal, automatic update eligibility, and replacement of a running test copy.
## Code signing policy

Original project code is available under the [MIT license](LICENSE). Third-party components and artwork retain their own terms. See the [Code signing policy](SIGNING.md) for the proposed signing process, privacy information and removal instructions. No application has been submitted by this workflow. Existing downloads have not been signed through this workflow.

## Legal disclaimer

Installing or updating a package runs third-party software and can change files and settings. Review the publisher, package terms and automatic update preferences before enabling unattended updates.

This project is provided as is. To the extent permitted by law, the authors and contributors disclaim warranties and liability for harm arising from its use. This notice does not change any applicable license or limit rights that the law protects.
