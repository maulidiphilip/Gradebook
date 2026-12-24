#!/bin/sh
# One backup a day, kept for 14 days. Retries after 5 minutes if it fails.
while true; do
    file="/backups/school_$(date +%F_%H%M).dump"
    if pg_dump -h db -U postgres -Fc school_results -f "$file.tmp"; then
        mv "$file.tmp" "$file"
        echo "Backup saved: $file"
        find /backups -name '*.dump' -mtime +14 -delete
        sleep 86400
    else
        rm -f "$file.tmp"
        echo "Backup failed, retrying in 5 minutes"
        sleep 300
    fi
done
