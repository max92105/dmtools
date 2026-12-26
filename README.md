# DM Tools

A Dungeons & Dragons app for a game master and their players. It is several things at once:

- **A companion at the table** for the game master: monsters and their stat blocks, initiative, encounters, loot.
- **An editor** for the game's content, homebrew included: monsters, races, classes, feats, items, house rules.
- **A book printer**: what is edited prints as a book, in the look of the rulebooks, to give to the players.
- **An app the players use too**: they install it as well, and may one day create their characters in it.

It runs on Windows, macOS and Linux, on .NET 10 and Avalonia. How it was rebuilt, and why it is made the way it is:
[the plan](DMTools/docs/cross-platform-plan.md); what comes next: its last section.

This page is for whoever works on the code. The players and friends who install DM Tools read the install guides
(`DMTools/build/INSTALL-*.md`).

## What you need

- The .NET 10 SDK (the version is pinned in `DMTools/global.json`).
- Git LFS: the shipped database is stored with it. Run `git lfs pull` after cloning.
- Edge, Chrome or Chromium: the PDF exports, and their tests, print with it (Edge is on every Windows).
- On Linux, the X11 libraries and WebKitGTK 4.1 for the stat block preview (Ubuntu/Debian:
  `sudo apt install libx11-6 libice6 libsm6 libfontconfig1 libwebkit2gtk-4.1-0`). Without a GPU (a virtual screen),
  set `WEBKIT_DISABLE_DMABUF_RENDERER=1`.
- PowerShell 7 (`pwsh`) on macOS and Linux, to make packages.

## Build and test

```bash
cd DMTools
dotnet build DMTools.slnx
dotnet test --solution DMTools.slnx
dotnet format DMTools.slnx --verify-no-changes      # the code style, as CI checks it
```

Some tests compare an output with an approved file (`Approved/name.approved.ext` in the test project). When the output
changes, the test fails and writes `name.received.ext` next to the test binaries
(`bin/Debug/net10.0/Approved/`). If the change is intended, copy the received file over the approved one in the
project's `Approved` folder, and commit it with the change.

CI (`.github/workflows/build.yml`) builds and tests on Windows, macOS and Linux, checks the code style, builds the
Windows installer, and runs the real app on macOS and Linux (`--smoke`), keeping a screenshot in the `smoke-run-*`
artifacts.

## Run the app

```bash
cd DMTools
dotnet run --project src/DMTools.App
```

It opens the same data as the installed app (the user's DM Tools folder: `%LocalAppData%\DMTools` on Windows,
`~/Library/Application Support/DMTools` on macOS, `~/.local/share/DMTools` on Linux). The first start copies the
shipped database there. Only one DM Tools runs at a time: the lock is a file, `DMTools.lock`, in that folder.

The log is `Logs/dmtools-<date>.log` in the same folder: one file a day, a week kept. It is what a friend sends when
something fails (the system check of the Configuration page opens the folder).

## Code standards

The Microsoft C# conventions, enforced in the build of every project: nullable on, warnings as errors, the
`latest-recommended` analyzers and the code style of `DMTools/.editorconfig` (`DMTools/Directory.Build.props`). Small
methods; a pattern written once; names that say what things are. The plan's section 4 has the rest: the layers, the
tests, what each project may reference.

## Layout

