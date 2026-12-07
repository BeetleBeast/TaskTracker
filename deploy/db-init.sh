#!/bin/bash
# Sets up the database in the "db" service: all of schema.sql when there are no tables yet,
# otherwise the upgrade scripts, which only add what is missing.
set -euo pipefail

sql() { /opt/mssql-tools18/bin/sqlcmd -S db -U sa -C -b -I "$@"; }

has_tables=$(sql -h -1 -W -Q "SET NOCOUNT ON; SELECT CASE WHEN OBJECT_ID(N'TaskTracker.dbo.Tasks') IS NULL THEN 0 ELSE 1 END")

if [ "$has_tables" = 0 ]; then
    echo "New database: schema.sql"
    sql -i /sql/schema.sql
else
    for script in $(printf '%s\n' /sql/upgrade-to-v*.sql | sort -V); do
        echo "Existing database: $(basename "$script")"
        sql -i "$script"
    done
fi
