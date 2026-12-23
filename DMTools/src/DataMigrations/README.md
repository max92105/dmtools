# DM Tools data: one database, changed only by migrations

DM Tools ships with its database. Nothing the app shows is read from a JSON (or other) file at run time: every piece
of content and every change to it lives in the database, and gets there through a migration of this library.

## Where the databases are

| Database | Path | Who writes it |
|---|---|---|
| Shipped database | `database/DmToolDatabase.db` in the solution (Git LFS); installed next to `DMTools.exe` in `Database/` | The DatabaseCreationTool (option 1) |
| A user's database | `%LocalAppData%\DMTools\DmToolDatabase.db` (Windows), `~/.local/share/DMTools` (Linux), `~/Library/Application Support/DMTools` (macOS) | DM Tools |

On first launch, DM Tools copies the shipped database to the user's folder. If an older DM Tools left one in
`C:\Program Files\DMTools`, it copies that one instead, so nothing is lost.

At every launch, DM Tools applies the migrations the user's database doesn't have yet. Before doing so, it saves a
copy as `DmToolDatabase.before-update.db` (`legacy/DMTools.Wpf/Helpers/DatabaseSetup.cs`).

## Making a change to the data

1. Add a migration `Migrations/Migration_<version>.cs` (a version higher than the last one; the project picks it
   up by itself). Put its data in `Homebrew/` (embedded automatically).
2. Run the DatabaseCreationTool, option 1. It applies the migration to the shipped database.
3. Start DM Tools. It applies the migration to your own database, as it will for every user after the update.

## Rules for a migration

- **It brings its own data.** The data is embedded in this assembly. A migration that reads files on disk (the
  `5etools - *` folders) must say so with `NeedsSourceFiles => true`. Only the DatabaseCreationTool runs those, to
  build the shipped database; DM Tools skips them.
- **It adds; it never overwrites what a user changed.** New records and new fields are added. A record that is
  already there is updated only while it is still exactly as the previous migration left it. Keep that previous
  version in `Homebrew\Previous\` and compare against it (see `Migration_1794787800`). A record the user edited, or
  created, is left alone.
- **It can run on any database.** If its data is already there, it does nothing.
