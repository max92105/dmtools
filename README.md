# DM Tools

A desktop companion for Dungeons & Dragons game masters: monsters, initiative, encounters, loot, races, classes,
feats and house rules, with book-style PDF exports.

DM Tools is being rebuilt for Windows, macOS and Linux on .NET 10: see
[the plan](DMTools/docs/cross-platform-plan.md). Today the application given to friends is the WPF version (Windows
only); the new Avalonia application runs beside it as a preview (below).

## Build and test

Requirements: the .NET 10 SDK (pinned in `DMTools/global.json`) and Git LFS (the shipped database is stored with it:
run `git lfs pull` after cloning).

```bash
cd DMTools
dotnet build DMTools.slnx                              # Windows: everything, including the WPF application
dotnet test --solution DMTools.slnx                    # Windows: every test
dotnet test --solution DMTools.CrossPlatform.slnf      # Linux / macOS: everything but the WPF application
```

## The new app (preview)

```bash
cd DMTools
dotnet run --project src/DMTools.App                   # Windows, macOS, Linux
```

It works on the same data as the installed app (the user's DM Tools folder, `%LocalAppData%\DMTools` on Windows), so
only one DM Tools runs at a time: the WPF app or the new one, whichever starts first; the other says so and stops.
The lock is a file, `DMTools.lock`, in that folder. A WPF app installed before step 5.1 does not take it: install a newer
release before using the new app on real data.

Linux needs the X11 libraries and WebKitGTK 4.1 for the stat block preview (Ubuntu/Debian:
`sudo apt install libx11-6 libice6 libsm6 libfontconfig1 libwebkit2gtk-4.1-0`); without a GPU (a virtual screen),
set `WEBKIT_DISABLE_DMABUF_RENDERER=1`. CI runs the real app on Linux and macOS (`--smoke`) and keeps a screenshot
in the `smoke-run-*` artifacts.

## Layout

| Folder | Content |
|---|---|
| `DMTools/src` | The rewritten code: `DMTools.Domain` (the D&D model and rules), `DMTools.Core` (use cases and the interfaces they need), `DMTools.Presentation` (the new app's view models, no Avalonia), `DMTools.App` (the new Avalonia app), `DMTools.Persistence` (the LiteDB database), `DMTools.Infrastructure` (PDF printing with a Chromium browser, the log file), `DMTools.Migrations` (every change of the data), `DMTools.Migrations.FiveETools` (build-only imports of the books), `DMTools.DatabaseBuilder` (the database tool) |
| `DMTools/legacy` | The WPF application and its own data code, kept until the new application replaces them |
| `DMTools/tests` | Test projects, one per project (`DMTools.App.Tests` runs the views on Avalonia's headless platform); `DMTools.Regression.Tests/Approved` holds the regression baseline |
| `DMTools/database` | The database shipped with the application (Git LFS) |
| `DMTools/build` | The packaging scripts and the install guides given to friends |
| `DMTools/docs` | The plan of the rewrite |

## The installers and releases

DM Tools is installed with [Velopack](https://velopack.io), self-contained (no .NET to install), on each system:

| System | File friends get | Made on |
|---|---|---|
| Windows 10/11 x64 | `DM-Tools-Windows-Setup.exe` (per user; installs WebView2 if missing) | any system |
| macOS 15+, Apple Silicon / Intel | `DM-Tools-Mac-Apple-chip.pkg` / `DM-Tools-Mac-Intel.pkg` (not signed: "Open Anyway" once) | a Mac only |
| Linux x64 | `DM-Tools-Linux.AppImage` | any system |

Installing a newer package updates an installed copy; the user's data (`%LocalAppData%\DMTools`,
`~/Library/Application Support/DMTools`, `~/.local/share/DMTools`) is outside the install folder and always kept.

```powershell
cd DMTools
# A package for testing (version VersionPrefix-dev), here for Windows:
powershell -ExecutionPolicy Bypass -File build\Pack.ps1 -Runtime win-x64
# A release; the numbers must be VersionPrefix in Directory.Build.props (win-x64, osx-arm64, osx-x64 or linux-x64):
powershell -ExecutionPolicy Bypass -File build\Pack.ps1 -Runtime linux-x64 -Version 1.2.0
# With PowerShell 7 (macOS, Linux): pwsh ./build/Pack.ps1 -Runtime osx-arm64 [-Version 1.2.0]
```

A package lands in `DMTools/artifacts/installer/<runtime>` (Velopack names it; the release gives it its friendly name).
`build/Test-MacPackage.ps1` checks a macOS package on a Mac (CI runs it: nobody here has a Mac). The macOS packages are
also built by the "Package macOS" workflow when the packaging changes on `main`, or by hand.

To release: set `VersionPrefix`, commit, then push a tag (`git tag v1.2.0`, `git push origin v1.2.0`): the Release
workflow tests and packs on the three systems, then creates a draft GitHub release with every package and the install
guides (`DMTools/build/INSTALL-*.md`, English and French). Check the draft, publish it, and share the file for the
friend's system by a link (each is 60 to 70 MB, above Discord's upload limit) with the guide in the friend's language
beside it (or its text pasted in the message): the guides read as plain text too. The app does not look for updates
yet ([plan](DMTools/docs/cross-platform-plan.md), D11).

## The database

The application ships with its database and changes it only through migrations; see
[DMTools/src/DMTools.Migrations/README.md](DMTools/src/DMTools.Migrations/README.md). The database tool applies them:

```bash
cd DMTools
dotnet run --project src/DMTools.DatabaseBuilder -- migrate                    # update the shipped database
dotnet run --project src/DMTools.DatabaseBuilder -- build --output new.db      # build a database from nothing
dotnet run --project src/DMTools.DatabaseBuilder -- import-sqlite --source old.sqlite   # copy an old SQLite database
```

`migrate` and `import-sqlite` work on `database/DmToolDatabase.db` unless `--database` says otherwise. The 5e.tools
imports read the `5etools - *` folders next to the solution (or the `DMTOOLS_*_PATH` environment variables).
