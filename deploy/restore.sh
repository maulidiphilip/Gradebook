#!/bin/sh
# Usage: restore.sh school_YYYY-MM-DD_HHMM.dump   (REPLACES the current data)
set -e
pg_restore -h db -U postgres -d school_results --clean --if-exists --single-transaction "/backups/$1"
echo "Restored $1"
