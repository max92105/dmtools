# DM Tools data: one database, changed only by migrations

DM Tools ships with its database. Nothing the app shows is read from a JSON (or other) file at run time: every piece
of content and every change to it lives in the database, and gets there through a migration of this library.

## Where the databases are

| Database | Path | Who writes it |
|---|---|---|
| Shipped database | `database/DmToolDatabase.db` in the solution (Git LFS); installed next to the program in `Database/` | The database builder (`DMTools.DatabaseBuilder`) |
| A user's database | `%LocalAppData%\DMTools\DmToolDatabase.db` (Windows), `~/Library/Application Support/DMTools` (macOS), `~/.local/share/DMTools` (Linux) | DM Tools |

On first launch, DM Tools copies the shipped database to the user's folder. If DM Tools 1.1 left one in
`C:\Program Files\DMTools`, it copies that one instead, so nothing is lost.

At every launch, DM Tools applies the migrations the user's database doesn't have yet. Before doing so, it saves a
copy as `DmToolDatabase.before-update.db` (`DMTools.Persistence`, `DatabaseInitializer`).

## Making a change to the data

1. Add a class deriving from `Migration` in `Migrations/`, with a version higher than the last one (the runner finds
   it by itself). Put its data in `Homebrew/` (embedded automatically) and read it through `HomebrewData`.
2. Apply it to the shipped database: `dotnet run --project src/DMTools.DatabaseBuilder -- migrate`.
3. Start DM Tools. It applies the migration to your own database, as it will for every user after the update.

## Rules for a migration

- **It brings its own data.** The data is embedded in this assembly. Only the build-only migrations of
  `DMTools.Migrations.FiveETools` read files on disk (the `5etools - *` folders); only the database builder runs them,
  to build the shipped database, and DM Tools never ships them.
- **It adds; it never overwrites what a user changed.** New records and new fields are added. A record that is
  already there is updated only while it is still exactly as the previous migration left it. Keep that previous
  version in `Homebrew/Previous/` and compare against it with `StoredText.AreSame`, which ignores line-ending
  differences (see `CorrectHomebrewFeats`). A record the user edited, or created, is left alone.
- **It can run on any database.** If its data is already there, it does nothing.
- **It runs whole or not at all.** The runner applies it and records it in one transaction: if it throws, nothing of
  it is kept and it stays pending.
- **It writes only what it changes.** A migration that changes fields of existing documents sets those fields only
  (`StoredDocuments.SetFields`, or a `BsonDocument` as in `MainArmorClassFromFirstEntry`); domain entities are for
  adding records.
- **Versions never change** once a migration is shipped: they are recorded in every user's database.

Exceptions, which write values a user could have typed:
- Two values are copies of other data, which DM Tools 1.x kept in step at every start: a monster's armor class
  follows its first armor class entry (`MainArmorClassFromFirstEntry`), and a monster's type and subtype are written
  as in the lists of types (`CanonicalMonsterTypeCasing`).
- `AddHomebrewRuleset` gives the four healing potions the ruleset's formula whenever their text doesn't have it yet.
  It ran on every database before DM Tools was given to anyone, so no user's edit can be in its way; a new migration
  must not do this.
