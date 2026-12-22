# IconSwap

A Windows app for replacing the icons on your Start Menu, Desktop, and taskbar shortcuts, and keeping them that way after app updates.

> **Status:** early development.

## Installing

Download `KyleGriffith.IconSwap-win-Setup.exe` from the [latest release](https://github.com/kylegriffith/iconswap/releases/latest) and run it. It needs no administrator rights, and .NET is included. There is no release yet if that page is empty.

The installer isn't code-signed yet, so Windows SmartScreen may warn about an unknown publisher. To continue, choose **More info**, then **Run anyway**.

To update, open **Settings** and click **Check for updates**.

Before uninstalling, click **Restore original** for the shortcuts you changed. Otherwise they keep their custom icons, which stay in `%LocalAppData%\IconSwap`.

## Building from source

You need Windows and the [.NET 10 SDK](https://dotnet.microsoft.com/download) or newer. Running the app and tests also needs the .NET 10 Desktop Runtime, which the .NET 10 SDK includes.

```
dotnet build
dotnet test
dotnet run --project src/IconSwap.App
```

After you change an icon, IconSwap keeps running next to the clock so it can put the icon back after app updates. While it runs, Windows locks the program files: right-click the tray icon and choose **Exit** before building again.

There is also a small command-line tool, mainly for testing:

```
dotnet run --project src/IconSwap.Cli -- list chrome
dotnet run --project src/IconSwap.Cli -- set "C:\path\to\Shortcut.lnk" "C:\path\to\logo.png"
dotnet run --project src/IconSwap.Cli -- restore "C:\path\to\Shortcut.lnk"
```

## Releasing

Push a version tag from `main`, for example `git tag v0.1.0` and `git push origin v0.1.0`. The release workflow tests the code, builds the installer and publishes it. Versions with a suffix, such as `v0.2.0-beta.1`, become pre-releases, which the app doesn't offer as updates.

To build an installer locally, run `./scripts/pack.ps1 -Version 0.1.0`.

## License

[MIT](LICENSE)
