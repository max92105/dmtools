# DM Tools 2: Windows, macOS and Linux on .NET 10 — final plan

Status: **closed** (2026-12-25): phases 0 to 7 delivered. Kept as the record of the rewrite: why the code is made the
way it is (decisions, section 2; standards, section 4) and what each phase chose. New work is not planned here: see
section 14 ("What comes next"), and the developer README (`README.md` at the repository root).

This document was the working contract: decisions, standards, phases, and how each phase was delivered; section 13 is
the change log.

---

## 1. Goals

1. DM Tools runs on **Windows, macOS and Linux** from one code base, and installs on most machines without the user
   having to know anything technical.
2. Everything moves to **.NET 10**.
3. The code is **rebuilt to current Microsoft standards**: clean, readable, code that explains itself, small methods,
   repeated patterns written once. Projects, classes and interfaces are created, renamed or removed as needed.
4. The app keeps its **database shipped with the app** (LiteDB), updated by migrations that never overwrite what a user
   changed (`DataMigrations/README.md`).
5. A **dark theme** everywhere.
6. Windows users can be given a working version at any time during the work.

## 2. Decisions

| # | Decision | Status |
|---|---|---|
| D1 | UI framework: **Avalonia 12** (MIT, .NET 10, free WebView on the three systems) | Agreed |
| D2 | **Dark theme**: Avalonia Fluent theme in its dark variant, with the app's amber/parchment palette; native title bars in dark mode (Windows 11 and macOS follow the app's dark variant; Linux follows the desktop theme) | Agreed |
| D3 | Look "close to today", not pixel-identical: no port of the 250 per-page templates | Agreed (needed for D1 within a reasonable effort) |
| D4 | **MVVM** for the new UI (CommunityToolkit.Mvvm), dependency injection (Microsoft.Extensions.Hosting), services behind interfaces. This is the current Microsoft/Avalonia standard; it costs more than porting code-behind but makes the code testable on the three systems (section 4) | Agreed |
| D5 | Installers and updates: **Velopack** on the three systems, packId `DMToolsApp` (never `DMTools`: Velopack deletes `%LocalAppData%\{packId}` on uninstall, and `%LocalAppData%\DMTools` holds the database) | Agreed |
| D6 | Unknown friend machines: support the **most common installations** (D7) and **check/install prerequisites automatically where the system allows it**, with a short install guide per system (section 8) | Agreed |
| D7 | Targets: Windows 10/11 x64; macOS 15+ on Apple Silicon (arm64) and Intel (x64) (2026-12-25: .NET 10 supports macOS 15 and later since September 2026; this said 12+); Linux x64 (Ubuntu/Debian, Fedora, Arch, openSUSE families). Linux arm64: build only if asked | Agreed |
| D8 | The old **SQLite import** (section 9) is kept, ported to Microsoft.Data.Sqlite, as a command of the database builder (only the owner has an old SQLite database; it was never distributed) | Agreed |
| D9 | The repo is restructured into `DMTools.*` projects (section 5); namespaces follow folders. Safe for the database: the shipped database stores no .NET type name (`_type`); user databases can (the WPF skill editor writes `Data.VirtualObject.DisplaySkill, Data`), so the persistence mapping resolves those names (phase 1) | Agreed |
| D10 | **Tests are part of the structure from phase 0**: a regression baseline of today's behaviour first, then one test project per production project, an app test project, and CI on the three systems (section 5) | Agreed |
| D11 | Distribution: **plan B for now** (2026-12-24): the owner shares the `Setup.exe` (a link: it is larger than Discord's upload limit), and running a newer one updates the app; the installers are built by CI into draft GitHub releases. Automatic updates later, from a public feed (a public releases-only repository or a static web host: a private repository's releases need a token) | Agreed |

## 3. Working agreement

- Work goes **phase by phase** (section 7). Within a phase, small coherent commits. **I commit, I never push**; you
  review and push each phase.
- A phase is reported "done" only after the **phase review** (section 10) has passed: build, tests, app run, the
  checklist, and an independent code review by a separate agent whose findings are fixed or explained.
- Each phase ends with a short report: what changed, how it was verified, what is left, decisions needed.
- Anything that would change a decision of section 2, or the database contract, is asked before it is done.

## 4. Engineering standards

These apply to all the code: the WPF project, which only got the minimum changes needed to keep working, was deleted
in phase 7, and the 5e.tools importer was brought to them in the same phase.

**Language and project settings** (one `Directory.Build.props` for the whole repo):
- `net10.0`, C# latest, `Nullable` enabled, `ImplicitUsings` enabled, `TreatWarningsAsErrors` true,
  `AnalysisLevel` = `latest-recommended` (built-in .NET analyzers), `EnforceCodeStyleInBuild` true.
- **Central package management** (`Directory.Packages.props`): one version per package for the whole repo.
- `global.json` pins the .NET 10 SDK. `.editorconfig` with the Microsoft C# conventions; `dotnet format
  --verify-no-changes` runs in CI.

**Naming and layout** ([.NET naming guidelines](https://learn.microsoft.com/dotnet/standard/design-guidelines/naming-guidelines)):
- PascalCase for types, methods, properties, constants; camelCase for parameters and locals; `_camelCase` for private
  fields; interfaces start with `I`; async methods end with `Async`.
- One public type per file, file name = type name, file-scoped namespaces, namespace = project + folder.
- Names say what things are and do (`EncounterDifficultyCalculator.Calculate(party, monsters)`), never how
  (`Helper`, `Manager`, `Util`, `Data2`). Domain words of D&D are used as they are in the books.

**Clean code**:
- Small methods doing one thing at one level of abstraction; guard clauses instead of nested `if`s.
- A pattern used more than twice is written once (a base class, an extension, a service, a shared style or control).
- No static mutable state; dependencies come through constructors (DI). Static only for pure functions and constants.
- No magic strings or numbers: constants, enums, options.
- Immutable data as `record`s where it fits; collections exposed as `IReadOnlyList<T>`.
- `async` all the way, with `CancellationToken` for long work (PDF export, migrations); `async void` only for UI event
  handlers, and there are none in MVVM views. Exception: the repositories are synchronous, because LiteDB is an
  embedded synchronous engine and `Task.Run` wrappers would be async-over-sync; view models offload long calls.
- Errors: exceptions for exceptional cases, `Try...` patterns or result types for expected failures (file missing,
  browser not found). Every exception that reaches the UI is logged and shown with a clear message.
- Comments explain **why**; XML documentation on public APIs. No commented-out code.

**UI (Avalonia)**:
- MVVM with **CommunityToolkit.Mvvm** (`[ObservableProperty]`, `[RelayCommand]`, source-generated).
- **Compiled bindings** everywhere (`x:DataType`); a view has no logic beyond view-only behaviour.
- View-model-first navigation through `INavigationService`; a view is found from its view model (`ViewLocator`, every
  page listed).
- Platform interactions behind services: `IDialogService`, `IFilePickerService`, `INoticeService`,
  `ILauncherService`, `IClipboardService`; web pages are shown by the `HtmlPreview` control from an HTML string.
  View models live in `DMTools.Presentation`, which has no Avalonia reference, so they are tested without UI.
- One theme project folder: palette (resources), shared styles, a few shared controls. No per-view templates.

**Logging**: Microsoft.Extensions.Logging with a rolling log file in the app data folder (Serilog file sink). The
Configuration screen shows where the log and the database are, so a friend can send the log when something fails.

**Tests**: see section 5. Every change comes with its tests; a bug fix starts with a test that reproduces it.

## 5. Target structure

```
DMTools.slnx                  the solution (.NET 10 XML format); Directory.Build.props, Directory.Packages.props,
                              .editorconfig and global.json beside it
  src/
    DMTools.Domain            net10.0   Entities and value objects (Monster, CharacterClass, Feat...), enums, rules
                                        that need no storage (proficiency bonus, ordinal levels...)
    DMTools.Persistence       net10.0   LiteDB: database location, setup (first launch, updates), and the LiteDB
                                        implementations of the repository interfaces declared in Core
    DMTools.Migrations        net10.0   Migration runner, shippable migrations, embedded homebrew data
    DMTools.Migrations.FiveETools       Build-only migrations reading the 5e.tools folders, and their importers
    DMTools.Core       net10.0   Use cases with no UI: book export (HTML + PDF), stat block rendering, loot
                                        generation, encounter difficulty, initiative tracking, monster import/export;
                                        the interfaces it needs from outside (IMonsterRepository, IPdfRenderer...)
    DMTools.Infrastructure    net10.0   Operating-system adapters: Chromium PDF renderer (browser locator; no
                                        downloader, decided in phase 6), prerequisite checks, logging setup
    DMTools.Presentation      net10.0   View models and the service interfaces they use (no Avalonia reference)
    DMTools.App               net10.0   Avalonia: views, theme, platform services, startup (host + DI)
    DMTools.DatabaseBuilder   net10.0   Console tool (formerly DatabaseCreationTool): migrates the shipped database,
                                        builds one from nothing, compares two, imports an old SQLite database
  tests/
    DMTools.Domain.Tests          unit tests of the rules
    DMTools.Core.Tests     unit tests of the use cases (fakes for repositories, PDF renderer, clock, dice)
    DMTools.Persistence.Tests     integration tests on temporary LiteDB files
    DMTools.Migrations.Tests      migrations on a copy of the shipped database
    DMTools.Infrastructure.Tests  browser locator, PDF smoke test (skipped where no Chromium), prerequisite checks
    DMTools.Presentation.Tests    view model tests
    DMTools.App.Tests             Avalonia headless UI tests of whole screens
    DMTools.Regression.Tests      the regression baseline: today's outputs, approved files (section 5.2)
    DMTools.TestKit               shared test helpers: builders of test data, temporary database, fakes
  database/                   DmToolDatabase.db, the database shipped with the app (Git LFS)
  build/                      Velopack packaging scripts, install guides
  docs/
