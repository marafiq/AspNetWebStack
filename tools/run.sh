#!/bin/bash
# Builds the sample against the Mvc6 package (pack first: dotnet pack Mvc6.slnx -c Release -o artifacts/packages)
# and starts it on http://127.0.0.1:5080; prints the log tail if it doesn't come up.
ROOT=$(cd "$(dirname "$0")/.." && pwd); APP=${APP:-$ROOT/samples/Contoso}; PIDF=/tmp/mvc6-sample.pid
if [ -f $PIDF ]; then kill $(cat $PIDF) 2>/dev/null; for i in 1 2 3 4 5 6 7 8 9 10; do kill -0 $(cat $PIDF) 2>/dev/null || break; sleep 0.5; done; rm -f $PIDF; fi
cd "$APP" || exit 1
ERR=$(dotnet build -c Release -v q 2>&1 | grep -E " error " | sed 's/ \[.*//' | sort -u | head -20)
if [ -n "$ERR" ]; then echo "$ERR"; exit 1; fi
DLL=$(ls bin/Release/net10.0/*.runtimeconfig.json | head -1 | sed 's/.runtimeconfig.json$/.dll/')
dotnet "$DLL" --urls http://127.0.0.1:5080 > /tmp/mvc6-sample.log 2>&1 & echo $! > $PIDF
for i in $(seq 1 40); do sleep 0.5; curl -s -o /dev/null http://127.0.0.1:5080/__ping && break; grep -q "Unhandled exception" /tmp/mvc6-sample.log && break; done
grep -q "Unhandled exception" /tmp/mvc6-sample.log && grep -v "^\s*at System.Reflection\|^\s*at Microsoft.AspNetCore.Hosting" /tmp/mvc6-sample.log | head -30
true
