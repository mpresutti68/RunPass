---
name: cleardati
description: >-
  ClearDati procedure to drop the checkpostingdb and datastore databases from the
  local MySQL server. Use this skill whenever the user invokes ClearDati or asks
  to clear, reset, or delete the checkpostingdb and datastore MySQL databases.
---

# ClearDati

Drops the `checkpostingdb` and `datastore` databases from the local MySQL server (`127.0.0.1`).

## Steps

1. **Confirm before destructive action**:
   Because `DROP DATABASE` permanently deletes all data in `checkpostingdb` and `datastore`, confirm with the user (via `ask_question`) before executing unless they already explicitly confirmed dropping both databases in the current request. Also confirm which MySQL user to connect with (e.g., `root` or another account with `DROP` privileges) if not already known.

2. **Execute the drop command**:
   Run `mysql.exe` (available at `C:\MySQL\MySQLServer\bin\mysql.exe`) with `BypassSandbox: true` (required for local MySQL TCP access on port `3306`):
   ```powershell
   & "C:\MySQL\MySQLServer\bin\mysql.exe" -h 127.0.0.1 -u <mysql_user> -p -e "DROP DATABASE IF EXISTS checkpostingdb; DROP DATABASE IF EXISTS datastore;"
   ```
   *(If passing the password non-interactively in a temporary session, set `$env:MYSQL_PWD` for that single command instead of `-p<password>` on the CLI.)*

3. **Verify deletion**:
   Confirm both databases have been removed:
   ```powershell
   & "C:\MySQL\MySQLServer\bin\mysql.exe" -h 127.0.0.1 -u <mysql_user> -p -e "SHOW DATABASES;"
   ```
   Verify that neither `checkpostingdb` nor `datastore` appears in the output.
