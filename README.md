# DM Tools

A desktop companion for Dungeons & Dragons game masters: monsters, initiative, encounters, loot, races, classes,
feats and house rules, with book-style PDF exports.

DM Tools is being rebuilt for Windows, macOS and Linux on .NET 10: see
[the plan](DMTools/docs/cross-platform-plan.md). Today the application is the WPF version (Windows only).

## Build and test

Requirements: the .NET 10 SDK (pinned in `DMTools/global.json`) and Git LFS (the shipped database is stored with it:
run `git lfs pull` after cloning).

```bash
cd DMTools
dotnet build DMTools.slnx                              # Windows: everything, including the WPF application
dotnet test --solution DMTools.slnx                    # Windows: every test
dotnet test --project tests/DMTools.Migrations.Tests    # Linux / macOS: the cross-platform tests
dotnet test --project tests/DMTools.Regression.Tests
```

## Layout

| Folder | Content |
|---|---|
| `DMTools/src` | Libraries and the database tool (being rewritten, phase by phase) |
| `DMTools/legacy/DMTools.Wpf` | The WPF application, kept until the new application replaces it |
| `DMTools/tests` | Test projects; `DMTools.Regression.Tests/Approved` holds the regression baseline |
| `DMTools/database` | The database shipped with the application (Git LFS) |
| `DMTools/docs` | The plan of the rewrite |

## The database

The application ships with its database and changes it only through migrations; see
[DMTools/src/DataMigrations/README.md](DMTools/src/DataMigrations/README.md). To update the shipped database after
adding a migration, run the database tool (option 1):

```bash
dotnet run --project DMTools/src/DatabaseCreationTool
```