```

Dependency direction (dependencies point inwards):
- `Domain` depends on nothing.
- `Core → Domain`. Core declares the interfaces it needs (repositories, PDF renderer, clock...).
- `Persistence → Core, Domain` and `Infrastructure → Core, Domain`: they implement those interfaces.
- `Migrations → Persistence` (Persistence declares `IDatabaseMigrator`, Migrations implements it); the build-only
  5e.tools importers are a separate `Migrations.FiveETools` project used by the database builder only.
- `App` is the composition root: it references everything and wires it up with DI; its view models only use
  `Core` interfaces.

### 5.1 Built to be tested

- Everything a class needs comes through its constructor, as an interface when it touches the outside world
  (database, files, browser, clock, dice, dialogs). Tests replace it with a fake.
- Time comes from `TimeProvider` (built into .NET); randomness from an `IDiceRoller` that tests seed or script, so loot
  rolls and initiative are reproducible.
- No static state, no `DateTime.Now`, no `new Random()`, no direct file or UI access inside use cases.
- View models never reference Avalonia types: they are tested like any class. Views are tested with Avalonia's headless
  platform (no window, runs in CI on the three systems).
- Tests that need files use a temporary folder per test, deleted afterwards; the database tests use a fresh LiteDB file
  or a copy of the shipped database.

### 5.2 Regression baseline (made first, in phase 0)

Before anything is moved, today's behaviour is recorded so every later phase can prove it changed nothing by accident:

- **Book exports**: the HTML of the feat, race, class and all-classes exports, built from the shipped database, saved
  as approved files (`*.approved.html`). Later phases must produce the same HTML (or the difference is reviewed and
  approved on purpose). A PDF smoke test checks that each one still prints.
- **Stat blocks**: the HTML of a sample of monsters (simple, spellcaster, legendary, with lair actions).
- **Migrations and database**: the shipped database's collections and counts, a checksum of each collection's content,
  the applied migrations; re-applying migrations changes nothing; a user database with edits keeps them.
- **Game logic extracted from code-behind** (loot, encounter difficulty, initiative): characterisation tests written
  against today's results with fixed dice, before the code is moved in phase 2.

The baseline runs in CI from phase 0 on. It replaces the hand-made harnesses used so far (scratch programs exporting
PDFs and checking the database).

### 5.3 Kinds of tests and when they run

| Kind | Project | Runs |
|---|---|---|
| Unit | Domain, Core, Presentation (view models) | Every build, CI on the three systems |
| Integration | Persistence, Migrations, Infrastructure | Every build, CI on the three systems |
| Regression baseline | Regression | Every build, CI on the three systems |
| UI (headless) | App | CI on the three systems |
| Install / update | manual checklist per release (clean VM / friend) | Phases 3 and 6, then each release |

Test framework: **xUnit** (with `Assert`; no commercial assertion library). Code coverage is collected in CI
(Microsoft.Testing.Extensions.CodeCoverage, Cobertura report) and shown, without a blocking threshold at first;
Domain and Core aim at high coverage. Tests run on the Microsoft Testing Platform (xUnit v3).
Test names read as sentences: `Export_prints_each_feature_once`, `Migration_keeps_a_feat_edited_by_the_user`.

## 6. What goes where (from today's code)

Kept as the map the rewrite followed: the code in the left column was deleted in phase 7.

| Today | Becomes |
|---|---|
| `Data/Objects`, `Data/DataModels` | `DMTools.Domain` (entities), cleaned up: nullable annotations, no persistence concerns |
| `Data/Constants/DatabaseInfo`, `App.config` | `DMTools.Persistence` `DatabaseLocation` (options; no `ConfigurationManager`) |
| `Controllers/*DataController` (16 static classes, organised **per screen**: "MonsterEditionPageDataController"...) and `Controllers/Factories` | Repositories **per kind of data**: interfaces in `DMTools.Core`, LiteDB implementations in `DMTools.Persistence` |
| `Controllers/LegacyMigrationController` (data fixes run at every app start, ~80 s on a fresh database) | Proper migrations in `DMTools.Migrations`, run once |
| `DMTools/Helpers/DatabaseSetup` | `DMTools.Persistence` `DatabaseInitializer` (no `MessageBox`; reports through logging/results) |
| `DMTools/Helpers/Book/*` (except the preview) + `Html/Book` | `DMTools.Core` `BookExport` (`IPdfRenderer` interface) |
| `EdgePdfPrinter` (Windows registry, Edge only) | `DMTools.Infrastructure` `ChromiumPdfRenderer` + `ChromiumLocator` (Edge/Chrome/Chromium/Brave on each OS) + `ChromiumDownloader` (chrome-headless-shell, one time) |
| `StatBlockHelper` + template | `DMTools.Core` `StatBlockRenderer` (font embedded, no Georgia dependency) |
| Logic inside WPF code-behind (loot rolls, encounter XP, initiative order, filters...) | `DMTools.Core` services, unit-tested |
| `MonsterFileHelper` (WinForms folder dialog, `@"\..."` paths) | `DMTools.Core` `MonsterArchive` + `IFilePickerService` in the app |
| WPF pages/windows | Avalonia views + view models (phase 5) |
| `DatabaseCreationTool` + `SqliteToLiteDbImporter` (System.Data.SQLite) | `DMTools.DatabaseBuilder` with commands `build`, `migrate`, `import-sqlite` (Microsoft.Data.Sqlite) |

## 7. Phases, in delivery order

Each phase ends with: everything builds, tests pass on the three systems in CI, the Windows app works, phase review
passed (section 10), committed (not pushed).

### Phase 0: build foundations and .NET 10 (no visible change)

1. **Record the regression baseline from today's code, before touching it** (section 5.2): the export HTML, stat block
   HTML and database snapshot produced by the current .NET Framework build, saved as approved files.
2. `global.json`, `Directory.Build.props`, `Directory.Packages.props`, `.editorconfig`.
3. Every project to SDK style and .NET 10; the WPF app to `net10.0-windows` (`UseWPF`, `UseWindowsForms`), moved to
   `legacy/DMTools.Wpf`; projects moved under `src/` (renames in phase 1).
4. Minimal WPF fixes for .NET 10: `Process.Start` with `UseShellExecute = true` (4 places), `Notifications.Wpf`
   replaced if it fails on .NET 10, packages updated (LiteDB 5.x, Newtonsoft.Json fixed version, WebView2).
5. Test structure (section 5): `DMTools.TestKit`, `DMTools.Regression.Tests` with the baseline, and skeletons of the
   other test projects (one real test each). Until phase 2 moves the export code out of the WPF project, the regression
   tests that call it target `net10.0-windows` and run on the Windows CI runner only; they then move to `net10.0`.
6. CI (`.github/workflows`): checkout **with Git LFS**, restore, build, `dotnet format --verify-no-changes`, test with
   coverage, on `windows-latest`, `macos-latest`, `ubuntu-latest`. A test fails if the shipped database is a Git LFS
   pointer.
7. Verify: the regression tests pass on .NET 10, i.e. the move changed nothing; migrations and first launch work; the
   app is exercised by hand on the main screens.

**Delivered (2026-12-23)**, with these choices made on the way:
- Test projects exist only where there is code to test: `DMTools.TestKit`, `DMTools.Regression.Tests` (the baseline,
  plus a PDF printing smoke test) and `DMTools.Migrations.Tests` (the migration contract). The other test projects
  come with their production projects in phases 1 and 2, instead of empty skeletons now.
- Shared test settings in `tests/Directory.Build.props` (xUnit v3 on the Microsoft Testing Platform, enabled in
  `global.json`; Microsoft code coverage instead of coverlet, which needs the older VSTest runner).
- The projects still under the old standards are listed by folder in `Directory.Build.props` (`IsLegacyCode`); each
  phase removes the folders it rewrites. `dotnet format` in CI skips them for the same reason. (Removed in phase 7,
  once the 5e.tools importer met the standards: every project now builds under them.)
- The shipped database moved to `database/` (neutral between the WPF app and the future Avalonia app); the WPF
  project and the database tool reference it there.
- ClickOnce publishing settings were removed with the old project format; until phase 3, a Windows build is shared as
  the build output folder.
- Found for later: the feat export sorts with the current culture (results can differ between computers) — phase 2.
- Independent review: no critical issue. Fixed: a test that migrations keep a user's edits and creations, a PDF smoke
  test per export, received files in the CI artifact, stale references (Directory.Build.targets, DataMigrations README,
  nuget.config, DatabaseInfo comment), the database tool's working folder under `dotnet run`, NuGet advisories kept as
  warnings, guard clauses in the test helpers. Left for later (minor): a cross-platform solution filter shared by CI
  and the README, a coverage summary and `concurrency` in CI, a narrower naming exception for test methods, a neutral
  header for database snapshots, a hash pinning the inlined book template.

### Phase 1: domain, persistence and migrations redesigned

1. `DMTools.Domain`: entities cleaned (nullable, naming, no UI/DB concerns), D&D rules that need no storage.
2. `DMTools.Persistence`: `DatabaseLocation` (per-user folder on each OS; legacy `C:\Program Files` copy on Windows
   only), `DatabaseInitializer` (first launch, backup, pending migrations), LiteDB repositories implementing the
   interfaces declared in `DMTools.Core` (created in this phase with the first use cases that need them), one
   LiteDB connection strategy in one place.
3. `DMTools.Migrations`: runner and migrations moved and cleaned; `LegacyMigrationController` fixes become migrations;
   rule added: comparisons normalise line endings (`\r\n` vs `\n`).
4. `DMTools.DatabaseBuilder`: commands `build`, `migrate`, `import-sqlite`; shipped database path as an argument.
5. The WPF app keeps its own data code (moved to `legacy/`) and uses the new database location, initializer and
   migrations; the new repositories take over its reads in phase 2 and its writes screen by screen in phase 5 (the
   adapter first planned here was dropped after review: see the detailed design).
6. Tests: repositories on a temporary database; migrations on a copy of the shipped database (applying twice changes
   nothing; user edits are kept); database initializer (first launch, update, legacy copy).

#### Phase 1 detailed design (2026-12-23, revised after the devil's-advocate review)

**Ground rule: the stored data does not change shape in this phase.** Same collections, same field names, same ids,
same `_migrations` versions. A user database is only extended by migrations, as the contract says.

**What the review changed** (first version: a WPF adapter converting objects "through the stored document", one
shared connection, migrations brought to the standards):
- *No WPF adapter.* The WPF screens rely on the legacy objects' change tracking (`InternalState`) in ways a generic
  conversion can't keep: partial saves (the skill window saves only skills, delete buttons delete one child at once,
  the archive import saves nine parts separately), state reset after a save, objects loaded as `New`. Rebuilding
  those semantics on top of the new repositories would be a large throw-away layer with its own bugs. Instead the WPF
  app keeps its own data code, unchanged, until its screens are replaced; it uses the new database location,
  initializer and migrations. The new repositories get their first real use from the WPF app in phase 2 (book export
  and stat blocks read through them) and take over the writes screen by screen in phase 5.
- *Open per operation*, as today, behind one class: the WPF data code and the new code open the same file in the
  same process, which a long-lived shared connection forbids (LiteDB locks the file), and copying the file (backup,
  "send me your database") stays safe because no connection stays open.
- *Old migrations and 5e.tools importers are moved, not rewritten*, and kept apart from the shippable migrations.
- Facts found: documents written by the WPF skill editor carry a .NET type name (`_type: Data.VirtualObject.DisplaySkill,
  Data`) and extra fields; documents have many shapes (40 field sets in `monsters`) and nulls. The new mapping must
  read all of them, which is proved by tests on a real user database (below).

**Projects and dependencies** (section 5 updated). `DMTools.Application` is named **`DMTools.Core`**: a namespace
`DMTools.Application` would hide the `Application` class of WPF and Avalonia in every `DMTools.*` file (175 uses in
the WPF app alone).
`Domain ← Core ← Persistence ← Migrations ← Migrations.FiveETools`. Persistence declares `IDatabaseMigrator`;
Migrations implements it; the composition root (WPF app, later Avalonia app, the database builder) wires them.
`src/Data` and `src/Controllers` move to `legacy/` (WPF-only from now on, deleted in phase 7).

**DMTools.Domain** (no dependencies):
- One entity per stored document kind, `sealed class` with settable properties; nested values (class features,
  class table columns, treasure rows) are `record`s. Each entity models **every stored field** (checked by a
  round-trip test per collection, below), keeps the stored field names, and stores free text as text (no enums for
  values that are free text in the documents: an unknown value would throw).
- Class names speak: `Characteristic` → `AbilityScore`, `SpecialAbility` → `MonsterTrait`, `Action` →
  `MonsterAction`... (class names are not stored; property names are, so they stay).
- Ids are assigned on creation (`Guid.NewGuid()`), never `Guid.Empty`.
- Text is never null (`string`, default empty) unless absence means something (`string?`).
- No computed properties on entities (LiteDB would store them, as it does today for `InternalState`, `Modifier`,
  `Display`...). Rules are pure functions: proficiency bonus by CR and by level, ability modifier, ordinals, default
  damage-modifier dice by CR, multiattack detection, and the parsers of the old monster text fields (speeds, senses,
  damage types).
- Reference data with fixed ids (six abilities, 18 skills) as typed constants.
- `MonsterStatBlock`: the monster with its ability scores, skills, traits, actions, speeds, senses, damage modifiers
  and armor classes, loaded and saved as one unit over the 9 collections.
- No change tracking, no `INotifyPropertyChanged` (UI concerns: view models, phase 5).

**DMTools.Core** (phase 1 part): repository interfaces per kind of data, **synchronous** (exception to
"async all the way", written in section 4: LiteDB is an embedded synchronous engine; `Task.Run` wrappers would be
async-over-sync; view models offload long calls). `IMonsterRepository`, `IPlayerCharacterRepository`,
`IEncounterRepository`, `IInitiativeRepository`, `IFeatRepository`, `IRaceRepository`, `ICharacterClassRepository`,
`IHouseRuleRepository`, `IItemRepository`, `ILootTableRepository`, `IReferenceDataRepository`. The integrity rules of
today's controllers move with them (deleting a class deletes its subclasses; renaming an item renames its loot
entries; deleting an item keeps its loot entries as name-only lines).

**DMTools.Persistence**:
- `DatabaseLocation`: user database in `SpecialFolder.LocalApplicationData/DMTools` (`%LocalAppData%`,
  `~/Library/Application Support`, `~/.local/share`); shipped database next to the program; the DM Tools 1.1 copy in
  `C:\Program Files\DMTools` on Windows only; an explicit path overrides it. No `ConfigurationManager`.
- `DocumentMapping`: the one `BsonMapper`: non-nullable text reads `null` as empty (a member-resolution hook, checked
  with `NullabilityInfoContext`), and the .NET type names written by DM Tools 1.x (`_type`) resolve to domain types.
  `CollectionNames` constants.
- `DatabaseConnection.Open()`: the one place that opens LiteDB (path + mapping), per operation.
- Repositories (a small generic base for find all / find / upsert / delete; multi-collection writes in one
  transaction).
- `DatabaseInitializer`: first launch (1.1 copy on Windows, else the shipped database; clear read-only), backup
  `DmToolDatabase.before-update.db` before migrating, pending migrations through `IDatabaseMigrator`. Returns a
  `DatabaseInitializationResult`, logs with `ILogger`; no UI.
- `AddPersistence(...)` for DI.

**DMTools.Migrations** (shippable, held to the standards):
- Runner: applies a migration and records it **in one transaction**; takes a `CancellationToken` (checked between
  migrations); logs with `ILogger`; loads migrations from the assemblies it is given (the app gives only this one).
  `Down`/`MigrateDown` removed (never used; the before-update backup is the safety net). `NeedsSourceFiles` removed:
  belonging to `Migrations.FiveETools` says it.
- The three shippable migrations (1794787700, 800, 900), versions unchanged; their "update only if unchanged" checks
  use one text comparison that ignores `\r\n`/`\n`.
- `LegacyMigrationController` becomes three migrations (structured statistics from the old text fields; monster AC
  from its first AC entry; type casing, grouping names that differ only by case instead of crashing, type lists
  seeded when empty) and one `MonsterStatisticsBackfill` service that the WPF archive import also calls, so monsters
  imported from old archives still get their structured statistics. The AC copy and the casing fix change derived
  values, written down as exceptions in the data contract (README). On the shipped database they change nothing
  (checked: its content snapshot stays identical; only the list of applied migrations grows).
- New migrations: `BsonDocument` for structure changes; domain types only to add records.

**DMTools.Migrations.FiveETools** (build-only): the seven migrations that read the 5e.tools folders and their
importers, moved, switched from the legacy objects to the domain entities, otherwise unchanged; listed as legacy code
(no nullable/analyzers) until they are cleaned in a later phase. No console prompts in a library: the folder comes
from an option or environment variable, else the migration fails with a clear message. Checked once by building a
database from scratch with today's tool and with the new one and comparing their content without ids.

**DMTools.DatabaseBuilder** (today's DatabaseCreationTool): `System.CommandLine`; `migrate` (all pending, including
5e.tools; `--database`, default the repository's `database/` file), `build --output` (from scratch),
`import-sqlite --source` (Microsoft.Data.Sqlite). No menu, no `App.config`.

**WPF app**: start-up uses `DatabaseLocation` + `DatabaseInitializer` + the migrator (shows a message from the
result) and no longer runs the start-up fixes; its data code points at the same path. Nothing else changes.

**Tests**:
- Domain: the rules and parsers.
- Persistence: each repository on a temporary database; a **round trip per collection on the shipped database**
  (document → entity → document equals the original, apart from the computed fields and null → empty text);
  reading a **DM Tools 1.x user database generated by today's code** at test time (legacy controllers: new monster,
  skills from the skill window, player characters, encounters, saved fight, homebrew...), which covers `_type`,
  nulls and old shapes; the initializer (first launch, update with backup, missing shipped database, legacy copy on
  Windows).
- Migrations: as today, plus the new migrations (on the shipped database: no content change; on fixtures: backfill,
  casing with duplicates), transaction (a failing migration is not recorded), line endings.

**Order of work** (one commit each; build and tests green at every step): Domain → Core interfaces + Persistence → Migrations + Migrations.FiveETools → WPF start-up, legacy moves → DatabaseBuilder → phase review.

**Delivered (2026-12-23)**, with these choices made on the way:
- Projects: `DMTools.Domain`, `DMTools.Core` (repository interfaces), `DMTools.Persistence`, `DMTools.Migrations`,
  `DMTools.Migrations.FiveETools` (build-only, still under the old standards), `DMTools.DatabaseBuilder`; tests for
  each (Domain, Persistence, Migrations, DatabaseBuilder). `Data` and `Controllers` moved to `legacy/`.
- The shipped database has the three new migrations applied (1794788100–300); its content is unchanged (the approved
  snapshot only lists them). A database built from nothing by the new tool has the same content as with the old tool,
  except that speeds, senses and damage modifiers read from old monster text now keep their text order.
- Persistence tests read every document of the shipped database and of a user database written by DM Tools 1.x's own
  data code (including the `_type` of skill documents), write each back unchanged, and check that the WPF data code
  reads what the new code writes (the two share the file until phase 5).
- The WPF app starts through `DatabaseLocation` + `DatabaseInitializer`; its `App.config` database setting is gone
  (it always uses the user's folder). The monster archive import calls `MonsterStatisticsBackfill`.
- Independent review: no critical issue. Fixed: the copy taken before an update is kept until an update finishes (a
  failed update no longer lets the next launch overwrite it); migrations that change existing records set only those
  fields (`StoredDocuments.SetFields`); the healing-potion formula of 1794787700 written down as an exception to the
  data contract (it ran on every database before DM Tools was distributed); the runner refuses to run inside an open
  transaction; `DatabaseConnection.Write` rolls back explicitly and `Use` is for work with its own transactions;
  collection names in one `CollectionNames` class; the main armor class rule written once (`ArmorClassEntry.MainValueOf`);
  the database tool reports a missing database instead of creating or crashing, skips a table with a bad number, and
  flushes its log; a clearer message when the shipped database is missing; more tests (failed update, legacy copy
  content, open transaction, tool commands, WPF reading new documents).
- Left for later: (phase 2) values above 32,767 written by the new code would not fit the WPF objects' 16-bit fields:
  check ranges in the use cases while both exist; logging to a file (only the debugger output today); (phase 5) in the
  WPF monster editor, deleting an armor class entry without saving leaves the monster's copied armor class stale, and
  an imported archive is not re-cased: DM Tools 1.x repaired both at every start; the Avalonia editor saves stat blocks
  whole. Found: the Initiative Manager uses the old ability modifier (rounds toward zero: Dexterity 9 gives +0); phase 2
  characterisation tests pin it before it is fixed.

### Phase 2: application core and portable PDF

1. `DMTools.Core`: book export (text model, exporters, HTML document), stat block renderer, monster archive,
   and the logic extracted from WPF code-behind (loot, encounter difficulty, initiative), each with tests.
2. `DMTools.Infrastructure`: `ChromiumLocator` (per OS), `ChromiumPdfRenderer`, `ChromiumDownloader` (with consent,
   progress, cancellation; stored in the app data folder; Linux arm64 needs a system Chromium), prerequisite checks
   (section 8), logging setup.
3. The loot, encounter and initiative logic is moved out of the WPF code-behind **unchanged first**, pinned by
   characterisation tests (fixed dice), and only then cleaned up with the tests kept green. The regression tests move
   to `net10.0` and run on the three systems.
4. The WPF app uses these services (its export buttons and stat blocks call them).

#### Phase 2 detailed design (2026-12-23, revised after the devil's-advocate review)

**Corrections found by reading the code**
- There is no encounter difficulty in today's app: the Encounter Builder filters monsters and adds them with
  quantities. Nothing to move; encounter difficulty is a new feature (after the gate, Avalonia only).
- The WPF screens keep their legacy reads: the phase 1 note "the new repositories take over its reads in phase 2" is
  dropped. The screens bind legacy objects (with change notification) and write through the legacy controllers;
  replacing only their reads would mix two models in each screen. The services take domain entities: the WPF app gives
  them a one-way copy of what the screen shows (`LegacyCopies`, legacy → domain, in the WPF project), or reads through
  the new repositories when the service needs a whole saved aggregate (stat block, monster archive).
- Initiative and encounter logic move with their view models in phase 5, not now: no screen would use a Core copy
  before then (the WPF screens hold legacy objects bound to the screen), and the code-behind's random rolls cannot be
  replayed. Phase 5 writes their tests from today's rules (d20 + Dexterity modifier, tie breaker = number of equal
  initiatives, order, rerolls, damage and healing) and fixes the Dexterity modifier rounding then.

**DMTools.Core** (no UI, no direct access to files, processes or network):
- `Books/`: `BookText` (parsing) and `BookHtml` (rendering), `BookDocument` with `BookTemplate` (book.css, book.js,
  fonts and parchment as embedded resources: nothing to find next to the program, which also solves the macOS bundle
  paths), `FeatBook`, `RaceBook`, `ClassBook` (today's exporters, which only build the document now), `StyleHints`,
  `EntryTextCleaner` (today's FeatTextCleaner, also used by the race editors), `BookOptions`, `IPdfRenderer`,
  `BookExporter` (builds, then prints; the all-classes book gets a longer time limit). The feat order no longer
  depends on the computer's language.
- `StatBlocks/StatBlockRenderer`: the HTML of a saved `MonsterStatBlock`, template embedded. Changes on purpose, each
  reviewed in the approved files, which are compared one element per line so a change shows as the lines it changes:
  saving throws and skills in book order (today: database order); the monster's own proficiency bonus when it has one
  (today ignored, though the editor sets it; no shipped monster has one); challenge ratings written the same in every
  language (no "0,25"); no "ft." after a passive Perception; `&`, `<` and `>` escaped (today a "<" breaks the page).
  An embedded font waits for phase 5: the WPF stat block view (Internet Explorer engine) cannot load the book's fonts.
- `Monsters/MonsterArchive`: `.dmtm` files in DM Tools 1.x's exact format, both ways: the same file names and order
  (`Monsters.json` first, `Characteritics.json` spelled as 1.x does), 1.x's JSON written with Newtonsoft through
  records in 1.x's shape (field names, computed fields written, every text non-null). Pinned by archives recorded with
  1.x's code: today's, and the first version's, whose skills carry only an id. Import gives new ids, finds skills by
  name or else by id, puts a monster type or subtype in the casing of the user's lists and adds a missing one (1.x did
  both at every start), and fills armor class, speeds, senses and damage modifiers from the old text of monsters made
  before they were structured (`OldMonsterStatistics` in Domain; the migration keeps its own copy of the completion
  rule, while both use Domain's text parsers, as the migration did in phase 1).
- `Loot/`: `IDiceRoller` (the same calls as `System.Random`, so a seeded roller replays today's rolls) and
  `RandomDiceRoller`, `DiceExpression` (today's LootRoller), `Coins`, `TreasureRoller` (today's TreasureGenerator)
  over an `ILootCatalog` (items, spells, tables, table lines), `RolledLoot`. The Loot Generator builds its catalog from
  its own lists, so a roll sees exactly what the screen shows. Characterisation: the legacy LootRoller first gets a
  settable `Random`; a Windows-only test rolls the legacy and the Core code with the same seeds and compares; then the
  legacy code is deleted and the Core tests keep fixed expectations.
- `UserFolders`: the per-user data folder and its sub-folders (logs, web view data), used by `DatabaseLocation` too.
- `MonsterRepository.Save` refuses numbers that do not fit the 16-bit fields of the WPF objects (armor class, hit
  points, scores, bonuses, speeds, senses, dice) while the WPF app shares the database.

**DMTools.Infrastructure** (new; depends on Core):
- `Pdf/ChromiumLocator`: Edge, Chrome, Chromium or Brave (Windows: registry App Paths then program folders, Edge first
  so the output stays the same; macOS: `/Applications` and `~/Applications`; Linux: the `PATH`, skipping snap packages,
  which cannot read the temporary files). The candidates per system are a pure function, tested on every system.
- `Pdf/ChromiumPdfRenderer` (`IPdfRenderer`): today's EdgePdfPrinter, asynchronous, cancellable, kills the browser's
  whole process tree on time-out or cancel, same arguments.
- `Logging/`: a rolling log file in the logs folder (Serilog file sink: one file per day, a week kept).
- Moved to phase 4, where their screens are: the chrome-headless-shell downloader (macOS and Linux without a browser)
  and the system check (it depends on the web view chosen in phase 4).

**WPF app** (minimum changes):
- Book exports, the editors' previews and checks: Core's book classes, `BookExporter` with `ChromiumPdfRenderer`.
- Stat blocks (Monster Manager, monster editor, which saves before showing it, Initiative Manager panel):
  `StatBlockRenderer` on the stat block read by id through `IMonsterRepository`.
- Monster import and export: `MonsterArchive`; the dialogs stay in WPF. An import saves whole new monsters through
  `IMonsterRepository`, which the WPF data code already reads (tested in phase 1).
- Loot Generator: `DiceExpression`, `Coins`, `TreasureRoller` with its own catalog. Its result list stays WPF until
  phase 5.
- The log goes to the file. Removed from WPF: the book classes but the WebView2 preview, the PDF printer,
  `StatBlockHelper` and its template, `MonsterFileHelper`, `LootRoller`, `TreasureGenerator`, the book assets.

**Tests**: `DMTools.Core.Tests` (each service; the archive: round trip, both recorded 1.x archives, what it writes read
back by a frozen copy of 1.x's reading code), `DMTools.Infrastructure.Tests` (candidates per system, a PDF printed per
book export, skipped when no browser is found; log file). `DMTools.Regression.Tests` moves to `net10.0` on the three
systems: the book HTML stays identical; the stat block files change as listed above.

**Order of work** (one commit each, green at every step): books → stat blocks → monster archive → loot
(characterisation, then the move) → Infrastructure and the WPF PDF/log switch → phase review.

**Delivered (2026-12-23)**, with these choices made on the way:
- New projects `DMTools.Infrastructure`, `DMTools.Core.Tests`, `DMTools.Infrastructure.Tests`; `DMTools.Regression.Tests`
  is `net10.0` and no longer references the WPF app, so the whole baseline runs on the three systems.
- Books: the approved HTML is byte-identical through Core. The WPF exports print through `BookExporter` and
  `ChromiumPdfRenderer` (Edge first on Windows, the same arguments as before).
- Stat blocks: the approved files are compared one element per line (the reformatting alone was checked to change no
  content); the intended changes listed in the design are the only differences.
- Monster archive: 1.x stores skill names without spaces ("SleightOfHand", "AnimalHandling"), so the archive writes
  them that way and reads either spelling (found by the test that runs 1.x's own import code on what DM Tools 2
  writes). Newtonsoft.Json is used by Core for this format only.
- Loot: the legacy and the Core code gave the same results and log for 40 seeds over every treasure table, loot
  tables, spell scrolls, coins and picks, before the legacy code was deleted.
- The WPF app writes its log to `Logs/` in the user's DM Tools folder (from the information level: a start line with
  the version and the database, each PDF printed, warnings and errors, including any error that reaches a screen).
- Independent review: no critical issue. Fixed: a failed monster export no longer destroys an archive already in the
  folder (made in memory first); an import is all or nothing (`IMonsterRepository.SaveAll`, one transaction; new types
  added after) and an archive without monsters, with the same monster twice, or with a part of a missing monster is
  refused; a failed import says so plainly; the browser is waited for after it is stopped and a refusal to stop it does
  not hide the time-out; null coin values of old treasure tables; tests for cancelling a print, a hoard's gems on their
  table, and the refused archives. Answered: the WPF editors now pass empty text where they passed null, which
  changes nothing stored (LiteDB stores empty text as null); the archive records stay in one file (an internal
  description of 1.x's format).
- Left for later: initiative and encounter logic with their screens (phase 5); the chrome-headless-shell downloader
  and the system check (phase 4); an embedded stat block font (phase 5).

### Phase 3: Windows installer (updates by a newer installer for now)

1. Velopack packaging of the WPF app (self-contained .NET 10, no runtime to install), packId `DMToolsApp`, WebView2
   runtime installed if missing (Velopack prerequisite).
2. Release workflow: on a version tag, CI builds the installer and attaches it to a draft GitHub release. Updates:
   plan B for now (D11): the owner shares the `Setup.exe`; a newer `Setup.exe` updates the installed app and keeps the
   database. Automatic updates come with a public feed, later.
3. DM Tools 1.1 was never distributed (only the owner's PC has it): no migration path for friends is needed.
4. Verify on this PC (decided with the owner): install, first launch, update by a newer installer, uninstall →
   reinstall keeps the database; the owner checks a clean machine before the first release.
5. `build/INSTALL-Windows.md` and `build/INSTALL-Windows.fr.md`.

**Result:** friends on Windows get the .NET 10 version from one `Setup.exe`; a newer `Setup.exe` updates it.

#### Phase 3 detailed design (2026-12-24, revised after the devil's-advocate review)

**Decided with the owner (2026-12-24)**
- **Plan B for now**: the owner shares the `Setup.exe`; running a newer one updates the installed app. The app does
  not check for updates until a public feed exists (a private repository's releases need a token, which cannot be
  given to friends inside the app; options then: a public releases-only repository, or any static web host).
- DM Tools 1.1 (ClickOnce, database in `C:\Program Files\DMTools`) was **never distributed**: only the owner's PC has
  it, and there the first launch copies that database (already in `DatabaseInitializer`). No 1.1 path in the guides,
  no detection of a 1.1 install.
- The install is tested on this PC; the owner checks a clean machine before the first release.
- The install guide is written in English and in French.

**Facts checked in Velopack 1.2.161's source** (by the review): running a newer `Setup.exe` over an installed copy is
a reinstall: it asks (Update / Repair for the same version / Downgrade for an older one), **stops DM Tools if it is
running** (unsaved changes lost), replaces the install folder, then starts the app. `vpk pack` needs `--mainExe`
(else it looks for `DMToolsApp.exe`); authors default to the packId. A missing WebView2 runtime is downloaded by the
installer (internet needed; cancelling it cancels the install).

**Packaging**:
- The WPF app gets a `Program.Main` (`[STAThread]`) that calls `VelopackApp.Build().Run()` before anything else
  (Velopack runs its install, update and uninstall hooks there and exits before WPF starts), then creates `App`, calls
  `InitializeComponent()` (resources and `StartupUri`) and runs it. `App.xaml` becomes a `Page`, as Velopack documents
  for WPF, so there is one `Main`. No hooks of our own: the database, logs and web view data are in
  `%LocalAppData%\DMTools`, outside the install folder `%LocalAppData%\DMToolsApp`, so an uninstall or an update
  leaves them alone.
- `vpk` (Velopack's packaging tool) is a local .NET tool pinned in `dotnet-tools.json` at the same version as
  the NuGet package; it is run with `--skip-updates` (no network check of its own).
- `build/Pack-Windows.ps1 -Version x.y.z`: refuses a version whose `x.y.z` differs from `VersionPrefix` (the next
  release, in `Directory.Build.props`) or a `vpk` whose version differs from the package's; publishes the WPF app
  (Release, `win-x64`, self-contained, English resources only, no single file or trimming, which WPF does not
  support); checks that the published database is a real database and not a Git LFS pointer; packs into a fresh
  `artifacts/installer` folder: packId `DMToolsApp`, title and authors "DM Tools", the app icon, `--mainExe
  DMTools.exe`, `--framework webview2`, Velopack's default shortcuts (desktop, Start menu), no portable zip. The same
  script runs in CI and by hand.
- Frozen from now on, so automatic updates can be added later without reinstalling: packId `DMToolsApp`, the default
  channel `win`, `win-x64`; each release keeps Velopack's full package and `releases.win.json` beside the `Setup.exe`.
  Copies installed before the update check exists need one more `Setup.exe` by hand.
- Version: the script stamps it into the app; the start line of the log writes the full version (`1.2.0-beta.1`, not
  `1.2.0.0`).

**CI**:
- The Git LFS steps (list, cache, pull) become one composite action shared by both workflows.
- `build.yml`, Windows job: packs an installer on `main` and on pull requests (not on every branch push), so a broken
  packaging is seen early; not uploaded.
- `release.yml`: on a `v*` tag, on Windows (`contents: write`): build and test, pack with the tag's version (without
  the `v`), `gh release create --draft` with every file `vpk` made (the `Setup.exe`, the full package,
  `releases.win.json`, `assets.win.json`, `RELEASES`) and both guides.

**Install guides** (`build/INSTALL-Windows.md`, `build/INSTALL-Windows.fr.md`, the French one quoting Velopack's French
dialog texts), short, for friends, no screenshots (the dialog texts are quoted instead): install (the installer is not
signed: SmartScreen's "More info" → "Run anyway"; Smart App Control, on some new Windows 11 PCs, blocks it with no
way around except turning it off); WebView2 downloaded if missing; update (**close DM Tools first**, run the newer
`Setup.exe`; never an older one); uninstall (the data is kept; where it is, to back it up or remove it); the log to send
when something fails. The `Setup.exe` (size measured on the first build) is shared by link (OneDrive, Google
Drive...): Discord's free upload limit is 10 MB.

**Verified on this PC** (no DM Tools or debugger running): `%LocalAppData%\DMTools` renamed aside, and restored by
renaming back after; two test versions built by the script (`1.2.0-test.1`, `1.2.0-test.2`):
- install test.1: first launch copies the 1.1 database from `C:\Program Files\DMTools` (log line); once more with
  that file renamed aside: the shipped database is copied;
- a marker record added to the user database; install test.2 over it, with the app running (stopped by the installer)
  → the app is test.2, the marker kept; test.2 again (Repair) and test.1 (Downgrade) behave as described;
- in the installed app: the screens, a stat block, a book preview and a PDF export (the self-contained build and
  WebView2);
- uninstall: install folder, shortcuts and Apps entry gone, `%LocalAppData%\DMTools` kept; reinstall: marker kept.
Not verifiable here: a machine without WebView2, Smart App Control on (the owner's clean-machine check).

**Delivered (2026-12-24)**, with these choices made on the way:
- Velopack 1.2.161 in the WPF app (`Program.Main`, `App.xaml` as a page); `vpk` pinned in `dotnet-tools.json` (the .NET 10
  SDK puts the manifest there, not in `.config`); `build/Pack-Windows.ps1`; `release.yml`; the shared LFS action;
  guides in English and French. The installer is about 88 MB.
- The main menu shows the real version (it said "v1.0"); `AppVersion` in Core gives it with its label.
- Checked on this PC with two test versions, as planned: first launch from the 1.1 database and from the shipped one
  (log lines), update over a running copy (stopped by the installer; marker kept), Repair and Downgrade dialogs read and
  cancelled (cancelling changes nothing), uninstall (install folder, shortcuts, Apps entry gone; data kept), reinstall
  (data kept), and in the installed app the ten screens, a stat block and the WebView2 book preview. The update was run
  with `--silent` (Velopack's buttons cannot be pressed by UI automation); without it, the dialog offers "Update". The
  user's folder and the 1.1 database were restored afterwards. Not run here: a PDF export from the installed app (it
  opens the default PDF viewer; the same code prints in the tests), the CI workflows (they run on the owner's push).
- Independent review: no critical issue. Fixed: the browser's download warning and the uninstall steps of Windows 10
  and 11 in the guides; the guides read as plain text and are shared beside the `Setup.exe` (a private repository's
  release is not visible to friends); a readable version on the main menu; the pack script's XML reads and folder
  cleanup fail with a clear message; the file list of the release; tag pushes no longer run the build workflow twice;
  the LFS list file ignored; the README runs the script under Windows PowerShell's default policy.

### Phase 4: Avalonia foundations and go / no-go spike

1. `DMTools.Presentation` (view models, no Avalonia) and `DMTools.App` (Avalonia): generic host + DI, logging,
   start-up (database initializer before the main window), dark theme (palette, shared styles, embedded fonts: Gelasio
   for the UI text that used Georgia), shell window with navigation, the services the spike uses (dialogs, file
   picker, notices, web preview with a fallback message).
2. **Spike: the hardest screen**, the monster editor (with a minimal monster list to open one).
3. Run on Windows and on Linux (WSL2 + WSLg on this PC); macOS and Linux also by a CI smoke run of the real app; the
   macOS friend in phase 6.
4. **Gate**: a technical go / no-go checklist, and the time the spike took (to re-estimate phase 5). A blocker stops
   us to decide (alternative: a web UI in a native shell). Otherwise continue; from here, **new features go to
   Avalonia only**.

#### Phase 4 detailed design (2026-12-24, revised after the devil's-advocate review)

**Decided with the owner (2026-12-24)**: the Linux run is done in WSL2 + WSLg on this PC (the owner installs WSL when
the check is reached); the macOS friend tries the first real package in phase 6.

**Facts checked (2026-12-24)**: Avalonia **12.2.2** is the current stable version (net10.0). The WebView is open source
since Avalonia 12: `Avalonia.Controls.WebView` **12.1.2**, MIT, on WebView2 (Windows), WKWebView (macOS) and WebKitGTK
4.1 or WPE (Linux; WebKitGTK needs GDK's X11 backend, so Avalonia's opt-in Wayland backend stays off), with a headless
mode (D1 confirmed). The native web view is drawn above everything in its area ("airspace": only Linux WPE renders
off-screen), so nothing may overlap it. `Avalonia.Headless.XUnit` requires xUnit v3 below 4 (the repository uses 4.0.4
on Microsoft Testing Platform 2): the UI tests use `Avalonia.Headless` directly (`HeadlessUnitTestSession`) under
xUnit 4 instead. Avalonia does not support variable fonts (missing weights are synthesized): Gelasio is shipped as
static Regular, Italic, Bold and Bold Italic files with its OFL licence. CommunityToolkit.Mvvm 8.4.2;
Microsoft.Extensions.Hosting 10.0.16; the classic Fluent theme (`Avalonia.Themes.Fluent`, not Fluent2).

**A preview that cannot harm the real data** (replaced in step 5.1, by the owner's decision: the new app works on the
user's data, one DM Tools at a time): until the Avalonia app replaces the WPF app (phase 7), it is a preview
and keeps its own folder, `%LocalAppData%\DMTools\Preview` (database, log, web view data; same layout on macOS and
Linux). Its first launch copies the user's database (else the shipped one). The two apps therefore never open the same
LiteDB file, never overwrite each other's saves, and never share a log or web view folder. One constant, removed in
phase 7.

**Projects**:
- `DMTools.Presentation` (`net10.0`, no Avalonia reference, so the compiler keeps view models free of UI types): view
  models (CommunityToolkit.Mvvm), the service interfaces they use (`INavigationService`, `IDialogService`,
  `IFilePickerService`, `INoticeService`), `EditableList<T>` (add, remove, move up and down: the one rows pattern).
- `DMTools.App` (Avalonia, the composition root): `Program`, `App`, views, theme, the Avalonia implementations of the
  services, the `HtmlPreview` control.
- Tests: `DMTools.Presentation.Tests` (view models, plain xUnit) and `DMTools.App.Tests` (headless UI tests). Both are
  in `DMTools.CrossPlatform.slnf`.

**DMTools.App**:
- Start-up: `Host.CreateEmptyApplicationBuilder` (content root = the program folder, no settings files or watchers):
  logging to the preview's log file, `AddPersistence`, `AddMigrations`, `AddInfrastructure`, the app's services and
  view models; the host is disposed on exit (the log is flushed). The database is prepared (`DatabaseInitializer`)
  before the main window; a start-up error window (message, log folder) if that fails. Unhandled exceptions on the UI
  thread are logged and shown; unobserved tasks are logged.
- Theme: Fluent, dark variant, the WPF palette (amber `#E69A28` on near-black, parchment text `#F0E6D3`) as
  resources; shared styles (amber, ghost and danger buttons, inputs, section headings, rows, cards); Gelasio embedded
  for what was Georgia; Inter (`Avalonia.Fonts.Inter`) for the few Segoe UI texts.
- Shell and navigation: `MainWindow` shows `ShellViewModel.CurrentPage`. `INavigationService`:
  `NavigateTo<TViewModel>(Action<TViewModel>? prepare)` (the monster id is given that way), `GoBack()`; the back stack
  keeps the pages it covers (the list keeps its search, and refreshes when shown again); a page left for good is
  disposed if it is disposable. Before leaving a page, and before the window closes (`Window.Closing` is cancelled,
  then closed again if allowed), the page is asked (`INavigationGuard.CanLeaveAsync`). A `ViewLocator` finds `XxxView`
  for `XxxViewModel`; a test checks every page view model has one.
- Dialogs are separate windows, notices are shown in a status area of the shell: nothing is drawn over the web view.
- `HtmlPreview`: a `NativeWebView` showing an HTML string, in a fixed column (never inside a scroll viewer). It
  updates the page's content by script after the first load (no flicker, the scroll position kept). It shows a short
  message instead when no web view engine is available (on Linux: neither WPE nor WebKitGTK 4.1, detected as Avalonia
  chooses them, or the control's own failure). The WebView2 data folder is the preview's.
- Main menu: the ten buttons of today; those not ported yet are disabled, with a tooltip (`ShowOnDisabled`) saying
  they are still in the Windows app.
- Keyboard: Ctrl+S saves, Esc goes back (through the guard); focus goes to a new row; icon buttons have automation
  names (also used by UI scripts).
- A `--smoke` option (CI only): opens the editor on the first monster, waits for the preview, prints the web view
  engine that showed it, stays open for CI's screenshot (`import` on Linux, `screencapture` on macOS), exits with 0,
  or 1 on failure (also when DM Tools cannot start).

**Spike: the monster editor** (and a minimal monster list: search by name with a short pause, new, open):
- `MonsterEditorViewModel` edits one `MonsterStatBlock`, loaded whole and saved whole (`IMonsterRepository.Save`),
  synchronously (milliseconds). Save is enabled only when something changed (an unedited monster is never rewritten:
  migrations recognise records the user changed).
- Fields: identity, armor classes, hit points and dice, speeds, the six ability scores and saving throws, skills,
  damage modifiers, senses, languages, condition immunities, challenge rating and proficiency bonus, traits, actions,
  legendary actions per round, lair intro, regional effects. Copy and delete (confirmed). Export this monster to a
  `.dmtm` file (`MonsterArchive`, through `IFilePickerService`: tests the file dialogs on each system).
- **Free text stays free text**: size, type, subtype, alignment, speed and sense types, the attack ability, range and
  damage type are editable combo boxes whose list always contains the current value, so a value outside the lists
  survives load and save; languages and condition immunities are text, with picking help. Tested.
- Numbers: integer boxes limited to the 16-bit range (`DmTools1NumberLimits`); the challenge rating from its fixed list
  (0, 1/8, 1/4, 1/2, 1–30), so no decimal is typed in any culture.
- Data rules, tested: the action kinds stay the four independent check boxes they are in the data; one score per
  ability (a missing one is added at 10, a duplicate keeps the first); at least one armor class (a problem otherwise);
  saving the speeds, senses or damage modifiers clears the old text field they replace (else an archive import would
  bring it back); a "proficient" button fills a saving throw or skill bonus (only the bonus is stored, as in WPF); after
  saving, the editor reloads the stat block (the repository numbers and copies values); Copy opens an unsaved copy
  named "… (copy)" with new ids.
- The seven editor windows of the WPF page become **inline sections** (`EditableList<T>` rows): everything visible,
  the rows pattern written once.
- A **live stat block preview** beside the form (`StatBlockRenderer` on the current edits, refreshed after a short
  pause), with Gelasio inlined in the preview page so it reads the same on the three systems (the WPF preview keeps
  Georgia).
- Leaving with unsaved changes asks: save, discard or stay.
- Not in the spike (phase 5 step 4; the WPF editor stays the full editor until then): the libraries of every action and
  trait with "Apply", the "Generate" description templates.

**Tests**: view model tests (load, edit, save, copy, delete, export, problems, guard, navigation, free text surviving,
data rules; the challenge ratings under the French culture, the only culture-sensitive input left); the save tests also run against the real `MonsterRepository` on a
temporary database. The in-memory monster repository copies what it stores and returns (as the real one does) and
moves to `DMTools.TestKit` with the other fakes. Headless UI tests: the app starts on the main menu; list → editor →
change → save; the guard on close; the theme's resources and fonts (Skia drawing).

**CI**: the headless tests on the three systems; the `--smoke` run of the real app on macOS and on Linux (under
`xvfb-run`, with WebKitGTK installed), its screenshot kept as an artifact.

**Moved to phase 5, with their screens**: the chrome-headless-shell downloader (book export, step 2) and the system
check screen (Configuration, step 1); the launcher.

**Gate** (after the spike), two parts:
- Technical checklist: the app, the editor and the preview work on Windows 10/11, in WSL (window, fonts, the preview,
  a file dialog, saving), in the CI smoke runs on macOS and Linux (screenshot), and headless on the three; a dialog
  over the preview; dark title bar on Windows (Linux decorations belong to the desktop). WSLg is not a full Linux
  desktop: a real desktop is tried in phase 6.
- Effort: the sessions the spike took (the skeleton counted apart), used to re-estimate phase 5.

**WSL run**: `wsl --install` (virtualization on in the BIOS), then in Ubuntu the packages `libx11-6 libice6 libsm6
fontconfig libwebkit2gtk-4.1-0`; the app published `linux-x64` self-contained and copied into the Linux file system
(not `/mnt/c`); if the preview is blank, `WEBKIT_DISABLE_DMABUF_RENDERER=1` is tried before calling it a blocker.

**Order of work** (one commit each, green at every step): projects, host, start-up, theme, shell, navigation, dialogs,
tests → monster list → monster editor view model and rules → editor view, live preview, export → smoke run and CI →
WSL run and phase review.

**Delivered (2026-12-24)**, with these choices made on the way:
- Projects `DMTools.Presentation`, `DMTools.App`, `DMTools.Presentation.Tests`, `DMTools.App.Tests`. The monster list and
  editor work as designed: live preview, free text kept, whole saves, leave guard, copy, delete, export.
- Facts found on the way:
  - The Windows manifest (supported OS) is required: without it the web view's native window cannot be created.
  - Avalonia's headless session must be one per test assembly: the default, one per test, never finishes disposing in
    12.2.2.
  - .NET gives an empty application data path when `~/.local/share` does not exist yet (a new Linux account): the folder
    is now created (`UserFolders`). Found by the WSL run.
  - The web view can print a page to PDF on the three systems (`NativeWebView.PrintToPdfStreamAsync`): phase 5 checks
    whether it can replace the planned chrome-headless-shell download for the book exports.
- Pages are created by `NavigationService` outside the container (which kept every disposable page until the app
  closed); a page is asked about unsaved changes only when it is left for good, and closing the window asks every open
  page.
- Old text fields: only the text of a list left empty is cleared on save (an archive import would bring it back);
  the text of a list with entries is kept (it may hold wording the list cannot).
- Independent review: no critical issue; its findings are fixed (see the "review fixes" commit). Not done: the action
  and trait libraries and "Generate" (phase 5, as designed).

**Gate result (2026-12-24): go.**
- Technical checklist:
  - Windows 11 (this PC): app, editor, live preview in WebView2, edit and save, the unsaved-changes dialog over the
    preview, the system's save dialog for an export (the archive imports back), dark title bar, `--smoke` exit 0.
  - Linux (WSL2 + WSLg, Ubuntu 26.04, WebKitGTK 2.52.6): window, fonts, preview, edit and save, the GTK save dialog
    for an export (the archive imports back), the unsaved-changes dialog, `--smoke` exit 0. WSLg draws its own title
    bar; a real Linux desktop is tried in phase 6.
  - Headless UI tests pass on Windows; on Linux and macOS they, and the CI smoke runs, run at the owner's next push.
  - Not checked: Windows 10 (no machine); macOS beyond CI (the friend, phase 6).
- Effort: the skeleton and the spike (the monster editor, the hardest screen) took one long session, with the review
  and its fixes. The patterns the other screens reuse are written (navigation, dialogs, editable lists, list sections,
  preview, free-text fields, whole saves): phase 5 is re-estimated at 15–25 sessions (was 25–35), to be checked after
  its first two screens.

### Phase 5: port the screens

Order (each step: view model with its unit tests, view with a headless UI test of the screen's main flow, reviewed
and committed):

1. Main menu, Configuration (with the "system check": database, log, PDF engine, web preview), House Rules
2. Feats, Races, Classes + their editors and previews; book export dialog; class table editor (code-built grid, not
   the deprecated DataGrid)
3. Loot Generator
4. Monster Manager + import/export; remaining monster editor windows
5. PC Manager / PC edition; Encounter Builder; Load Encounter (from phase 2: `MonsterFilter` and `EncounterDraft` in
   Core, tested from today's rules)
6. Initiative Manager (stat block preview, leave guard; from phase 2: `InitiativeTracker` in Core, tested from today's
   rules, with the Dexterity modifier rounded down)

**Delivery (2026-12-24)**: each step is a delivery of its own, as a phase was: design (with a devil's-advocate review
when it holds new design), code, independent review, commits, report; the owner reviews and pushes before the next
step. Since step 5.1 the new app works on the user's data, one DM Tools at a time (owner's decision).

#### Step 5.1 detailed design (2026-12-24, revised after the devil's-advocate review): main menu, Configuration, House Rules

**Decided with the owner (2026-12-24)**
- **The new app works on the same data as the installed app**: the preview's own copy (phase 4) ends. Both apps open
  the user's database (`%LocalAppData%\DMTools`), and **one DM Tools runs at a time**: each app takes a lock at start
  (a named system mutex) and, when the other holds it, says "DM Tools is already open" and stops. So the new app's
  whole-record saves never meet the WPF app's partial saves, and the two never open the file together. Logs and web
  view data are shared too (never at the same time). The phase 4 `Preview` folder is no longer used (the owner may
  delete it).
- House rule tables: a Markdown separator line (only dashes, colons, bars and spaces: "|---|:--|") is skipped.

**Today's screens** (read in the WPF code): Configuration edits the lists of monster types and subtypes: one name box
with Add, Rename (the selected entry) and Delete; monsters keep their text (the type is free text). House Rules lists
the rules (search in titles and texts), shows the selected one, and creates, edits (an editor window with a live
preview), deletes and orders them; a new rule goes last (`max(SortOrder) + 1`); after a save the saved rule is
selected.

**Core**: `HouseRules/RuleText`: `Parse(text)`, exactly DM Tools 1.x's rules (a trimmed line starting with "##" is a
heading, any number of "#", checked before tables; a line holding "|" is a table row, its outer bars removed, cells
trimmed; consecutive rows make a table, a blank line ends it; every other line is its own paragraph), plus the
separator lines skipped; each table row keeps its line number. `Warnings(text)` from the same parse, never blocking:
"line 12: 2 cells, the header has 3", a table of one line (a "|" in a sentence makes a table, as in 1.x).

**Infrastructure**: `Processes/SingleInstanceLock` (the named mutex, also taken by the WPF app); `Linux/LinuxPackageCommand`
(`/etc/os-release`, else `/usr/lib/os-release`; `ID`, then each `ID_LIKE` token; immutable systems, Fedora
Silverblue/Kinoite and SteamOS, and unknown distributions get "install WebKitGTK 4.1 with your package manager").

**Presentation**:
- `ConfigurationViewModel`:
  - System check: lines built here from facts the app gives (`ISystemFacts`: version, operating system and
    architecture, database path, log folder, the web view engine found or why none, the Linux install command), so the
    wording, statuses and actions are tested: version and system; database (path); log folder (Open); web view
    (engine and version, or what to install: on Linux the command with Copy, on Windows the WebView2 Runtime page).
    "Copy report" copies every line as text, for a friend to send. The PDF engine line comes with step 5.2, when the
    engine is chosen (Chromium or the web view's own printing).
  - Monster types and subtypes (`LookupListViewModel`, one class for both), WPF's model: a name box with Add, Rename
    (the selected entry), Delete; a name already in the list, ignoring case, is refused (except the entry itself: a
    change of case is a rename); delete asks first and says how many monsters use the name ("they keep it as text").
    No timer, nothing pending when the page is left.
- `HouseRulesViewModel`: search in memory as you type; the selected rule shown; New, Edit (also Enter and double
  click), Delete (asks; also the Delete key), Move up and down (disabled while searching, and at the ends; saved order).
  Coming back from the editor, the saved rule is selected (the editor reports its id through a callback given when it
  is opened; the search is cleared if it hides it).
- `HouseRuleEditorViewModel` (a page): title and text, the live preview (redrawn as you type: native controls, short
  text), the guide (the syntax in four lines), Insert heading and Insert table (at the end of the text, after a blank
  line, so a table never joins the one before), problems that block (no title) and warnings that do not (uneven
  tables), Save (Ctrl/Cmd+S) only when changed; a new rule is saved last in the order; the leave guard.
- Services: `ILauncherService` (open a folder; open a web page) and `IClipboardService` (copy a text).

**App**: the views; `RuleTextView` (the blocks with the app's controls, selectable text, tables limited in width so long
cells wrap; colours from the theme) and a Copy text button; `SystemFacts`; `LauncherService` (`TopLevel.Launcher`;
a failure becomes a notice; paths are also selectable text); `ClipboardService` (Avalonia 12's clipboard extensions;
no clipboard is a notice). The preview's "no web view" message points to Configuration. The main menu enables
Configuration and House Rules.

**WPF app**: takes the lock in `Program.Main` (its only change).

**Tests**: `RuleText` and its edge cases (headings without space or with several "#", "## A | B", outer and empty
cells, a "|" in a sentence, a separator line, uneven rows with line numbers, two tables apart, "\r"); the house rules
of the shipped database parse; `LinuxPackageCommand` (ID only, ID_LIKE, quoted tokens, Silverblue, SteamOS, unknown);
the lock; view models (lists: add, rename, case-only rename, duplicate, delete with count; rules: search, order with and
without search, new rule last, selection after save, guard; editor: warnings do not block, insert after a table;
system check lines and report); headless: the three screens open, a rule with a long table wraps.

**Delivered (2026-12-24)**, with these choices made on the way:
- The lock is a file in the user's DM Tools folder (`DMTools.lock`, opened for one process only: a share mode on
  Windows, flock on Linux and macOS), not a named mutex: a mutex without a prefix is scoped to the terminal session
  on Linux and macOS, and belongs to a thread. It is released when the process ends, even by a crash.
- The Windows app already installed (phase 3's release) does not take the lock: the new app also refuses to start while
  a `DMTools` process runs. The other way round (the old installed app started while the new one runs) cannot be
  stopped by the old code: **install a release built from step 5.1 or later before using the new app on real data**.
- The Windows app fills an empty type or subtype list with the defaults each time it loads it (as in 1.x): emptying a
  list in the new app is undone by the next start of the Windows app (until phase 7).
- The web view's data folder of the new app is `WebView2/App` (the Windows app, with other options, uses `WebView2`).
- Rule tables look as in 1.x (the header as typed, every other row shaded, a minimum column width), styled by theme
  classes; a separator line is skipped only right under the header (a row of dashes lower down is a row).
- The unsaved-changes question is written once (`UnsavedChanges.CanLeaveAsync`) for the two editors.
- Independent review: no critical issue; its findings are fixed (the lock above; Enter, double click and Delete only
  when the command may run; one empty-list message; the delete keeps the user's place; tests that the WPF data code
  reads the house rules and the types the new code writes; and smaller ones).

#### Step 5.2 detailed design (2026-12-24, revised after the devil's-advocate review): Feats, Races, Classes, their editors and previews, the book export

**Today's screens** (read in the WPF code):
- **Feats**: a filter sidebar (search in name and prerequisite, and in the description from 3 letters; source; prerequisite
  and ability score increase: Any, None, Has one; the four source boxes; Clear Filters), the count, the list, the
  selected feat's details (source, prerequisite, ability score increase, description as text), New, Edit (also double
  click), Copy as homebrew, Delete (asks), Export PDF (the list as filtered, in name order; the title is "Homebrew Feats"
  when every feat is homebrew). The editor (a window): name, source (an editable list, "Homebrew" by default), prerequisite,
  ability score increase ("Prints as: ..." under it), description with Bullet, Options, Table and Note buttons, a guide
  (shown on demand), the print preview (the feat as the PDF prints it, a column wide), the checks ("✓ Ready to print" or the
  problems), "tidied when you save"; Save asks "may not print the way you mean... Save anyway?" when there are problems.
- **Races** (Race Points): the races list ("Common Traits" first, then the races, each with its number of traits), the
  selected race's title and description, its traits (name, cost in RP, drawbacks marked, effect; edit and delete on each
  row); the search covers every race's traits (the race shown on each row); sort: book order, name, cost; New, Edit and
  Delete race (with its traits, asks), New trait, Export PDF (an introduction filled in; "Only the Elf traits" when a
  race is selected). The race editor: name, description, guide, preview (the race's section with its traits), checks. The
  trait editor: name, cost (accepts +3, -2, −2), race (Common or a race), effect (one table cell: its lines are joined),
  guide, preview (the race's section with this trait only), checks, "Save anyway?". A new trait, or one moved to another
  race, goes last in its race.
- **Classes**: search (class or subclass names: a class found by a subclass lists only the matching ones), the four
  source boxes, the classes, the selected class's subclasses (titled by its subclass title: "PRIMAL PATHS (5)"), the
  details of the class (source, hit die, number of subclasses; Hit Points, Proficiencies, Spellcasting, Equipment,
  Multiclassing, the class table, Class Features by level, About) or of the subclass (Description, Spellcasting, its table,
  its features). New Class, New Subclass, Edit, Copy as homebrew (a class copy offers to copy its subclasses), Delete (a
  class with its subclasses, asks), Export PDF (the class and its subclasses the source boxes show, in print order: PHB,
  other books, homebrew, Unearthed Arcana, tweets), Export all classes. The editor (a window, tabs): General (name, short
  name for a subclass, source, hit die, subclass title, saving throws, proficiencies, skills, the class of a subclass,
  spellcasting ability and progression, equipment, multiclassing, description), Class table (a column chooser with a name
  box: Add, Rename, Remove; "+ Spell slots" adds the missing 1st–9th columns, kept last and in order; a 20-row grid of
  free text), Features (the list in level order, Add (at the selected level), Delete; level 1–20, name, "subclass level"
  for a class, description). No preview, no checks.
- **Book export dialog**: title (required), footer (the title by default; "Part 1 | Classes" for classes), introduction,
  an optional scope check box; the summary of what is exported. Then the save dialog, the PDF printed, a notice, the PDF
  opened.

**Delivered in three steps** (after the devil's-advocate review: about 4,300 lines of WPF code, five editors, three
screens, a new kind of dialog, the export pipeline and a new grid are too much for one review): **5.2a** the shared
pieces and Feats (the export proven on the simplest screen), **5.2b** Races, **5.2c** Classes (the table grid and the
class preview). Each enables its own button of the main menu and is reviewed and pushed before the next.

**Decided (my choices, for the owner's review)**
- **PDF engine: Chromium stays** (`ChromiumPdfRenderer`: Edge on Windows, else Chrome, Chromium or Brave; the output is
  today's, pinned by the regression files, which are Chromium output). The web view's own print
  (`NativeWebView.PrintToPdfStreamAsync`) cannot replace it yet: its settings give orientation, margins and scale only
  (the book's `@page` size and `print-color-adjust` would carry it on Windows, where WebView2 is Chromium); on macOS it
  calls `createPDF`, which makes one long page instead of book pages; WebKitGTK takes its paper size from the GTK
  settings and follows `@page` poorly; and it needs a live, hidden web view and a way to wait for book.js to lay the
  pages out (Chromium waits through `--virtual-time-budget`). A computer without any of the four browsers gets a plain
  message (what to install), and the system check gets its "PDF engine" line. The web view print and the
  chrome-headless-shell download move to phase 6, where a Mac checks them; nobody has the new app on macOS or Linux
  before then.
- **Editors are pages** (as the monster and house rule editors), with the leave guard, not windows. A page stays open
  after a save, so what 1.x did after its window closed happens once, at the first save (a class copy offering to copy
  its subclasses).
- **Every editor of exportable text gets the same aids** (owner's rule: guide, formatting buttons, live preview, cleanup,
  warnings together), the class editor included, which had none: the description buttons (`TextEdits`) on its long
  texts, a live preview, the style checks (`StyleHints`), the guide.
- **Cleanup touches only what the user changed**: on save, a field is tidied (`EntryTextCleaner` for feats, races and traits, as in 1.x;
  trimmed for classes) only when its text differs from the one loaded. Migrations keep a record the user
  changed (`StoredText.AreSame`): tidying an untouched imported text would mark it changed and stop later corrections.
  "Unsaved changes" compares the raw text with the loaded text, never the tidied text.
- **Values filled in on save, as 1.x**: an empty source is "Homebrew" (feats, classes, subclasses); a subclass's empty
  short name is its name; a feature's empty name is "Feature" and its level is kept within 1–20; the hit die is the
  number typed ("d10" → 10); a new class has d8; a new trait costs 2. A new trait, or a trait moved to another race,
  goes last in its race: its sort order comes from the repository at save time.

**Core** (new, small, tested):
- `BookDocument.PreviewPage(blocks)`: a whole page for the web view (the preview's styles, the blocks on a sheet one book
  column wide, scaled to the pane's width by a script in the head, which the preview's body swaps keep).
- Domain `Sources/SourceKind` and `SourceKinds` (official, homebrew, Unearthed Arcana, tweets and streams; "Homebrew").
- 5.2c: `ClassChapter.InPrintOrder(class, subclasses)` (PHB, other books, homebrew, Unearthed Arcana, tweets; moved from
  the WPF page); `ClassBook.ClassPreviewBlocks`, `SubclassPreviewBlocks`, `ClassTableBlock`, `FeaturePreviewBlocks` (the pieces the class
  editor previews, from the code that prints them); `Classes/ClassTableRows` (level, proficiency bonus, feature names,
  the columns' values padded to 20, a missing value empty: LiteDB gives null for an empty list item).

**Presentation**, shared (5.2a):
- `Editing/LivePreview` (owns the pause (`DelayedAction`), the page's HTML and its disposal) and `Books/PrintChecks`
  (three lists: what blocks a save, what is asked about before saving ("may not print the way you mean... Save
  anyway?"), what is only shown), used by each editor (composition, not a base class: the editors differ in what blocks
  and what asks). `UnsavedChanges.CanLeaveAsync` takes an asynchronous save that may refuse (`Func<Task<bool>>`), so
  "Save" in the leave question also asks "Save anyway?".
- `Editing/TextEdits`: bullets on the selected lines (or off when they all have one), lines inserted at the caret on
  lines of their own (Options, Table), a note at the end; text and selection in, text and selection out.
- `Sources/SourceFilter`: the four boxes, `Shows(source)`, `Description` ("official, homebrew and Unearthed Arcana"),
  `ShowAll`, a changed event.
- The export: `Books/BookExportForm` (title required, footer (the title by default), introduction, an optional scope box,
  the summary) shown by `IDialogService.ShowFormAsync(form)` (a new kind of dialog: the app finds the form's view, as
  the view locator does for pages, in a dialog window with its OK and Cancel); then `Books/BookPdfExport`: where to save
  (`IFilePickerService.ChooseNewFileAsync`: a path on this computer; none given is a message; a name without extension
  gets ".pdf" and is checked, since the dialog's overwrite question did not see it), the print through `BookExporter`
  into a temporary file (a failed print never touches the chosen file), copied to the chosen place ("open in another
  program": Try again, or choose another place), a notice, the PDF opened (`ILauncherService.OpenFileAsync`; when the
  system cannot, the notice gives the path). Messages for a missing browser and a time-out.
- The export's progress (`BookPdfExport.IsRunning`, `Progress`, Cancel) on the list pages: while an export runs, the page shows "Creating the PDF…" with Cancel (the
  notices clear themselves, an export of every class runs for minutes), every export command is disabled, and leaving
  the page or closing the window asks first and cancels it (the browser and the processes it started are stopped).
- `ISystemFacts.PdfBrowser` and the system check's "PDF engine" line (the browser found, or what to install).

**Presentation**, per screen:
- 5.2a Feats: `FeatListViewModel` (filters in memory, the count, details, New, Edit, Copy as homebrew, Delete, Export;
  coming back from the editor selects the saved feat; the export title "Homebrew Feats" when every feat is homebrew),
  `FeatEditorViewModel` (new, edit, homebrew copy "New Homebrew Feat (from X)"; "Prints as: ..." under the ability score
  increase; the name's problem blocks and is not listed with the print checks).
- 5.2b Races: `RacesViewModel` (Common Traits first with the races and their counts; Edit and Delete race disabled on
  Common; traits; search across races, the race shown on each row; sort; New, Edit, Delete race (with its traits) and
  trait; the export: the introduction filled in, the scope box "Only the common traits" or "Only the Elf traits", a
  scoped file named "Elf Traits.pdf"), `RaceEditorViewModel` (never asks before saving),
  `RaceTraitEditorViewModel` (a cost that is not a whole number blocks; "the effect is on several lines" is shown, not
  asked about; the effect's lines joined on save).
- 5.2c Classes: `ClassesViewModel` (search, source boxes, the two lists, the details as a list of blocks; choosing the
  selected class again while a subclass is shown goes back to the class (a control of its own: a list does not report
  the same selection twice); a class copy offers, at its first save, to copy its subclasses, which keep their own
  source; delete counts the subclasses; Export PDF and Export all classes (the classes the source boxes show, "No class
  matches the source boxes", the long-document warning)), `ClassEditorViewModel` (class or subclass; "Barbarian (PHB)"
  in the class choice; the tab "Extra table columns" for a subclass; `ClassTableEditor`: mutable cells, a new column
  before the spell slots and filled with "—", "Type the column name first", Remove asks, "+ Spell slots" adds the
  missing columns, kept last and in order; features re-sorted by level when the level box is left, not on each key; the
  preview outside the tabs, in a fixed column (a web view moved in and out of a tab would start again each time); a
  subclass's preview uses the class it is given to).

**App**: the views; the form dialog window; `SourceFilterView`; 5.2c: `BookTextView` (book text with the app's controls),
`ClassTableGrid` (built in code only when the columns change, never on a value edit; plain text on the Classes page,
text boxes in the editor, each writing its cell as it is typed; Enter, Up and Down move within a column, Tab along the row; not the
deprecated DataGrid).

**Tests**: Core (the preview page, print order, class table rows, the preview pieces); view models (feat filters with the
source boxes, copy as homebrew, save with print problems asks and "No" keeps the editor, only changed fields tidied,
an untouched imported feat is not "changed", selection after save; races: counts, search across races, sort, a new trait
last, a moved trait last, delete counts the traits, the export scope and file name; classes: search by subclass, source
boxes, details, back to the class, copy with subclasses once, delete counts, table editor, features order, values
filled in); the export (the form, cancel at each step, the temporary file and Try again, cancel while printing, leaving
while exporting); `TextEdits`; **the WPF data code reads what the new app saves** (a feat; a race and its traits in
order; a class with columns, empty cells and features through `ClassTableHelper.Fill`; a subclass); headless: each
screen opens on the shipped data, an editor's main flow, the class table grid edits a cell.

**Order of work for 5.2a** (one commit each, green at every step): shared pieces (Core, `LivePreview`, `PrintChecks`,
`TextEdits`, `SourceFilter`, the export and its dialog, the PDF engine line) → Feats → review fixes.

**5.2a delivered (2026-12-24)**, with these choices made on the way:
- Checked on this PC on the owner's data, looking only: the Feats page (224 feats), a feat in the editor with its book
  preview drawn and scaled to the pane, the export dialog (cancelled), the "PDF engine" line (Edge). Not run from the
  app: a whole export (it opens the PDF in the system's viewer); the export is tested with a renderer that writes a
  file, and the real print by the Chromium tests of phase 2.
- The web view preview replaces the body of the page and keeps its attributes (the sheet's class and zoom).
- Multi-line boxes write "\n" on every system (the formatting buttons and the stored texts count on it).
- The formatting buttons do not take the focus (the box keeps its selection) and have keys: Ctrl+B (bullets),
  Ctrl+Shift+O (options), Ctrl+Shift+T (table), Ctrl+Shift+N (note); Cmd on a Mac. Since 5.2b the keys work only while
  the box has the focus (a button's key ran from any field, even hidden).
- A missing browser says the same in the export and in the system check (`PdfEngineNotFoundException.DefaultMessage`).
- The Enter, double click and Delete keys of the list pages are written once (`ListKeys`).
- Independent review: no critical issue. Fixed: the editor's source list is set before the source, and a test through
  the real view checks that a feat opens unchanged and keeps its source after a save; a test of the Bullet button on
  the box's selection; a cancel just as the print ends saves nothing; leaving waits for the whole export (the temporary
  file deleted); only ".pdf" counts as the extension ("Feats vol. 2"); a browser that cannot be started is a message;
  deleting the last feat of the chosen source starts the list from the top; smaller ones (shared message, one source
  list, constructor order).

**5.2b delivered (2026-12-24)**, with these choices made on the way:
- Checked on this PC on the owner's data, looking only: the Races page (9 races and the common traits, drawbacks in
  red), a race and a trait in their editors with their previews.
- The three book editors share one description box (`FormattedText` and `FormattedTextBox`: the buttons and their
  keys), the preview with its checks (`PrintPreviewPanel`), the guide (`GuidePanel`) and the tidying rule
  (`EntryTidying`). A new *Italic* button puts the selection between asterisks (spell names); a trait's effect, printed in
  one table cell, has only that one.
- Race texts are tidied by the feat cleaner, as in 1.x. The race editor never asks before saving; the trait editor asks
  about bullets and points out an effect on several lines (joined on save).
- Independent review: no critical issue. Fixed: the formatting keys are bound on the box (they ran from the name box,
  and the hidden layout buttons' keys worked in the trait editor), with tests through the real view; italics taken away
  when selected with their asterisks or around the caret, never across lines; "1+1" is not a cost and "+2" for 2 is no
  change; no scope box for a race without traits; trait names sorted by the computer's language, as in 1.x; tests
  through the real view that a trait saved twice keeps its race, of a search cleared for a saved trait, of the book order
  across races; one text-changed event instead of three handlers. Not done: one toolbar control for the editors' Save,
  Guide and problems rows (five views lay them out alike; kept in each view for now).

**5.2c delivered (2026-12-24)**, with these choices made on the way:
- Checked on this PC on the owner's data, looking only: the Classes page (classes, subclasses, the details with the
  class table), a subclass and a class in the editor on its three tabs, each with its preview; every shipped class and
  subclass opens unchanged (tests, and the review through the real view: 245 entries).
- The Classes page draws book text with the app's controls (`BookTextView`, italics from `BookText.Runs`) and class
  tables built in code (`ClassTableGrid`, `EditableClassTableGrid`).
- The class editor's long texts (description, starting equipment, multiclassing, each feature) have the formatting
  buttons and the wording hints; the preview beside the tabs shows the open tab's part.
- An untouched table and features are saved as they were; once one changed, they are saved as typed, trimmed.
- Independent review: no critical issue. Fixed: the spellcasting ability and caster progression boxes are suggestion
  boxes (an editable list put a stored "wisdom" in its own case: the class opened as changed), with a test through the
  real view; the features are put in level order when the level box is left; Enter and Delete in the classes list act
  on the class; the grid is built once for many changes and lets go of the columns it watched; the spell slot headers
  say their group again on the Classes page; equipment and multiclassing have the buttons and the hints; a feature's
  text is trimmed on save; tests for typed hit dice, a cleared short name, a homebrew subclass copy, the classes list's
  keys.
- **Step 5.2 is complete** (Feats, Races, Classes; the book export on the three).

#### Step 5.3 detailed design (2026-12-24, revised after the devil's-advocate review): Loot Generator

**Today's screen** (read in the WPF code): one page with three modes and two panels always shown on the right:
- **Items**: a filter sidebar (search in names, and in descriptions from 3 letters; rarity chips: Common, Uncommon, Rare,
  Very Rare, Legendary, Artifact, Varies, Mundane, any number ticked; category; attunement: Any, Requires, No
  attunement; source; "Magic items only", ticked by default; Clear Filters), the count, the list (name, rarity,
  "· attunement"), "Roll random" N (1–100) distinct items among those listed, "+ New Homebrew Item". A double click adds
  the item to the table chosen under the details.
- **Loot tables**: the tables (the user's own first), a name box (Enter or leaving it renames), "+ New Table" ("New loot
  table", selected, its name ready to type), Delete (asks); the selected table's lines (entry, weight, quantity as a
  number or dice, chance in %, remove), each edit saved when the field is left (a quantity that is not dice becomes
  "1", a weight below 0 becomes 0); "+ Add" an entry by name (linked to the item of that name when there is one; coins
  "3d6*10 gp" and "Spell Scroll (2nd Level)" are rolled as such); "Roll" N times.
- **Treasure**: the DMG tables (Individual or Hoard; the challenge rating band, kept when the kind changes; N creatures
  or hoards), coins (dice and coin, Enter rolls; "Enter a number or dice, e.g. 150, 2d6, 4d6*100."), a spell scroll
  (level, class list "Any class" or a class, N scrolls); "no treasure tables / no spells yet" messages.
- **Details** (right, top): the item selected in a list (rarity and attunement, category, source, value, weight,
  properties, description; Edit, Copy as homebrew, Delete ("Loot tables that contain it keep the line, as a name-only
  entry"); "ADD TO" a table, only from the Items list), the spell of a rolled scroll (level and school, scroll, classes,
  source, casting time, range, components, duration, description), a rolled coin ("1,250 gp (gold pieces) — worth
  1,250 gp."), or "X — not in the item list (no details)."
- **Rolled loot** (right, bottom): identical results merged (same coin; same spell on the same scroll; same item or name
  and value), coins on top in pp, gp, ep, sp, cp order; quantity, name, rarity, value; the total ("3 items · coins worth
  1,250 gp · known value 2,050 gp"); Clear; Copy (as text). The **roll log** (every die rolled) shows in Treasure mode
  with Clear.
- The item editor (a window): name, category (choices, "Wondrous Item" for a new item), rarity (the list, with an
  unusual imported one kept; "Uncommon" for a new item), source ("Homebrew" for a new item), value (gp) and weight (lb)
  (empty or a number ≥ 0, "12.5" or "12,5"), requires attunement and its restriction, properties, description. Save:
  magic unless Mundane; an empty category is "Other".

**Decided with the owner (2026-12-24)**
- **The rolled loot and the roll log stay while DM Tools is open** (a new feature: in 1.x a new visit from the main menu
  started empty), never saved to the database. They live in `LootSession` (one for the app), as plain records (the
  rolled result and its quantity, the log's lines), never as view models or items: the page builds its rows from them.
- **The DMG tables warn before a rename or a delete**: hoard treasure rolls find "DMG Magic Item Table A"... by name, and
  a deleted DMG table never comes back (the migration that adds them skips when one is there). The question says so;
  the user may go on (as 1.x allowed). The hoard roll looks for the DMG table first (`Source` "DMG"), so a table of the
  user's with the same name never takes its place.

**Decided (my choices, after the devil's-advocate review)**
- One page, the three modes as tabs in its header (as today's toggles), the details and the rolled loot on the right
  with a splitter between them.
- **Nothing old is written back**: the page reads the library, the tables, the spells and the treasure tables once each
  time it is shown (one snapshot given to every part), and the current table's lines again after any item change; the
  details find an item by its id in the library read last (a rolled item that was deleted shows as a name only, without
  Edit, Copy or Delete). A table line saves the line read from the database with only its changed field.
- The item editor is a page (leave guard); no print preview (items are not exported); only the fields the user changed
  are trimmed; value and weight are read with "." or "," as the decimal mark and nothing as a thousands mark ("12,5" and
  "12.5" are 12.5, in every language), shown with up to four decimals (a sling bullet's 0.075 lb stays 0.075); "magic"
  is computed again only when the rarity changes; "Unknown (Magic)" is among the rarities.
- Table lines are saved when a value is committed and differs (the view model decides, not a focus event): a weight that
  is not a whole number goes back to the one before, below 0 becomes 0; a quantity that is not dice becomes "1". A new
  line goes last (largest order + 1); a line added by name is linked to the first item with that name (ignoring case).
- One `TreasureRoller` per roll (it keeps a table's lines while it rolls), with the app's `IDiceRoller` (one random
  roller for the app; scripted dice in the tests, moved to the test kit).
- The parts never hold each other: the page gives them the snapshot, hears their selections (the last one chosen is shown
  in the details, the other lists' selections cleared), and does what needs several (add to a table, edit, copy, delete
  an item, which refresh the library and the current table).
- 1.x's details kept: the item rows (rarity in its colour, category, attunement, source; value on the right as
  "#,0.## gp"), the rarity colours (one theme style: Common #D8D0C4, Uncommon #6CC25A, Rare #5C9BE6, Very Rare #B07AE6,
  Legendary #F0A030, Artifact #E0604C, others faint; the rarity shown only for a magic item), the defaults (roll random
  3, table rolls 1, coins "3d6*10" gp, scroll 1st level, counts 1, clamped to 1–100 and the box shows the clamped
  number), Enter adds a line by name and rolls coins, opening the tables selects the first, "ADD TO" proposes the table
  shown or the first of the user's, "Create a loot table first", the "added to"/"saved" notices, a pause of 200 ms
  before the items are filtered, an empty name puts the table's name back, a new table's name is selected for typing,
  the table's source ("DMG table") and description under its name, the Copy text of the rolled loot as today. The
  "run the database tool" messages become "No items yet: the database has none." (the database ships with them).

**Presentation** (`Loot/`): `LootGeneratorViewModel` (the page), `LootLibrary` (the snapshot), `ItemFilters` and
`ItemListPanel`, `LootTablesPanel` with `TableLineRow`, `TreasurePanel`, `LootDetails`, `RolledLootPanel` (rows built
from `LootSession`), `LootSession`, `ItemEditorViewModel`; Domain `Loot/Rarities` (the list, in 1.x's order).

**App**: `LootGeneratorView` (and a view per part as the page grows), `ItemEditorView`, the rarity colour style.

**Tests**: as above, and: an item renamed or deleted while a table is shown (its lines show the new name or a name only,
and a weight edit after it keeps that), a rolled item deleted (no Edit), a DMG table renamed (the question; the hoard
still rolls on the DMG table), a user table named like a DMG table, value and weight in English and French, 0.075 lb,
a weight typed and Roll pressed at once (the roll uses it, headless).

**Delivered in four commits** (green at each, after the devil's-advocate review: the screen is about 1,300 lines of WPF):
items, details and rolled loot (with the session) → item editor → loot tables → treasure and the roll log → review fixes.

**5.3 delivered (2026-12-25)**, with these choices made on the way:
- Committed in three parts and the review fixes: items with the details, the rolled loot and the item editor (the item
  editor went with them: the details' buttons open it); the loot tables; the treasure and the roll log.
- Checked on this PC on the owner's data, looking only: the three tabs (5,664 items, the DMG tables and their lines,
  the treasure).
- Category and source in the item editor are suggestion boxes (they never put a stored text in another case).
- A table line's weight or quantity is committed by the view (Enter, or leaving the box) and the box then shows the
  value kept; the rows read the line again from the database before saving the one field changed.
- The dice symbol of 1.x's buttons is left out: the app's fonts do not draw it.
- Independent review: no critical issue. Fixed: a DMG rename asked about while another table was chosen renamed that
  table; the rolls used the tables read when the page was shown (a deleted DMG table was not reported missing); "ADD
  TO" could point at a deleted table; an invalid weight stayed shown; a saved item hidden by the filters left another
  item chosen; a rarity in another case was not among the choices; smaller ones.

#### Step 5.4 detailed design (2026-12-25, revised after the devil's-advocate review): Monster Manager, import and export, the action and trait libraries

The owner is away (2026-12-25 night: "try to finish all step 5"): the decisions below are my choices, for the owner's
review, written so each can be undone.

**Today's screens** (read in the WPF code):
- **Monster Manager**: filters (name, typed with a short pause; type, size, alignment and source chosen among the values
  found ("" for any; sizes in size order); subtype and alignment by part of the text; challenge rating, hit points and
  armor class each from–to), the count ("412 monsters"), Clear Filters; the rows (a box to tick, name, type, size, CR,
  HP, AC; ✎ edits, 📋 shows the stat block in a window; a double click edits), "select / deselect all visible";
  "+ New Monster", "↑ Export Selected" (a .dmtm file of the ticked monsters), "↓ Import" (a .dmtm file; the list is read
  again).
- **The monster editor's windows** that phase 4 left: the **action window** (the library of every monster's actions,
  filtered by monster, name and text; Apply copies the action chosen: its fields, its name and text with the other
  monster's name replaced by this one's, and, when an attack ability is chosen, its "DC n" and "+n to hit" recomputed
  with this monster's proficiency bonus and modifier; **Generate** writes the description from the fields: Multiattack,
  Frightful Presence, a breath weapon, or a weapon attack ("Melee Weapon Attack: +5 to hit, reach 5 ft., one target.
  Hit: 7 (1d8 + 3) slashing damage.")) and the **special abilities window** (the same library for traits, Apply with a
  casting ability; the attack bonus kept when the trait has an attack). The speed, sense, armor class, damage modifier
  and skill windows were replaced by the phase 4 editor's rows.

**Decided (my choices, for the owner's review)**
- The Monster Manager keeps the phase 4 page (`MonsterListViewModel`) and grows into 1.x's: the same filters (a
  challenge rating also typed as "1/4"), the ticks and "select all visible", export and import, New, Edit (✎, double
  click, Enter). **The stat block shows beside the list** for the monster chosen (the web view), instead of a window: the
  same stat block, one click less; a window over the page would have to be a second web view.
- The library pickers are **dialogs** (the form dialog of step 5.2a, larger): the editor stays as it is under them. Each
  action row gets "Library…" and "Generate"; each trait row "Library…". What Apply and Generate write is computed in Core
  (`Monsters/PartLibrary`, `Monsters/ActionDescription`), tested with 1.x's wording; the dialog only chooses.
- The library is read from the database when the dialog opens (`IMonsterRepository.GetActionLibrary()` and
  `GetTraitLibrary()`: every action or trait with its monster's name, by name), never kept.
- Import: a .dmtm file chosen in the system's open dialog (`IFilePickerService.OpenFileAsync`); a file that is not an
  archive, or with numbers too large, is refused with the archive's own message, nothing imported; the notice says how
  many monsters were imported; the list is read again and the first imported monster chosen. Export: the ticked monsters
  (or, with none ticked, "Tick the monsters to export first."), into one .dmtm file; the notice says how many.

**Core**: `Monsters/PartLibrary` (Apply an action or a trait: name replacement ignoring case, DC and to-hit recomputed
from a chosen ability; the attack bonus rules of 1.x), `Monsters/ActionDescription` (Generate, 1.x's texts, the average
damage rounded down), `LibraryEntry<T>` (a part and its monster's name).

**Persistence**: `GetActionLibrary()`, `GetTraitLibrary()` on the monster repository.

**Presentation**: `MonsterListViewModel` (filters as `MonsterFilters`, rows with ticks, stat block page of the chosen
monster, export, import), `Monsters/Editor/ActionLibraryForm` and `TraitLibraryForm` (filters, list, the ability chosen,
Apply), the editor's commands on its rows; `IFilePickerService.OpenFileAsync`; `FileKind.MonsterArchive` for both.

**App**: the Monster Manager view (filters, ticks, the stat block preview), the two library form views, the open dialog.

**Tests**: Core (Apply: names, DC, to-hit, attack bonus; Generate: each kind, average damage, a breath's saving throw),
filters (each, CR as a fraction, ranges, Clear), ticks and select all visible, export (none ticked, file written, the
archive reads back), import (monsters added, types added, a bad file refused with nothing saved), the library forms,
the editor's Apply and Generate, the WPF data code reads a monster whose action came from the library (already covered
by phase 2's stat block test), headless (the manager with its stat block, a library dialog opened from the editor).

**Order of work** (one commit each): Monster Manager (filters, ticks, stat block, export, import) → libraries and
Generate → review fixes.

**Revised after the devil's-advocate review** (these replace what they contradict above; my choices, for the owner's
review):
- **The manager loads the monsters once** (each time it is shown) and filters in memory; every text filter waits 150 ms
  as in 1.x. Challenge ratings read "1/4", "0.5" and "0,5" in every language; a range that is not a number is marked,
  not silently ignored. Rows show name, size and type, subtype, CR, HP, AC and source; "1 monster", "412 monsters".
- **Ticks are kept by monster** across filtering and coming back (a deleted monster's tick goes); "n ticked" shows even
  when the filters hide some; "select all visible" ticks or unticks the rows shown, as 1.x. Export takes every ticked
  monster, as 1.x, and says how many.
- **The stat block beside the list** is drawn once the choice pauses (arrow keys through the list do not render each
  one); the chosen monster stays chosen and in view when the page comes back. A stat block in its own window (to compare
  monsters, as 1.x allowed) is left for later.
- **Export**: the file is asked first, then the archive is built away from the screen's thread; one monster proposes its
  name, several "Monsters"; none written (deleted meanwhile) says so. **Import**: the file is read into memory, then
  imported; a file that is not a monster archive, unreadable, or with numbers too large is refused with nothing saved
  (the types the archive adds are saved after the monsters: a failure there leaves the monsters, which is harmless); the
  filters are cleared and the first imported monster chosen.
- **The library dialogs have their own size** (a form may ask for a resizable dialog of a given size; the list fills it
  and virtualizes); one library form for actions and traits (`PartLibraryForm`); rows "Monster — Action", by monster
  then name, the description searched after a pause; a double click applies; the text the part will get is shown before
  Apply. "+ From library" on the actions and traits adds a row filled from the library.
- **Apply (action)**: the recalculation ability starts on the row's own; when one is chosen, "DC n" and "+n to hit" are
  computed with it, the row takes it as its attack ability and its bonus is computed (no override); with none, the
  source's ability, override and bonus are copied as they were. **Apply (trait)**: the name is copied as it is; the
  ability list starts on "no recalculation"; the attack bonus is the computed one only when the source had one or its
  text has "+n to hit", else 0. Both use the monster's **effective proficiency bonus** (its own, else its challenge
  rating's; 1.x used the challenge rating's for traits), and the monster's name and scores as edited, saved or not. The
  source monster's name is replaced **as a whole word** (1.x also changed "Rat" inside "separate").
- **Generate** uses the row's attack ability and bonus (an override included); it asks before replacing a description
  that is not empty. Its text does not start with the action's name (the stat block prints the name before it: 1.x
  gave "Bite. Bite. ..."); "The Tarrasque" is not written "The The Tarrasque"; an action without dice says "3 (1d6)",
  not "0 (1d6)". The rest is 1.x's wording, pinned by tests.
- Order of work: manager filters and ticks → stat block and export/import → libraries and Generate → review fixes.

**5.4 delivered (2026-12-25)**, with these choices made on the way:
- Committed in two parts and the review fixes: the Monster Manager (filters, ticks, stat block, export, import); the
  libraries and Generate.
- Checked on this PC on the owner's data, looking only: the manager (1,911 monsters and the stat block beside them),
  and the actions library opened from a new monster and cancelled (5,656 actions).
- One library dialog serves actions and traits; it opens at 980×680 (never larger than the screen) and can be resized.
  "Library…" replaces a row, "+ From library" adds one; the ability list says "Keep its numbers" for no recalculation.
- Found on the way and fixed: an action whose attack bonus was typed in lost it when the monster was opened (the
  editor set the bonus, then turned "typed" on, which copies the ability's bonus).
- Independent review fixed: Export ticked read the database on another thread while the page could read it too (the
  database takes one reader at a time) and asked for the file first, so a failure left an empty file; the archive is now
  made first, on the page's thread, then the file is asked for. A source monster's name ending in punctuation ("Giant
  Rat (Diseased)") was not replaced, and a "$" in the new name was misread. The Size filter was lost when the page came
  back. Smaller: "Nothing was imported" written twice; the stat block drawn again on each filtering of the same monster;
  Generate with absurd dice; a double click on a tick box or the scroll bar opened a monster or applied a part.

#### Step 5.5 detailed design (2026-12-25, revised after the devil's-advocate review): PC Manager and PC editor, Encounter Builder, Load Encounter

The owner is away (2026-12-25 night: "try to finish all step 5"): the decisions below are my choices, for the owner's
review, written so each can be undone.

**Today's screens** (read in the WPF code):
- **PC Manager**: a filter sidebar (name by part of the text; level, armor class, initiative, passive perception and
  max HP each from–to, applied as typed; Clear Filters), the player characters as cards (name; level, AC, initiative,
  passive perception, max HP), "New PC", "Edit Selected", a double click edits. A filter that is not a number is
  silently ignored.
- **PC edition window** (modal): name (required), level (1–20), armor class, initiative bonus, passive perception, max HP
  (0 or more); every number checked on Save with a message; Delete (asks first) for a saved one; Cancel.
- **Encounter Builder**: the monsters (search by name, challenge rating from–to, type among the monster types), the
  monster chosen, a quantity and "Add" (a monster already in the encounter gets the quantity added); the current
  encounter (name, its lines "Goblin ×3" with ×, Clear, Save, "▶ Run Encounter"); the saved encounters (Load, Delete
  with a question). Save needs a name and a monster; it replaces the encounter loaded, or makes a new one after Clear.
  Run hands the lines to the Initiative Manager. Loading another encounter drops unsaved changes without asking.
- **Load Encounter window** (opened from the Initiative Manager): the saved encounters, a search box, Load (or a double
  click), Cancel.

**Decided (my choices, for the owner's review)**
- **PC Manager** is a page as 1.x: filters on the left, the cards, New, Edit (also a double click and Enter). The
  filters apply at once (there are a few characters, not thousands); a range that is not a number is pointed out, as
  in the Monster Manager. The ranges are written once for both managers (`Filtering/TypedRange`: whole numbers and
  challenge ratings, the problem text).
- **The PC editor is a page** (as the monster, feat and race editors), not a window: the same Save, Delete (asks
  first), unsaved changes guard when leaving, "Aria saved." notice, problems listed under the title (a name is
  required). The numbers are number boxes with 1.x's limits and the WPF app's 16-bit ones: level 1–20, armor class
  0–99, initiative bonus −20 to +40, passive perception 0–99, max HP 0–9,999; so no message is needed for them.
- **Encounter Builder** is a page in three columns as 1.x. The monster filters are the Monster Manager's
  (`MonsterFilters`, its name, type and challenge rating shown); the list shows name, type, CR and source. Add puts the
  monster chosen with the quantity (1–99) into the encounter, merging with its line; a double click or Enter on a
  monster adds one. A line's quantity can be changed in place (1–99) or the line removed. The saved encounters list
  loads with Load or a double click; Delete asks first.
- **The current encounter is an editor**: leaving the page, loading another encounter or Clear with unsaved changes
  asks (save, discard, stay), as every editor; 1.x dropped them silently. Save keeps 1.x's rule (it replaces the
  encounter loaded; after Clear it makes a new one) and its two messages ("Please enter an encounter name.", "Add at
  least one monster to the encounter."), shown as the page's problems instead of message boxes. "Saved encounters"
  shows the new name at once.
- **A monster deleted since the encounter was saved** keeps its line, marked "(deleted)", from the name kept with it;
  Run leaves it out and says so.
- **Run Encounter** comes with the Initiative Manager (step 5.6): it hands the lines to it (`PendingEncounter`, a
  singleton holding monster ids and quantities, read once by the Initiative Manager).
- **Load Encounter** is a form dialog (`LoadEncounterForm`: search, list, double click loads), made now and used by the
  Initiative Manager in 5.6.
- Lines are kept in the order they were added while editing; a loaded encounter's lines come by monster name (the
  database does not keep their order, and 1.x showed them as found).

**Core**: none needed (an encounter is a name and lines; the filters are the manager's).

**Presentation**: `Filtering/TypedRange`; `Characters/PcFilters`, `PcListViewModel`, `PcCard`, `PcEditorViewModel`;
`Encounters/EncounterBuilderViewModel`, `EncounterLine`, `PendingEncounter`, `LoadEncounterForm`.

**App**: PC Manager and PC editor views, Encounter Builder view, Load Encounter form view; the main menu enables PC
Manager and Encounter Builder.

**Tests**: the ranges (whole, CR, problem text), PC filters (each, Clear, a bad range), the PC list (New, Edit, the list
read again on coming back), the PC editor (fields, name required, limits, Save, Delete asks, unsaved changes), the
encounter builder (filters, Add and merge, quantity, remove, Save rules and messages, Save replaces / Clear makes new,
Load and Delete, unsaved changes asked on Load / Clear / leaving, a deleted monster's line), Load Encounter form
(search, choose), the WPF app reads a PC and an encounter saved by the new code, headless (PC Manager → editor → save;
the builder adds a monster and saves).

**Order of work** (one commit each): PC Manager and editor → Encounter Builder and Load Encounter → review fixes.

**Revised after the devil's-advocate review** (these replace what they contradict above; my choices, for the owner's
review):
- **The PC editor is a form dialog** (`PcEditorForm`), not a page: 1.x opens the same window from the Initiative
  Manager, and a DM fixing an armor class mid-fight should not leave the fight. Save is the accepting button (disabled
  while the name is empty, the problem shown in the form), Cancel drops the changes; no unsaved-changes question. Delete
  moves to the PC Manager (a button and the Delete key, asking first), as on the Feats page. Step 5.6 opens the same form.
- **Numbers**: the boxes take what 1.x took (level 1–20, armor class, initiative and passive perception any 16-bit
  number, max HP 0–32,767), so a stored number is never changed by opening a character; the repository refuses a
  number that does not fit 16 bits (the WPF app could not read the characters any more). A new character has 1.x's
  numbers (level 1, armor class 10, initiative +0, max HP 10, passive perception 10), an empty name, and opens the
  dialog with the name to type.
- **Filters**: the ranges' reading and message are written once (`Filtering/TypedRange`), used by both managers (the
  Monster Manager's own copies go). PC filters apply at once (a few characters); monster filters keep their pause
  (nearly 2,000 monsters).
- **The current encounter is a scratch pad kept while DM Tools is open** (`EncounterSession`, as the rolled loot):
  leaving the page never asks and never loses it. Loading another encounter, or Clear, asks only when the current one
  has changes not saved ("Drop the changes to Ambush?"). Run will never ask and runs what is shown, saved or not, as 1.x.
- **Core `Encounters/EncounterDraft`**: the lines (monster, name, quantity), Add (merging with the monster's line),
  quantity, remove, whether it differs from what was loaded or saved, and the entries to save. Quantities are 1–999
  (1.x had no limit; a merge stops at 999 and says so; a stored quantity above 999 shows, and is saved, as 999).
- **Lines keep their order**: entries get a `SortOrder` (an extra field the WPF app ignores; one it saves again comes
  back by name). Old entries come by name.
- **A line shows the monster's current name** (a renamed monster shows its new name, and the encounter does not count
  as changed); a monster deleted since keeps its line, marked "(deleted)" with the name kept ("Unknown monster" when
  none was kept); it is saved as it is, and Run (5.6) leaves it out and says so.
- **Save / Save as new**: Save replaces the encounter loaded (a new one after Clear); "Save as new" keeps the loaded
  one and makes another. Another encounter with the same name is pointed out, not refused. Deleting the encounter loaded
  clears the current one, as 1.x.
- Add, a double click and Enter on a monster all add the quantity typed, which goes back to 1 after.
- **No `PendingEncounter`**: 5.6's Initiative Manager takes the encounter when Run opens it (the navigation's prepare
  step, as editors are opened). **Load Encounter moves to 5.6**; the saved-encounters list (search by name, by name) is
  written once (`SavedEncounterList`) and the 5.6 dialog uses it.
- Left for later: summaries of each saved encounter, relinking a deleted monster's line to a monster of the same name.

**Tests (added)**: the repository refuses a character number that does not fit; a character opens unchanged; a new one
has 1.x's numbers; entries without `SortOrder` come by name; the WPF app reads an encounter with `SortOrder` and a
deleted monster's line; Save twice after Clear makes one encounter; Save as new keeps the loaded one; a renamed
monster's line shows the new name without changes; a merge stops at 999; Add
resets the quantity; the session keeps the encounter across leaving the page.

**5.5 delivered (2026-12-25)**, with these choices made on the way:
- Committed in two parts and the review fixes: the PC Manager and the character dialog; the Encounter Builder.
- Checked on this PC on the owner's data, looking only: the PC Manager (no character yet) and the Encounter Builder
  (the monsters, no saved encounter yet).
- Load Encounter, as revised, comes with the Initiative Manager (5.6); the saved-encounters list it uses was written
  here (`SavedEncounterList`, with its search).
- Independent review: no critical issue. Fixed: a stored quantity above 999 was not kept at 999 when loaded (the number
  box could then mark a loaded encounter changed); the encounter counted as saved before the database write succeeded;
  "Unknown monster" was written into a line whose name had not been kept (it is now only shown); the lines were sorted
  again with another order than the database's (French names); the same-name warning stayed after the other encounter
  was deleted.

#### Step 5.6 detailed design (2026-12-25, revised after the devil's-advocate review): Initiative Manager

The owner is away (2026-12-25 night: "try to finish all step 5"): the decisions below are my choices, for the owner's
review, written so each can be undone.

**Today's screen** (read in the WPF code, `InitiativeManagerPage`, `ConditionsWindow`):
- A sidebar with two modes. **Monsters**: search, CR from–to, type; the monster chosen with its HP and AC (changeable),
  a name override, quantity, wave and wave colour (five colours); "Add to Combat" (each creature rolls d20 + its
  Dexterity modifier; named "3 - Goblin", or "Name 3" with an override and several); "Load Encounter" (a saved
  encounter added the same way). **Players**: search, each character with an initiative box, a d20 + bonus roll, edit
  (the PC window), add to combat; "New Player".
- The fight: Prev / Next (also the Left / Right arrow keys), reroll monsters, players or all, Reset (no question). Each
  row: the turn marker, the wave colour and number, the initiative (typed, − / +, reroll), the name (typed), "PC" for a
  character, the stat block button, remove; HP bar, HP / max, AC, an amount with DMG and HEAL (damage stops at 0, a
  monster at 0 is removed; healing stops at the max), the conditions shown (a click removes one), exhaustion, and
  "Conditions" (a window: the 14 conditions as toggles, those the monster is immune to marked and asked about, exhaustion
  0–6).
- The stat block of the monster whose turn it is (or asked for) beside the fight, its scroll kept per monster.
- The fight is saved when the page is left and read back when it opens; a pending encounter (Run Encounter) is added
  to it. Ties keep their order of arrival (a tie breaker); a reroll numbers the ties again.

**Decided (my choices, for the owner's review)**
- **Core `Combat/InitiativeTracker`** holds the rules, tested from 1.x's: the order (initiative, then tie breaker),
  adding monsters (names, d20 + Dexterity modifier **rounded down**, as the rules say; 1.x rounded toward zero, so a
  Dexterity of 9 gave +0), adding a character, the turn moving (around the end), rerolls, damage and healing, the
  removal of a monster at 0 HP (the turn passes on when it was its turn), conditions and exhaustion. Numbers stay within
  the WPF app's 16 bits. The dice are `IDiceRoller` (scripted in tests).
- **The page** keeps 1.x's three parts: the sidebar (monsters / players), the fight, the stat block (the web view,
  hidden for a character). The monster filters are the Monster Manager's; the stat block is the manager's renderer.
- **The fight is saved after each change** (not only on leaving): a crash or a closed laptop mid-session loses
  nothing. The WPF app reads it (phase 2's test).
- **Reset asks first** ("End the fight? Every combatant is removed."): one click lost a whole fight in 1.x.
- **Run Encounter** (the Encounter Builder's button, now) opens the Initiative Manager with the encounter added to the
  fight in progress, as 1.x; **Load Encounter** is a form dialog (the saved-encounters list of 5.5 with its search, a
  double click loads). A monster deleted since is left out and named in a notice.
- **Players**: the character dialog of 5.5 for New and Edit; a character's initiative typed or rolled, then "+" adds it
  (with its max HP and AC; its initiative bonus is used for rerolls).
- **Conditions**: a form dialog with the 14 toggles and exhaustion; an immune condition is marked, and turning it on
  asks first.
- The arrow keys move the turn only when no box has the keyboard (typing a number must not move the turn).

**Core**: `Combat/InitiativeTracker`, `Combat/Conditions` (the 14 names and their flags).

**Presentation**: `Combat/InitiativeManagerViewModel`, `CombatantRow`, `ConditionsForm`, `Encounters/LoadEncounterForm`;
the builder's `RunCommand`.

**App**: the Initiative Manager view, the conditions and Load Encounter form views; the main menu enables it.

**Tests**: the tracker (order, ties, names, Dexterity rounding, turns, rerolls, damage, healing, removal, conditions,
exhaustion, 16-bit limits), the page (add monsters and characters, Load Encounter and Run with a deleted monster, saved
after each change and read back, Reset asks, the stat block of the turn, conditions with an immunity), headless (the
page with a fight; the arrow keys move the turn but not while typing).

**Order of work** (one commit each): tracker and page → players, encounters and conditions → review fixes.

**Revised after the devil's-advocate review** (these replace what they contradict above; my choices, for the owner's
review):
- **Undo** (a button and Ctrl+Z): the last 30 changes of the fight can be taken back, turn included. With it, 1.x's
  one-click actions stay as they were (a monster at 0 HP is removed, with a notice that says Undo brings it back; rerolls
  ask nothing); only Reset asks.
- **Saving**: after each command, from one place; a typed initiative or name is committed on Enter or when its box is
  left (never per keystroke). A save that fails keeps the fight in memory, says so once, and is tried again at the next
  change. The repository keeps the four numbers the WPF app holds in 16 bits (HP, max HP, AC, Dexterity modifier)
  within them; a fight read back has at most one turn.
- **Initiative**: an unchanged value changes nothing (no move within a tie); − / + and a typed value take effect at
  once, as 1.x (Undo covers a slip). A reroll keeps the turn on the same combatant, as 1.x.
- **Encounters arriving** (Run Encounter, Load Encounter): added to the fight as 1.x; when it already has monsters they
  come as the next wave, in that wave's colour, and a notice says they were added to the fight in progress. The wave box
  starts at the fight's highest wave (1 when empty) and goes back to 1 on Reset. The prepared encounter is added once
  (before the fight is read; reading it again does not add it again).
- **Numbers of creatures** never repeat: a new one takes the highest number in use + 1 ("3 - Goblin" removed, the next
  is still 4).
- **Characters**: a character edited in the dialog is updated in the fight (name, AC, max HP, HP kept within it,
  initiative bonus); characters already in the fight are marked and their "+" disabled; a double click edits one.
- **Keyboard**: the Left / Right arrows move the turn unless the focus is in a box, a list or a choice; Enter in the
  amount box applies damage; the amount box starts empty; the current row is brought into view.
- **The stat block column** keeps its width: a character's turn shows "Aria — player character" in place of the web view;
  the same monster again is not drawn again; another monster opens at its top.
- **Conditions**: a form dialog (Apply / Cancel); an immune condition (or exhaustion, when the immunities name it) is
  marked and pointed out in the dialog, without a second window; a click on a condition shown on a row removes it.
- **One monster picker** (`MonsterPicker`: the filters, the list, the monster chosen) for the Encounter Builder and the
  Initiative Manager.
- **Dexterity**: the modifier is `AbilityModifier.For` (rounded down, as the stat block shows it); entries saved by 1.x
  keep the modifier they had. Ties go by order of arrival; the bonus is only used to roll.
- Left for later: the collapsible sidebar and compact layout of 1.x, a scroll position kept per monster.

**5.6 delivered (2026-12-25)**, with these choices made on the way:
- Committed in one part (tracker, page, players, encounters and conditions together: they share the page's one change
  path) and the review fixes.
- Checked on this PC on the owner's data, looking only: the Initiative Manager opens on the saved fight (empty), the
  monsters and the stat block column.
- The PC dialog, Load Encounter and the conditions are form dialogs; the Encounter Builder and the Initiative Manager
  share one monster picker; the main menu's "not in the new app yet" state is gone, every screen being here.
- Undo keeps the last 30 changes (one that changes nothing is not counted, nor saved).
- Independent review fixed: a box committed when left rebuilt every row, so the click that left it (✕, DMG) was lost;
  the rows are now kept in place, and a box left by a mouse press is committed after the release (the row no longer
  moves under the pointer). The arrows and Ctrl+Z did nothing when the page opened or after a row's button (they now
  work from the whole window). Enter in a player's initiative opened the character dialog. Opening the page read the
  fight again, losing a Run Encounter whose save had failed and always its Undo. Every change scrolled back to the turn.
  Smaller: the stat block asked for snapped back at the next change, and stayed after the fight ended or for a deleted
  monster; a huge heal stopped the saves; the wave colour did not follow the wave; turn moves on an empty fight used the
  undo.

**Step 5 is complete (2026-12-25)**: every screen of DM Tools 1.x is in the new app. The owner reviews and pushes.

### Phase 6: macOS and Linux packages

1. Velopack: macOS `.pkg` for arm64 and x64, **built on the macOS CI runner**; Linux AppImage x64.
2. macOS bundle paths: the shipped database and HTML assets are found from the bundle (`Contents/MacOS`).
3. Prerequisite handling as in section 8; install guides for macOS and Linux written from a real test.
4. Release workflow publishes the three systems.

#### Phase 6 detailed design (2026-12-25, revised after the devil's-advocate review)

**Decided with the owner (2026-12-25)**
- **Windows switches to the new app now**: the Windows installer packages the Avalonia app; all three systems ship the
  same app from the next release. Phase 7 then only deletes the WPF code.
- **macOS is tested by a friend**: nobody here has a Mac; the macOS guide is written from Velopack's and Apple's
  documented dialogs, marked "to confirm", and finished from the friend's try of the first draft release.

**Facts checked** (Velopack 1.2.161 documentation and `vpk` help): macOS gives a `.pkg` (the user picks `/Applications`
or `~/Applications`; it starts the app after) and a portable `.zip`; the bundle needs an `.icns` icon; macOS packages
can only be made on a Mac. Linux gives one `.AppImage` (a PNG icon; any system can make it, `vpk [linux] pack`). Every
system and processor needs its own channel (the default is the system's name, so two macOS builds would overwrite each
other's release list). The documentation does not say what `vpk` does without an Apple identity; Apple Silicon refuses
to run code without any signature. On this PC: WSL2 Ubuntu with WSLg and WebKitGTK (no .NET, no libfuse2), no DM Tools
installed (`%LocalAppData%\DMToolsApp` absent).

**The app** (`src/DMTools.App`):
- `Program.Main` calls `VelopackApp.Build().Run()` first (its install, update and uninstall hooks exit before Avalonia
  starts); no hooks of our own: the data stays outside the install folder on every system.
- Its program is named `DMTools` (`DMTools.exe` on Windows, as the WPF app's): the Windows update replaces the WPF copy
  under the same name, so the shortcuts stay right. `App.axaml` names the app "DM Tools" (the macOS menu bar).
- The project's comment about a separate preview data folder is out of date (step 5.1 chose the user's folder): fixed.

**One pack script** (`build/Pack.ps1 -Runtime win-x64|osx-arm64|osx-x64|linux-x64 [-Version x.y.z]`, PowerShell 7 on
the three systems; it replaces `Pack-Windows.ps1`): the same version rules and `vpk` pin as phase 3; publishes the
Avalonia app self-contained for the runtime; checks the published database is not a Git LFS pointer; packs into
`artifacts/installer/<runtime>`:
- `win-x64`: as phase 3 (packId `DMToolsApp`, channel `win`, `--framework webview2`, `DMTools.exe`, the `.ico`).
- `osx-arm64`, `osx-x64` (on a Mac only): channels `osx-arm64` / `osx-x64`; the `.icns` made from the PNG with `sips`
  and `iconutil`; bundle id `app.dmtools.DMToolsApp` (frozen once released); every program file **ad-hoc signed**
  (`codesign --sign -`) before packing, so Apple Silicon runs it after "Open Anyway"; the `.pkg` only (no portable zip).
- `linux-x64`: channel `linux-x64`; the PNG icon; category `Game` (a tabletop tool); the `.AppImage`.
- Frozen from now on, like the Windows ones: these channels, the bundle id, the packId.
- Icons: `build/icons/DMTools.png` (512 px) made once from the only icon there is (32 px, upscaled: the owner is asked
  for a larger image).

**CI**:
- `build.yml`: on `main` and pull requests, each system packs (Windows `win-x64`; macOS `osx-arm64` and `osx-x64`;
  Linux `linux-x64`), so a broken package shows before a release; not uploaded.
- `release.yml`: on a `v*` tag, three jobs build, test and pack on their system and upload their files as artifacts;
  a last job creates the draft release with every file and the guides (one place makes the release).

**Prerequisites (section 8)**:
- WebKitGTK on Linux: the phase 4 check and command stay (the preview says what to install).
- **PDF without a browser** (macOS and Linux, section 8, agreed): when no Chromium browser is found, the export asks
  "No browser that can print PDF was found (Chrome, Edge, Chromium or Brave). Download Google's printing engine
  (chrome-headless-shell, about 100 MB, once)?"; it is downloaded from Chrome for Testing (the stable version, for the
  system and processor) into the user's folder (`PdfEngine`), unpacked, made executable, and found by the locator after
  the installed browsers. The Configuration's system check shows it. Not on Windows (Edge is always there).
- macOS first opening: Privacy & Security → "Open Anyway" for the `.pkg`; the app installed by it is not quarantined.
- Linux: `chmod +x` (or the file's properties); without FUSE 2 the AppImage runs with `--appimage-extract-and-run`
  (the guide gives both, and the command to install `libfuse2`).

**Guides**: `build/INSTALL-macOS.md`, `INSTALL-Linux.md` and their French versions (as the Windows ones): install, first
opening, the web view and PDF engine, update (a newer `.pkg` / AppImage), uninstall (the data is kept: where it is), the
log. The Windows guides stay, checked against the new app.

**Verified on this PC**: the Windows switch (a WPF installer `1.2.0-test.1` built before the script changes, installed;
the Avalonia `1.2.0-test.2` installed over it: same shortcuts, the app opens the user's database, looking only;
uninstall keeps the data); the Linux AppImage packed here and run in WSL (looking only, in WSL's own home); the PDF
engine download tested with a fake server. macOS: built by CI only; the friend's try finishes the guide.

**Tests**: the pack script's version and runtime rules (a dry run), the Chrome for Testing reading (which file for which
system), the download (a fake server: progress, a refused or broken download, unpacking, the executable bit), the
locator finding the downloaded engine, the export's question (yes, no), the system check.

**Order of work** (one commit each): the app and the pack script (Windows switched, verified) → Linux and macOS
packing and CI → the PDF engine download → guides → review fixes.
**Revised after the devil's-advocate review** (these replace what they contradict above):
- **PDF without a browser** (owner's decision, 2026-12-25): no download. The export and the System check say that no
  browser that prints PDF was found and offer a button that opens Chrome's download page (section 8 changed). The
  download may come later if friends need it.
- **One DM Tools at a time**: the check for a running WPF app (which takes no lock) now looks only on Windows, and only
  at a `DMTools` program run from another file than this one: two launches of the new app, or Velopack's own run of it,
  no longer look like the old app; the lock file decides between them.
- **The rename leaves nothing behind**: `RootNamespace` stays `DMTools.App`; the book font's address names the new
  assembly (a test checks the font is Gelasio); the CI smoke run, `app.manifest` and the stale comments follow; the app
  is no longer called a "preview" (the main menu's version, the log's start line).
- **An older app never opens a newer database**: the initializer refuses a database that has migrations it does not
  know (a newer DM Tools updated it), with a message naming what to install, the database left as it is. On Linux and
  macOS nothing stops a friend from running an old copy.
- **macOS**: the bundle id is `io.github.max92105.dmtools` (frozen once released), the app "DM Tools.app"; the app gets its own macOS menu
  ("About DM Tools", Quit) instead of Avalonia's. CI expands the `.pkg`, prints the generated `Info.plist`, checks the
  main program's signature, and runs the app from the bundle (`--smoke`) on the Apple Silicon runner; the guide gives a
  last-resort Terminal line (`xattr`) for "damaged". The minimum macOS is 15, the oldest .NET 10 supports (its support list,
  September 2026; D7 said 12).
- **Friendly file names**: the release job renames the files friends pick (`DM-Tools-Windows-Setup.exe`,
  `DM-Tools-Mac-Apple-chip.pkg`, `DM-Tools-Mac-Intel.pkg`, `DM-Tools-Linux.AppImage`); Velopack's package and release
  lists keep their names (later automatic updates read them). The guide says how to find a Mac's chip.
- **CI cost** (a private repository: macOS minutes count ten times): one macOS job packs both processors in turn; in
  `build.yml` packaging runs on `main` only when packaging files change (`build/`, the app project, the props files,
  the workflows) or by hand; the release checks the expected file list before creating the draft.
- **Linux guide**: one place for the AppImage (`~/Applications`, the old file replaced), how to make it executable in
  the file manager, the FUSE 2 package by family (`libfuse2t64` on Ubuntu 24.04 and later, `libfuse2` on Debian and older
  Ubuntu, `fuse-libs` on Fedora, `fuse2` on Arch, `libfuse2` on openSUSE) or `--appimage-extract-and-run`, and blank
  previews with some graphics drivers (`WEBKIT_DISABLE_DMABUF_RENDERER=1`).
- **Guides**: "Quit DM Tools before installing a new version" first; the data folder reached from Configuration →
  System check rather than typed paths; what to delete for a full removal; for the Mac friend, a numbered checklist
  (chip, Open Anyway, preview, PDF with and without Chrome, menu, update, uninstall, the System check report and log).
- **Verified on this PC** (added): two launches of the new app at once; the book font. The Linux AppImage packed by CI is
  run once the owner has pushed.
- Left for later: a larger icon (the owner is asked; the placeholder is accepted knowingly until then).

**Delivered (2026-12-25)**, with these choices made on the way:
- Committed in two parts and the review fixes: the app, the pack script and the CI; the guides.
- Checked on this PC: a WPF installer (`1.2.0-test.1`, built before the change) updated by the new app's (`test.2`):
  same `DMTools.exe`, the desktop and Start menu shortcuts unchanged, the user's database opened (looking only; the new
  app wrote its newest-migration mark, a one-time addition the WPF app ignores); two launches at once gave one main
  window and "Another DM Tools is already open"; uninstall removed the install folder, shortcuts and Apps entry and
  kept the data. The Linux AppImage packed here ran in WSL Ubuntu (WSLg, no FUSE: `--appimage-extract-and-run`) and its
  smoke run showed the stat block through WebKitGTK. The Windows installer is about 66 MB (the WPF one was 89 MB), the
  AppImage 57 MB.
- The macOS packages are made and checked by CI only (nobody here has a Mac): `build/Test-MacPackage.ps1` expands the
  `.pkg`, prints the `Info.plist`, verifies the bundle's signature (`--deep --strict`) and starts the Apple Silicon app
  from it. The first CI run and the friend's try confirm them; the guide says "to confirm".
- The macOS minimum is 15 (.NET 10's support list); D7 and the guides corrected.
- The icon of macOS and Linux is the 32 px one upscaled (the owner is asked for a larger image).
- The WPF app still opens a database a newer app marked (it only warns): only the owner's PC has it, and phase 7
  deletes it.
- Independent review fixed: the AppImage needs `mksquashfs` on Linux (`squashfs-tools` installed in CI; Windows uses
  the copy in vpk); the Gatekeeper assessment's exit code would have failed both macOS jobs; the bundle itself was never
  signed (Velopack signs nothing without an identity) and was named after the packId: the script now builds the bundle,
  names it "DM Tools.app", ad-hoc signs it whole and packs it; the bundle id is the revised one
  (`io.github.max92105.dmtools`); another Windows session's DM Tools no longer blocks this one; the Debian 13 FUSE
  package; the release dry run renamed files. Found on the way: the scripts' tool output went into their functions'
  return values (a macOS icon path would have been an array).




### Phase 7: remove the WPF app and finish

Delete `legacy/DMTools.Wpf` and the obsolete adapters; final clean-up pass; README for developers (build, database,
migrations, release).

#### Phase 7 detailed design (2026-12-25, revised after the devil's-advocate review)

**Decided with the owner (2026-12-25)**: the 5eTools importer (`DMTools.Migrations.FiveETools`, about 4,200 lines,
the last code exempt from the standards) is brought to the standards in this phase.

**Facts**: the WPF app is in `legacy/DMTools.Wpf`; its data code (`legacy/Controllers`, `legacy/Data`) is used only by
the persistence tests: a DM Tools 1.x user database written by 1.x's own code (`DmTools1UserDatabase`), the WPF app
reading what the new code writes (`WpfReadsNewDocumentsTests`), and 1.x reading the new archives
(`DmTools1ReadsArchivesTests`). Phase 6 replaced the WPF app in the installer; installed WPF copies are updated to the
new app; DM Tools 1.1 is only on the owner's PC, whose database was copied long ago.

**Removed**:
- `legacy/` entirely (the WPF app and its data code), its solution folder, `DMTools.CrossPlatform.slnf` (the whole
  solution now builds on the three systems), the `IsLegacyCode` exemptions, the `legacy` exclusion of the format check.
- The tests of the WPF app reading the new documents and of 1.x reading the new archives: nobody runs either any more.
  The archives stay in 1.x's format (friends' old `.dmtm` files keep importing; recorded 1.x archives stay tested).
- **The 1.x user database fixture becomes a file**: generated once by the 1.x data code before it is deleted, committed
  under `tests/DMTools.TestKit/Databases/` (Git LFS, like the shipped database), copied by each test; its names and ids
  stay constants. What it proves stays: a user database of 1.x reads, round-trips, and is upgraded without losing edits.

**Obsolete adapters**:
- The search for a running WPF app (`SingleInstanceLock.IsOlderWindowsAppRunning`): the lock file alone decides.
- The first copy of DM Tools 1.1's database (`C:\Program Files\DMTools`, `DatabaseLocation.FirstCopySourcePath` and
  `DatabaseCreation.CopiedFromEarlierDatabase`): never used by anyone but the owner, whose database exists.
- The 16-bit guards that existed only for the WPF app: player characters and the fight (their repositories, the
  `EnsureFits` overloads, the tests). The monster guard stays: monster archives are 1.x's format, 16-bit numbers. The
  boxes and the initiative tracker keep their limits (they are sensible numbers, and nothing gains from more).
- Comments that justify something by the WPF app sharing the database are rewritten or removed; "as 1.x" notes that
  explain where a behaviour comes from stay.

**The 5eTools importer to the standards**: analyzers, nullable, format and documentation on, as every project;
methods made small, repeated patterns written once, names that say what they do; behaviour unchanged. **Proof**: the
shipped database is rebuilt from nothing (`DMTools.DatabaseBuilder build`) before and after, and every collection's
documents compared (the ids made by the import are new at each build: they are compared through the documents that
reference them).

**README for developers** (the repository's `README.md`): build and test, run the app, the database (the builder's
commands, migrations, the shipped database in Git LFS), the installers and releases, the code standards and where the
plan is; the structure table without `legacy`.

**Order of work** (one commit each): the 1.x fixture as a file and the WPF removal → the obsolete adapters → the 5eTools
importer → the README → review fixes.

**Revised after the devil's-advocate review** (these replace what they contradict above; my choices, for the owner's
review):
- **The 1.x fixture is what the WPF app's data code writes** (friends' phase 3 installs), not 1.1: recorded once, before
  that code is deleted, as the documents it added or changed and the ids it removed compared with the shipped database
  (`tests/DMTools.TestKit/Databases/DmTools1UserDocuments.json`, LiteDB's JSON: each value keeps its type; about 29 KB,
  no Git LFS), applied to a copy of the shipped database. The recording covers every way the WPF app wrote documents
  (the monster editor and its windows, the skill window, a copy, characters, encounters, a fight, feats, races, classes,
  house rules, types renamed, items renamed and deleted, loot tables); the database it rebuilds was compared by content
  with one written by that code (identical). A real upgrade test is added: the shipped migrations forgotten, applied
  again, every document the user wrote is unchanged (deletions included).
- **The archive format stays 1.x's and is pinned**: friends who have not updated yet still import with 1.x. A reference
  stat block with every kind of part (fixed ids) was exported and imported by 1.x's own code (every part read back);
  its archive entries are approved files, and the writer must keep writing exactly them. `LegacyTypeNameBinder` and the
  1.x fields the mapping ignores stay for good (a direct test of the binder is added).
- **The 16-bit limits**: one named constant for the whole numbers DM Tools keeps (a Domain constant, used by the boxes,
  the character dialog and the initiative tracker), with its real reason (every 1.x number fits, damage and healing cannot
  overflow, a number opened is never changed); the guard that refuses numbers stays only for monsters, for the archive
  format (renamed for it). The character and fight guards, their fakes' copies and tests go.
- **The importer is proven unchanged step by step**: the shipped database itself is never rebuilt (every user database
  is a copy of its ids); the proof builds into scratch files. Two builds of today's code under the same culture have
  identical content (22 seconds each; the "before" kept outside the scratchpad). The comparer replaces each id by the
  content of the document it names (a wrong reference changes the result), compares every collection as a multiset,
  and also the indexes, the migration records (not their dates) and the import log (not its time); it is committed as a
  database builder command (`compare`). Small characterisation tests on real 5e.tools entries are approved from today's
  code first and stay in CI. The analyzer and nullable fixes come first (one commit, compared), then the structure, file
  by file (each compared). Any difference is reverted, not accepted. The build-only migration versions and descriptions
  are pinned by a test; Newtonsoft stays.
- **Order of work, green at every commit**: (1a) the fixture recorded and the reference archive certified, with the
  legacy code still there (the writer stays in history); (1b) `legacy/`, its exemptions, the format exclusion, the `.slnf`
  and its CI uses, the WPF-only packages deleted; (2) the obsolete adapters, the limits and the dead code (the WPF
  process search and `IsSameProgram`, the 1.1 copy and its parameter and docs, stale "Windows app" comments, a find-references
  pass over `src`); (3) the importer, then the `IsLegacyCode` mechanism itself; (4) the README, `.gitignore`,
  `.gitattributes`, the plan's stale sections and change log; (5) review fixes.
- **The README covers** prerequisites (Git LFS, PowerShell 7 on macOS and Linux, the Linux libraries, a Chromium browser
  for the PDF tests), build, test and the approved files, running the app, the database (the builder's commands, never
  `build` over the shipped database, new 5e.tools data as a new build-only migration), the installers and releases (and
  the macOS minutes), the logs, and what must never change (packId, channels, bundle id, program name, data folder, lock
  file, migration versions, the archive format and its 16-bit numbers, the binder).
- **Owner's data and local folders**: nothing deletes user data; the owner is told about `%LocalAppData%\DMTools\Preview`
  and DM Tools 1.1's database (no longer read).

**Delivered (2026-12-25)**, with these choices made on the way:
- The WPF app's documents recorded (`DmTools1UserDocuments.json`, checked equal by content to a database its data code
  wrote) and the archive format pinned by approved files certified by its import, before `legacy/` was deleted.
- The 5e.tools importer brought to the standards in fourteen commits, each checked the same way: its characterisation
  tests (13 entries: monsters with copies and legendary groups, items with variants, spells, feats, a class and its
  subclass), then a database built from nothing compared with one built before the rework (the builder's new `compare`
  command: ids as the document they name, dates masked, indexes included) and the bestiary import log diffed. Every
  step gave the same content and the same log. One difference was found and reverted on the way (the stored skill
  names, which the first import wrote without spaces: "SleightOfHand"). A build from nothing never reaches the
  migration that gives classes the book layout: a new test covers it, passing on the old code and the new.
- Kept as the data has it: an optional text the 5e.tools data lacks (a feat's prerequisite, a class's proficiencies, an
  SRD monster's fields...) stays null in the document, as the shipped database holds it, through one helper
  (`FiveEToolsText.AsInData` / `NotInData`). Names, sources, treasure table fields and an unknown ability now default
  to "" where the old code could have stored null: no entry of the data lacks them.
- Behaviour that changed only for data the current files do not have (accepted after the review): a subclass with no
  short name names its unnamed features after the subclass instead of ""; data files are read in ordinal order and a
  spell's classes sorted ordinally (the culture order of this PC gave the same result); numbers are written the
  invariant way ("1.5", not this PC's "1,5"); a few malformed copy modifications (a `null` name or property) no
  longer throw.
- The build-only migrations are named for what they do (`ImportBestiary`...); their versions and descriptions are
  unchanged and pinned by a test. A bad entry is still logged and left out, through `SkipBadEntry`.
- `IsLegacyCode` and the format check's exclusion removed: every project builds under the standards.
- The owner keeps `GenerateRavageurs.ps1` and `GenerateRedMist.ps1` (their monster archives).
- Review fixes: the bestiary import leaves out (and logs) a monster with a number outside 16 bits, which DM Tools could
  neither save nor give in an archive (the old casts threw or wrapped); an `addSenses` without a sense type is a
  warning instead of rewriting the first sense; the messages the build-only migrations share, the "Name (Source)"
  label, integer parsing, signed numbers and the class/subclass text replacement are each written once; `loot.json` is
  read once per migration; the archive's range message is built from `WholeNumbers`; tests for `compare` finding an
  action moved to another monster and a missing file, and a round trip of the player character repository (its test
  had gone with the WPF guards); the tests read the data files with the importer's own reader; the README corrected
  on `LegacyTypeNameBinder` (it reads the `_type` names of user databases, not archives); the last WPF and legacy
  leftovers in `Directory.Build.props`, `Directory.Packages.props` and the importer's project removed.
- Four PDF printing tests failed on this PC at the end, for a reason outside the code: the installed Edge (159, an
  update staged) exited without writing any PDF, even run by hand on a one-line page; they passed earlier the same day.


## 8. Prerequisites on the friends' machines

The goal: nothing to install by hand where the system allows it; otherwise the app says exactly what to do.

| Need | Windows | macOS | Linux |
|---|---|---|---|
| .NET runtime | Included (self-contained) | Included | Included |
| Web view (previews, stat blocks) | WebView2: installed by the installer if missing (Windows 11 has it) | WKWebView: part of macOS | **WebKitGTK 4.1 + libsoup3**: an AppImage cannot install system packages. The app detects it at start and shows the exact command for the distribution (from `/etc/os-release`: `apt`, `dnf`, `pacman`, `zypper`) with a Copy button; without it, everything works except previews and stat blocks |
| PDF engine | Edge (always present) | Edge/Chrome/Chromium/Brave if installed; else the export says so, with a button to Chrome's download page (2026-12-25: the download of chrome-headless-shell planned here was dropped) | Same as macOS |
| Opening the app the first time | Not signed: SmartScreen's "More info" → "Run anyway"; Smart App Control (some new Windows 11 PCs) blocks it unless turned off | Not notarised (no Apple Developer account): opened once, then System Settings → Privacy & Security → **Open Anyway** (macOS Sequoia removed right-click → Open) | AppImage: mark as executable (some distributions need `libfuse2`; the guide says how) |

Install guides: `build/INSTALL-Windows.md`, `INSTALL-macOS.md`, `INSTALL-Linux.md`, short (the dialog texts quoted;
screenshots if a friend asks), attached to each release. The Configuration screen's "system check" shows the same information inside the app.

Possible later improvement: a Linux `.deb`/`.rpm` package that declares WebKitGTK as a dependency so the package
manager installs it (not in scope now).

## 9. The SQLite import (decision D8)

The shipped **LiteDB database is not affected**: it stays, is shipped with the app, and is updated by migrations.

The SQLite import is a separate one-time converter (`SqliteToLiteDbImporter`, option 2 of the tool): it reads a
database from the **old, SQLite-based DM Tools** (monsters, characteristics, skills, special abilities, actions,
player characters) and copies them into the LiteDB database. It uses System.Data.SQLite, an old Windows-centric
package. Plan: keep the feature as `DMTools.DatabaseBuilder import-sqlite`, rewritten on Microsoft.Data.Sqlite (the
maintained, cross-platform library). If nobody has an old SQLite database any more, it can be removed instead (Q1).

## 10. Phase review (before a phase is reported done)

1. Build with zero warnings (warnings are errors), `dotnet format` clean, all tests green in CI on the three systems.
2. The Windows app (and, from phase 4, the Avalonia app) started and exercised on the changed features; screenshots
   or PDF renders checked where the output is visual.
3. Self-review against section 4: names, method size, duplication, dependencies direction, nullable warnings, async,
   error handling, comments, dead code.
4. Independent review: a separate agent reviews the phase's diff against section 4 and for bugs; every finding is
   fixed or answered in the phase report.
5. Database contract: shipped database built, migrations applied twice without change, a copy of a user database
   upgraded without losing edits.
6. Phase report written; commits made; **not pushed**.

## 11. Effort and risks

| Phase | Size (sessions) |
|---|---|
| 0 Regression baseline, foundations, .NET 10, CI | 3–4 |
| 1 Domain, persistence, migrations | 4–6 |
| 2 Core (use cases) + PDF | 3–5 |
| 3 Windows installer | 2–3 |
| 4 Avalonia foundations + spike + gate | 4–6 |
| 5 Screens (MVVM) | 25–35 (re-estimated at 15–25 after the phase 4 spike) |
| 6 macOS/Linux packages | 3–4 |
| 7 Removal and finish | 1–2 |
| **Total** | **about 45–65** (tests are included in each phase, not an extra phase) |

| Risk | Mitigation |
|---|---|
| Effort grows | Gate in phase 4; no pixel-identical look; patterns written once and reused |
| Two UIs for months | After the gate, new features only in Avalonia; WPF bug fixes only (ended in phase 7: the WPF app is deleted) |
| Uninstall deletes data | packId `DMToolsApp`; uninstall test in phase 3 |
| LFS pointer shipped instead of the database | LFS checkout in CI; test on the database size |
| No Mac or Linux PC here | CI on the three systems; WSL2 for Linux UI; the friend checks each release; a short cloud-Mac rental if needed |
| Linux without WebKitGTK | Detection + exact command; app usable without previews |
| No Chromium for PDF | Edge is on every Windows; elsewhere the app says how to install Chrome (the owner chose this over a download, phase 6) |
| Line endings differ between systems | Migration rule (phase 1) |
| Avalonia 12 is recent | Versions pinned centrally |

## 12. Open questions

None at the moment. Answered on 2026-12-23:

- Q1, old SQLite databases: only the owner has one; never distributed → D8 (import kept, ported).
- Q2, MVVM + DI and targets → D4, D7 agreed.
- Q3, distribution → D11 (GitHub releases; plan B: installer sent directly).
- Q4, tests → D10 (testable structure, regression baseline first, test projects per layer).

## 13. Change log

- 2026-12-23: first version; devil's-advocate review (250 per-page templates, Velopack uninstall deletes
  `%LocalAppData%\{packId}`, LFS pointer in CI, macOS Sequoia, `.pkg` built on a Mac, DataGrid deprecated, Chrome for
  Testing without Linux arm64); final plan after the owner's decisions: Avalonia, dark theme, best phase order,
  restructuring to current standards, automatic prerequisites, commit per phase without push.
- 2026-12-23: answers to Q1–Q3; tests built into the structure (section 5.1–5.3: testable design, regression baseline
  recorded from today's code before phase 0 changes anything, one test project per layer, TestKit, headless UI tests,
  CI on the three systems); distribution plan B.
- 2026-12-23: phase 0 delivered (see the "Delivered" notes under phase 0).
- 2026-12-23: phase 1 detailed design, revised after a devil's-advocate review: no WPF adapter, open per operation,
  `Migrations → Persistence`, build-only importers in their own project, synchronous repositories, `_type` in user
  databases (D9 corrected), round-trip and user-database tests.
- 2026-12-23: phase 1 delivered (see the "Delivered" notes under phase 1).
- 2026-12-23: phase 2 detailed design, revised after a devil's-advocate review: WPF keeps its legacy reads (one-way
  copies for the services), initiative and encounter logic move with their screens in phase 5, the downloader and the
  system check move to phase 4, the 1.x archive format reproduced exactly, the 16-bit guard in the repository, real
  characterisation of the loot rolls.
- 2026-12-23: phase 2 delivered (see the "Delivered" notes under phase 2).
- 2026-12-24: phase 3 detailed design with the owner's decisions (plan B updates for now, tested on this PC, guides in
  English and French, 1.1 never distributed), revised after a devil's-advocate review: a newer `Setup.exe` reinstalls
  and stops a running DM Tools, `--mainExe`, the installer's size, Smart App Control, the frozen update identity, a
  safer test on this PC.
- 2026-12-24: phase 3 delivered (see the "Delivered" notes under phase 3).
- 2026-12-24: phase 4 detailed design, revised after a devil's-advocate review: the preview app keeps its own data
  folder until phase 7, view models in a project without Avalonia, UI tests on `Avalonia.Headless` under xUnit 4, free
  text kept through the editor, the web view's airspace, static Gelasio files, a CI smoke run on macOS and Linux, the
  gate split into a technical checklist and an effort measure; the action and trait libraries stay in phase 5.
- 2026-12-24: phase 4 delivered; gate passed (see the "Delivered" notes and "Gate result" under phase 4).
- 2026-12-24: step 5.1 design, revised after a devil's-advocate review; the owner decides that the new app works on
  the same data as the installed app (the preview's own copy ends; one DM Tools at a time) and that Markdown table
  separator lines are skipped.
- 2026-12-24: step 5.1 delivered (see its "Delivered" notes).
- 2026-12-24 and 25: steps 5.2 (Feats, Races, Classes, the book export), 5.3 (Loot Generator), 5.4 (Monster Manager,
  import and export, the libraries), 5.5 (PC Manager, Encounter Builder) and 5.6 (Initiative Manager): each designed,
  revised after a devil's-advocate review, delivered and reviewed (see their notes).
- 2026-12-25: phase 6 detailed design, revised after a devil's-advocate review; the owner decides to switch Windows to
  the new app now, that a friend tests macOS, and that a missing Chromium shows how to install Chrome; phase 6
  delivered.
- 2026-12-25: phase 7 detailed design, revised after a devil's-advocate review: the WPF app's documents recorded as a
  test fixture and the archive format pinned before the deletion; the owner decides to bring the 5e.tools importer to
  the standards in this phase, checked by building the database from nothing before and after each file.
- 2026-12-25: phase 7 delivered (see its "Delivered" notes); the plan closed.

## 14. What comes next

Not planned as phases: what the owner and the friends ask for, in the order they ask.

**What DM Tools is for** (the owner, 2026-12-25): a companion for the game master at the table; an editor of the game's
content (monsters, races, classes, feats, items, house rules, homebrew included); a printer of that content as books to
give to the players; and an app the players use too: they install it, and may one day create their characters in it.
New work is weighed against all four: the editors and the book exports are features in their own right, the app stays
easy for players who are not technical, and a player-facing feature never shows what is for the game master only.

Known so far:

1. **The first real release, 1.2.0**: prepared on 2026-12-26 (the release notes in `build/release-notes/1.2.0.md`; the
   PDF export fixed for Edge 159, which hands a print to another process and exits before the PDF is written). Push
   `v1.2.0`, check the draft release, send each friend the package for their system with their guide. The Windows friends' installer updates
   their WPF install in place and keeps their data; the macOS friend's try finishes the macOS guide (steps marked "to
   confirm").
2. **Automatic updates** (D11): Velopack can update by itself from a public feed (a public releases-only repository or
   a static host such as GitHub Pages); worth it once releases come often.
3. **Left for later in phase 5** (all functional): a stat block in its own window to compare monsters; relinking an
   encounter line whose monster was deleted to a monster of the same name; a summary of each saved encounter in Load
   Encounter; a scroll position kept per monster in the Initiative Manager.
4. **Character creation by the players** (one day): it would build on the races, classes, feats and house rules already
   in the data. How it should work is the owner's to describe first.
5. **Rules for new work** stay those of this plan: the database changes only by migrations that never overwrite a
   user's edit, the standards of section 4, tests with the code, an independent review before a change is called done,
   and commits without pushing (the owner reviews and pushes).
