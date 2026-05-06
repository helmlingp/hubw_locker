# Third-Party Notices

This product includes third-party software packages.

## Source of truth

Resolved package versions are recorded in [obj/project.assets.json](obj/project.assets.json) after restore/build.

## Direct package dependencies

The following packages are referenced directly by [hubw_locker.csproj](hubw_locker.csproj):

- CommunityToolkit.Mvvm (8.*)
- CommunityToolkit.WinUI.Lottie (8.2.250604)
- Microsoft.Graphics.Win2D (1.*)
- Microsoft.WindowsAppSDK (1.8.*)
- Microsoft.WindowsAppSDK.WinUI (1.8.*)
- Microsoft.Web.WebView2 (1.*)
- Microsoft.Windows.SDK.BuildTools (10.*)
- Microsoft.Extensions.Configuration.Binder (8.0.0-preview.2.23128.3)
- Microsoft.Extensions.Configuration.EnvironmentVariables (8.0.0-preview.2.23128.3)
- Microsoft.Extensions.Configuration.Json (8.0.0-preview.2.23128.3)
- System.Management (10.0.7)
- System.ServiceProcess.ServiceController (10.0.0)
- System.Security.Cryptography.ProtectedData (10.0.0)
- TaskScheduler (2.12.2)
- WinUIEx (2.9.0)

## License and notice retrieval

To review package licenses and notices:

1. Restore/build the project.
2. Inspect package metadata on NuGet for each resolved package/version.
3. Include any required attribution text from package NOTICE/license files in your deployment/compliance process.

> Maintainers: update this file when dependencies change.
