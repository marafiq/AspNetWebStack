#!/bin/bash
# Crawls every app in okapps.txt on its own port, 4 at a time; one JSON line per app in /tmp/crawlall.jsonl.
cd /home/user/work/realapps
i=0; : > /tmp/crawlall.jsonl
while read -r app; do
  port=$((5100 + i % 4)); i=$((i+1))
  python3 tools/crawl.py "$app" $port 200 >> /tmp/crawlall.jsonl &
  if (( i % 4 == 0 )); then wait; fi
done < okapps.txt
wait
