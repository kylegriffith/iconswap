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

## License

[MIT](LICENSE)
