# Database

MySQL / MariaDB (XAMPP). Database name: `sublimationinventory`.

## Where everything is

```
database\
  backup_now.bat              <- double-click: save a backup now
  restore_latest_backup.bat   <- double-click: restore the newest backup
  backups\                    <- full copies WITH data (newest = highest date)
    backup_2026-12-08.sql       recovered after the Dec 8 XAMPP corruption
    backup_2026-09-04.sql       older copy
  scripts\                    <- hand-run SQL, no data
    rebuild_sublimationinventory.sql   empty database + Inventory/1234 login
    create_schema.sql                  tables only, no rows
    insert_items.sql                   the 21 starter supplies
  migrations\                 <- schema changes, in order (safe to re-run)
    001_add_settings_table.sql
  archive\
    items_table_only.sql        original phpMyAdmin export, reference only
```

The live database itself is **not** in this folder. MySQL keeps it in
`C:\xampp\mysql\data\sublimationinventory\`, outside the repo. The files
here are copies you can restore from.

## XAMPP corrupted / database missing - what to do

1. Start **MySQL** in the XAMPP Control Panel.
2. Double-click **`restore_latest_backup.bat`**, type `YES`.
3. Run the app, sign in `Inventory` / `1234`.

Only if every backup is unusable: run
`scripts\rebuild_sublimationinventory.sql` (phpMyAdmin SQL tab, or
`C:\xampp\mysql\bin\mysql.exe -u root < scripts\rebuild_sublimationinventory.sql`).
It gives an **empty** database with a working login. It drops the tables
first, so export anything still readable before running it.

If MySQL will not start at all: in XAMPP, rename `C:\xampp\mysql\data` to
`data_corrupt`, copy `C:\xampp\mysql\backup` to `C:\xampp\mysql\data`,
start MySQL, then restore as above. Keep the corrupted folder - data can
often still be pulled out of it.

## Making backups

Double-click **`backup_now.bat`**. It writes
`backups\backup_YYYY-MM-DD.sql`. Commit that file (or copy it off this PC)
so it survives a crash. The app's **Settings > Database Backup > Back Up
Now** does the same and lets you choose where to save.

Always stop MySQL from the XAMPP Control Panel before shutting Windows
down - killing the server mid-write is the usual cause of corruption.

## Moving to another computer

`git clone` brings this folder, not the live database. On the new machine
install XAMPP, start MySQL, double-click `restore_latest_backup.bat`. Run
`backup_now.bat` and commit on the old machine first so the newest data
travels with the repo. Full steps: `..\SETUP.md`.

## Settings table

`settings` is a key/value table behind the **Settings** screen (business
profile printed on reports, Critical/High stock thresholds, last backup time).
The app creates it automatically on start-up, so an older database needs no
manual change. Missing rows fall back to defaults (Critical at 50% of the
reorder level, High above 3x).

Backups can also be made from **Settings > Database Backup > Back Up Now**,
which runs XAMPP's `mysqldump` for you.

## Default account

Seeded by the app on first run, not by the SQL script — passwords are
salted per user, so a hash cannot be hard-coded in a dump.

```
username: Inventory
password: 1234
```

Change it before real use.

## Connection settings

`App.config`, connection string `InventoryDb`. Defaults to
`localhost:3306`, user `root`, empty password — the usual XAMPP setup.

If startup fails with *access denied* using `caching_sha2_password`, a
standalone MySQL 8 server is probably holding port 3306 instead of XAMPP's
MariaDB. Stop it, or point `App.config` at the right port.

## Stock levels are computed, never stored

There is no on-hand column anywhere. Stock is always derived from
`stocktransactions` (sum of `In` minus sum of `Out`) by
`Services/InventoryService.vb`. Dashboard, Supplies and Reports all read
from that one place, so they cannot disagree.

## Note on `users.ProfileImage`

Older databases have a `ProfileImage` column. The sidebar shows the company
logo now rather than a per-user photo, so nothing reads or writes it. It is
harmless. To reclaim the space — this permanently deletes any stored
pictures, so back up first:

```sql
ALTER TABLE `users` DROP COLUMN `ProfileImage`;
```
