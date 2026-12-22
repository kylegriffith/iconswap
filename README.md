# IconSwap

A Windows app for replacing the icons on your Start Menu, Desktop, and taskbar shortcuts, and keeping them that way after app updates.

> **Status:** early development. There is nothing to install yet.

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

## License

[MIT](LICENSE)