| Folder | Content |
|---|---|
| `DMTools/src` | `DMTools.Domain` (the D&D model and rules), `DMTools.Core` (use cases and the interfaces they need), `DMTools.Presentation` (the view models, no Avalonia), `DMTools.App` (the Avalonia app), `DMTools.Persistence` (the LiteDB database), `DMTools.Infrastructure` (PDF printing with a Chromium browser, the log file), `DMTools.Migrations` (every change of the data), `DMTools.Migrations.FiveETools` (build-only imports of the books), `DMTools.DatabaseBuilder` (the database tool) |
| `DMTools/tests` | A test project per project (`DMTools.App.Tests` runs the views on Avalonia's headless platform), `DMTools.TestKit` (shared test helpers and databases), `DMTools.Regression.Tests` (the approved baseline) |
| `DMTools/database` | The database shipped with the app (Git LFS) |
| `DMTools/5etools - *`, `5eTools - Bestiary` | The 5e.tools data the build-only migrations import |
| `DMTools/build` | The packaging scripts and the install guides given to friends |
| `DMTools/docs` | The plan |
| `DMTools/Reference` | Local only, never committed (it is ignored): the books, to check the PDF exports against |

## The database

The app ships with its database and changes it only through migrations: see
[DMTools/src/DMTools.Migrations/README.md](DMTools/src/DMTools.Migrations/README.md) for how to write one and the rules
it follows (it adds, it never overwrites what a user changed). The database tool applies them:

```bash
cd DMTools
dotnet run --project src/DMTools.DatabaseBuilder -- migrate                    # update the shipped database
dotnet run --project src/DMTools.DatabaseBuilder -- build --output new.db      # build a database from nothing
dotnet run --project src/DMTools.DatabaseBuilder -- compare --first a.db --second b.db   # same content? (ids and dates aside)
dotnet run --project src/DMTools.DatabaseBuilder -- import-sqlite --source old.sqlite   # copy an old SQLite database
```

- `migrate` and `import-sqlite` work on `database/DmToolDatabase.db` unless `--database` says otherwise.
- **Never replace the shipped database with a database built from nothing.** Users' databases came from it: its ids
  are in their databases, so it only ever changes by `migrate`. `build` refuses a file that already exists; it is for
  comparing.
- New 5e.tools data (a new book) is a new build-only migration in `DMTools.Migrations.FiveETools/Migrations`, with a
  version higher than the last, applied with `migrate`. The imports read the `5etools - *` folders next to the solution
  (or the `DMTOOLS_*_PATH` environment variables). The bestiary import writes what it could not map to
  `5eTools - Bestiary/FiveEToolsImport.log`.
- A change to the importer can be checked by building a database from nothing before and after it, then comparing
  the two with `compare`; `FiveEToolsImportCharacterisationTests` pins what it makes of a few entries.

## The installers and releases

DM Tools is installed with [Velopack](https://velopack.io), self-contained (no .NET to install), on each system:

| System | File friends get | Made on |
|---|---|---|
| Windows 10/11 x64 | `DM-Tools-Windows-Setup.exe` (per user; installs WebView2 if missing) | any system |
| macOS 15+, Apple Silicon / Intel | `DM-Tools-Mac-Apple-chip.pkg` / `DM-Tools-Mac-Intel.pkg` (not signed: "Open Anyway" once) | a Mac only |
| Linux x64 | `DM-Tools-Linux.AppImage` | any system |

Installing a newer package updates an installed copy; the user's data is outside the install folder and always kept.

```powershell
cd DMTools
# A package for testing (version VersionPrefix-dev), here for Windows:
powershell -ExecutionPolicy Bypass -File build\Pack.ps1 -Runtime win-x64
# A release; the numbers must be VersionPrefix in Directory.Build.props (win-x64, osx-arm64, osx-x64 or linux-x64):
powershell -ExecutionPolicy Bypass -File build\Pack.ps1 -Runtime linux-x64 -Version 1.2.0
# With PowerShell 7 (macOS, Linux): pwsh ./build/Pack.ps1 -Runtime osx-arm64 [-Version 1.2.0]
```

A package lands in `DMTools/artifacts/installer/<runtime>`. `build/Test-MacPackage.ps1` checks a macOS package on a Mac
(CI runs it). The macOS packages are built by the "Package macOS" workflow only when the packaging changes on `main`,
or by hand: the repository is private, and a macOS runner's minutes count ten times.

To release: set `VersionPrefix`, write what the friends should know in `DMTools/build/release-notes/<version>.md`
(English and French; without it the draft lists the commits), commit, then push a tag (`git tag v1.2.0`,
`git push origin v1.2.0`). The Release workflow tests and packs on the three systems, then creates a draft GitHub
release with that text, every package and the install guides (English and French). Check the draft, publish it, and
share the file for the friend's system by a link (each is 60 to 70 MB, above Discord's upload limit), with the guide and
the release notes in the friend's language: the repository is private, so friends cannot open the release page. The
app does not look for updates yet ([plan](DMTools/docs/cross-platform-plan.md), D11). The notes are written one line per
point, so they paste well into a message.

## What must never change

Installed copies and users' data depend on these. Changing one breaks updates or loses data.

- The Velopack identity: the packId `DMToolsApp`, the channels (`win`, `osx-arm64`, `osx-x64`, `linux-x64`), the macOS
  bundle id `io.github.max92105.dmtools`, and the program name `DMTools` (`build/Pack.ps1`).
- The data folder's name, `DMTools` (`UserFolders.FolderName`), and the lock file, `DMTools.lock`.
- The version of a migration once it is shipped, the shipped or the build-only ones: each is recorded in every
  database (`The_build_only_migrations_keep_their_versions_and_descriptions` pins the build-only ones).
- The monster archive format (`.dmtm`): friends' archives must keep importing. Its numbers are 16-bit
  (`ArchiveNumberLimits`, `WholeNumbers`); `MonsterArchiveRegressionTests` pins the format.
- The `_type` names DM Tools 1.x wrote in users' database documents, which `LegacyTypeNameBinder` reads.
- The ids of abilities and skills (`Abilities`, `Skills`): every database uses them.

The user database of the earlier Windows app, which the tests upgrade (`DmTools1UserDatabase`), was recorded from
that app's own data code before it was deleted (commit `9709d9f`).
