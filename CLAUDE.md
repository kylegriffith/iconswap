# IconSwap

A Windows desktop app that lets people replace the icons on their shortcuts (Start Menu, Desktop, pinned taskbar items) with bundled or user-supplied images, and keeps those choices applied after app updates overwrite the shortcuts (for example, Brave's updater restoring its own icon).

This is a public, open-source repo (MIT). It should look polished, install cleanly, and be easy for strangers to contribute to.

**About the owner:** knows Python and some JavaScript, is new to C#. Prefer clear code over clever code. When you introduce a C# or WPF concept that a Python/JS developer wouldn't know (records, `async`/`await` patterns, XAML bindings, COM interop, MVVM source generators), add a short comment or explain it in the PR description.

---

## Tech stack

- **.NET 10 (LTS)**, C#, target `net10.0-windows`
- **WPF** for the UI, with **WPF-UI** (NuGet: `WPF-UI`) for a Windows 11 Fluent look; follow the system light/dark theme
- **CommunityToolkit.Mvvm** for view models (`[ObservableProperty]`, `[RelayCommand]`)
- **Microsoft.Extensions.DependencyInjection** to wire services together
- **xUnit** for tests
- **Velopack** for the installer and auto-updates
- Windows APIs via source-generated interop (`[LibraryImport]`, `[GeneratedComInterface]`); no dependency on `WScript.Shell`

Avoid adding other dependencies without a clear reason. Ask before adding one.

---

## Solution layout

```
IconSwap/
├─ src/
│  ├─ IconSwap.Core/        all logic: scanning, shortcut editing, PNG→ICO, config, re-apply
│  │  └─ Interop/           every P/Invoke and COM declaration lives here
│  ├─ IconSwap.App/         WPF app: views (XAML), view models, tray icon, command-line modes
│  └─ IconSwap.Cli/         small console tool for manual testing: list / set / restore
├─ tests/
│  └─ IconSwap.Core.Tests/
├─ assets/
│  ├─ app/                  the app's own icon (exe, title bar, tray, installer)
│  └─ icons/                bundled images + SOURCES.md (origin and license of each)
├─ scripts/                 pack.ps1: builds the installer (used by release.yml, also works locally)
├─ .config/                 dotnet-tools.json: the version of the vpk tool
├─ .github/
│  ├─ workflows/            ci.yml, release.yml
│  └─ dependabot.yml
├─ Directory.Build.props    shared settings (nullable, warnings, LangVersion)
├─ .editorconfig
├─ IconSwap.sln
├─ README.md
├─ CONTRIBUTING.md
└─ LICENSE (MIT)
```

`IconSwap.Core` contains no XAML, windows, or view code. It may use Windows APIs and WPF imaging classes for image resizing.

---

## How the app works

### Shortcut locations to scan
- `%AppData%\Microsoft\Windows\Start Menu\Programs` (recursive)
- `%ProgramData%\Microsoft\Windows\Start Menu\Programs` (recursive, all users, editing needs admin)
- `%UserProfile%\Desktop` and the known-folder Desktop path (may be redirected to OneDrive)
- `%Public%\Desktop` (all users, editing needs admin)
- `%AppData%\Microsoft\Internet Explorer\Quick Launch\User Pinned\TaskBar`

Resolve these with `SHGetKnownFolderPath` where possible, not hard-coded strings.

### Editing shortcuts (most important rules)
- **Never delete or recreate a shortcut.** Load the existing `.lnk` with `IShellLinkW` + `IPersistFile`, change only the icon location, and save. This preserves the target, arguments, working directory, and AppUserModelID (which taskbar pinning depends on).
- Before the first change to any shortcut, store its original icon location so the user can **Restore original**.
- After changes, notify the shell (`SHChangeNotify` with `SHCNE_UPDATEITEM` for the file, then `SHCNE_ASSOCCHANGED`) so icons refresh. Pinned taskbar icons sometimes still need Explorer restarted: offer a "Restart Explorer" button, never do it automatically.

### Icons
- Accept `.png` and `.ico` as input (`.svg` and icons extracted from `.exe`/`.dll` are later ideas, not now).
- Convert PNGs to a multi-size `.ico` (16, 24, 32, 48, 64, 256 px) with PNG-compressed frames. Write the ICO encoder ourselves; it is a short file format.
- Store every converted icon in `%LocalAppData%\IconSwap\icons\`. Shortcuts must always point there, never at the user's original file (which they might move or delete).

### Rules and persistence
- Config lives in `%LocalAppData%\IconSwap\config.json`: custom logo folders, settings, and a list of **rules**.
- A rule matches shortcuts by **target executable and arguments** (e.g. `...\brave.exe` with no arguments), not by `.lnk` path, so a shortcut recreated or newly pinned by an updater still gets the icon.
- Arguments are part of the match because browser web apps (PWAs) can share the browser's executable; a rule for the browser must not change their icons. Brave and other Chromium browsers add `--source-shortcut-location=...` depending on where a shortcut was placed; that argument is ignored.
- Shortcuts without a file target (File Explorer, Store apps) are matched by their `.lnk` path.
- All shortcuts of the same app (same match) are changed and restored together.
- **Keep icons applied** (toggle, on by default): registers `IconSwap.exe --background` under `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` (no admin needed). Background mode re-applies all rules once at login, then uses `FileSystemWatcher` on the scanned folders with a debounce (~2 seconds) and re-applies when a matching shortcut changes. It shows a tray icon with Open and Exit. It runs only while there is at least one rule, and ends by itself when the toggle is turned off or everything is restored.
- All-users shortcuts are not re-applied in the background, because that would need a UAC prompt.
- A rule is **paused** during a restore or an open UAC prompt, so the background process does not undo it. Config and log files are shared between processes and guarded by `CrossProcessLock`.
- Turning the toggle off removes the Run entry.

### Elevation
- The main app always runs **non-elevated**.
- Shortcuts that need admin (all-users locations) are listed with a "needs admin" badge. Applying to them launches `IconSwap.exe --apply-elevated <rule-id>` with a UAC prompt, only when the user clicks. Restoring them uses `--restore-elevated <rule-id>` in the same way.
- The elevated process only edits shortcuts in the all-users folders. The normal app writes the config (rule and backups) before it and verifies the result after it.

### Command-line modes (App)
- `--background`: tray / watcher mode described above (single instance)
- `--reapply`: re-apply all rules once and exit
- `--apply-elevated <rule-id>`: used internally for admin-only shortcuts
- `--restore-elevated <rule-id>`: the same, for Restore original
- No arguments: opens the window, or brings an already open one to the front

### Logging
Write a simple rolling log to `%LocalAppData%\IconSwap\logs\`. Log every shortcut change (path, old icon, new icon) so bug reports are easy to diagnose.

---

## UI (IconSwap.App)

- **Look:** `FluentWindow` with an Acrylic backdrop (Mica if Acrylic is unavailable), content extended into the title bar, see-through panels and card brushes instead of solid fills. A black tint (`GlassTintOpacity` in `App.xaml`, adjustable with the Glass darkness slider) lies between the backdrop and the content.
- **Main window:** a searchable list of detected shortcuts, grouped by app (same target exe), showing the current icon, name, and location.
- **Icon picker:** a grid of bundled icons plus icons from the user's custom folders, a search box, and a **Browse…** button (file dialog for a single `.png`/`.ico`). Show a preview at 16/32/256 px before applying.
- Buttons: **Apply**, **Restore original**, **Restart Explorer**.
- **Settings:** add/remove custom logo folders, Keep icons applied toggle, theme (system/light/dark), open log folder, check for updates.
- Never block the UI thread; scanning and applying run async with a progress indicator.

---

## Bundled icons
Only commit images we have the right to redistribute. Every file in `assets/icons/` needs an entry in `assets/icons/SOURCES.md` with its origin and license. Brand logos are trademarks; if a license is unclear, leave the image out and let users supply their own via custom folders.

---

## Coding conventions
- `Directory.Build.props`: `Nullable` enabled, `ImplicitUsings` enabled, latest C# version, `TreatWarningsAsErrors` for `IconSwap.Core`.
- File-scoped namespaces, one public type per file, `.editorconfig` enforces formatting (`dotnet format` must pass).
- Interfaces for anything that touches the system (file system, registry, shell) so Core logic can be tested with fakes.
- Every Core feature gets xUnit tests. Tests that touch real shortcuts create temporary `.lnk` files in a temp directory and clean up after themselves. Tests never modify the real Start Menu, Desktop, or taskbar.

## Workflow rules for Claude Code
- Before calling a task done, run `dotnet build` and `dotnet test` and make sure both pass.
- Work on a branch per phase or feature, make small commits with clear messages, and open a pull request with `gh pr create`. In the PR description, explain what changed and any new C# concepts.
- Do not push directly to `main`.
- Ask before: adding a dependency, changing the config file format after release, or anything that needs admin rights on the developer's machine.

---

## Roadmap

Each phase ends with a working, tested, committed state and a merged PR.

**Phase 0: Scaffold**
- Solution and projects from the layout above, `Directory.Build.props`, `.editorconfig`, `.gitignore` (VisualStudio template), MIT `LICENSE`, README stub.
- `ci.yml`: on pull requests and pushes to `main`, run restore, build, test, and `dotnet format --verify-no-changes` on `windows-latest`.
- `dependabot.yml`: weekly updates for `nuget` and `github-actions`, with minor and patch updates grouped into one PR per ecosystem.

**Phase 1: Core engine**
- Known-folder resolution and shortcut scanner.
- Shortcut reader/writer via `IShellLinkW` (read target, args, current icon; set icon only).
- PNG→ICO converter.
- Shell refresh notifications.
- Config store with rules and original-icon backups; Restore original.
- `IconSwap.Cli` with `list`, `set <lnk> <image>`, `restore <lnk>`.
- Milestone: using the CLI, change Brave's taskbar shortcut icon and restore it.

**Phase 2: WPF app**
- WPF-UI shell, main window, icon picker, Browse, preview, Apply / Restore / Restart Explorer, settings page.
- Milestone: do the Phase 1 milestone entirely through the UI.

**Phase 3: Keep icons applied**
- Rules matched by target exe and arguments, `--reapply`, `--background` with watcher, debounce, tray icon, HKCU Run registration toggle.
- Milestone: change Brave's icon, simulate an updater by overwriting the `.lnk` with a fresh copy, confirm the custom icon comes back within seconds.

**Phase 4: All-users shortcuts** (done early, before Phase 3)
- "Needs admin" detection and `--apply-elevated` flow.

**Phase 5: Packaging and releases**
- `packId` is `KyleGriffith.IconSwap` and must never change after the first release. It must not be `IconSwap`: Velopack installs into `%LocalAppData%\<packId>` and deletes that folder on uninstall, and `%LocalAppData%\IconSwap` holds the user's config and icons.
- The `Velopack` package and the `vpk` tool must have the same version.
- Updates are installed only when the user clicks the button in Settings (`SetAutoApplyOnStartup(false)`).
- Uninstalling removes the startup entry but keeps `%LocalAppData%\IconSwap`, so changed shortcuts keep their icons.
- Use `assets/app/IconSwap.ico` for the installer: pass it to `vpk pack` with `--icon` (also used for `Setup.exe` and the Installed apps entry).
- Velopack integration (`VelopackApp.Build().Run()` at startup, update check in Settings).
- `release.yml`: on tags `v*.*.*`, publish self-contained `win-x64`, `vpk pack`, upload to GitHub Releases.
- Milestone: install from a release, then install an update through the app.

**Phase 6: Polish for the public**
- README with screenshots/GIF and install instructions, third-party license notices in the installer, CONTRIBUTING.md, issue and PR templates, `assets/icons/SOURCES.md` complete.

**Later (not now):** code signing, winget manifest, `.svg` input, extracting icons from `.exe`/`.dll`, ARM64 build.
