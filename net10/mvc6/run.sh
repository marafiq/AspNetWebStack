#!/bin/bash
# Builds the host and starts it on the sample app; prints the log tail if it doesn't come up.
cd /home/user/work/mvc6/Mvc6.Host
for p in $(pgrep -f "mvc6host.dll.*5080"); do kill $p; done; for i in 1 2 3 4 5 6; do pgrep -f "mvc6host.dll.*5080" >/dev/null || break; sleep 0.5; done; pkill -9 -f "mvc6host.dll.*5080" 2>/dev/null
ERR=$(dotnet build -c Release -v q 2>&1 | grep -E " error " | sed 's/ \[.*//' | sort -u | head -20)
if [ -n "$ERR" ]; then echo "$ERR"; exit 1; fi
(dotnet bin/Release/net10.0/mvc6host.dll "${APP:-/home/user/work/sample/Contoso}" --urls http://127.0.0.1:5080 > /tmp/host.log 2>&1 &)
for i in $(seq 1 40); do sleep 0.5; curl -s -o /dev/null http://127.0.0.1:5080/__ping && break; grep -q "Unhandled exception" /tmp/host.log && break; done
grep -q "Unhandled exception" /tmp/host.log && grep -v "^\s*at System.Reflection\|^\s*at Microsoft.AspNetCore.Hosting" /tmp/host.log | head -30
true
