# GCenter

[Download GCenter.exe](https://github.com/Gorstaks/GCenter/releases/latest/download/GCenter.exe) for Windows with .NET Framework 4.8. The desktop app needs no Git checkout, GitHub token or browser for package management.

## Using the desktop app

1. Choose a project. **Download** lists supported assets from its latest stable GitHub release. Choose one to save it and open its folder in Explorer.
2. **Install** and **Update** appear for recognized setups from Behavedr, Ceprkac, GBrowser, GIDE and GTalk Flutter. GCenter downloads the installer, checks the file size and SHA-256 against GitHub, submits it to Windows Attachment Services and requests confirmation before starting interactive setup.
3. Finish the installer. GCenter refreshes the catalog when setup exits. Use Refresh after a reboot or if an installer starts a separate process.

Other downloads are never launched automatically. GitHub and README buttons open the browser. Downloaded packages remain under %LOCALAPPDATA%\GCenter\Downloads. Delete old downloads there when no longer needed.

The Updates view compares registered Windows uninstall entries with numeric GitHub tags. Portable apps are not tracked. GTalk has used different tag and installer versions. Use Check installer to compare the downloaded package version. GCenter itself currently requires a manual update.

## Limits

Only public Gorstaks repositories are listed. Downloads require a stable release asset with a GitHub SHA-256 digest and a supported filename. A matching digest confirms the file matches GitHub's metadata. It does not establish publisher trust. Check Windows prompts before continuing. Catalog snapshots are available offline. Downloads and updates require GitHub access and are subject to API rate limits.

The separate Catalog.html is a read-only browser catalog with links. Desktop integration requires GCenter.exe.

## Building and testing

Run build.ps1 on Windows with .NET Framework 4.8. UpdateSeed.ps1 refreshes the bundled catalog and Catalog.ps1 regenerates the HTML edition. Optional install.ps1 copies GCenter.exe to the current user's Programs directory.

TestLayout.ps1 checks WPF controls and version logic. TestPackages.ps1 uses PowerShell 7 to validate live installer selection and download GIDE to a temporary directory, verify its digest and exercise mismatch rejection. It does not launch setup.
