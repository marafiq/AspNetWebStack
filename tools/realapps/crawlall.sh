#!/bin/bash
# Runs every built app on its own port, 4 at a time, crawls it (pages, links, GET and POST forms) and writes one JSON line per app
# to $WORK/crawl.jsonl. Then: python3 summary.py
HERE=$(cd "$(dirname "$0")" && pwd); export WORK=${WORK:-/tmp/mvc6-realapps}
i=0; : > "$WORK/crawl.jsonl"
while read -r app; do
  port=$((5100 + i % 4)); i=$((i+1))
  python3 "$HERE/crawl.py" "$WORK/src/$app" $port 200 >> "$WORK/crawl.jsonl" &
  if (( i % 4 == 0 )); then wait; fi
done < "$HERE/apps.txt"
wait
