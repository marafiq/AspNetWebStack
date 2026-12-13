#!/bin/bash
# Stops the sample the way a service manager does (SIGTERM) and checks 4.8's shutdown order:
# registered objects get Stop(false), then Application_End runs once.
ROOT=$(cd "$(dirname "$0")/.." && pwd); LOG=${APP:-$ROOT/samples/Contoso}/App_Data/shutdown.log; PIDF=/tmp/mvc6-sample.pid; rm -f $LOG
curl -s -o /dev/null http://127.0.0.1:5080/
P=$(cat $PIDF 2>/dev/null); [ -n "$P" ] && kill -TERM $P
for i in $(seq 1 80); do kill -0 $P 2>/dev/null || break; sleep 0.5; done; rm -f $PIDF
if [ "$(cat $LOG 2>/dev/null)" == $'Stop(False)\nApplication_End' ]; then echo "PASS shutdown: Stop(false) then Application_End"; else echo "FAIL shutdown: $(cat $LOG 2>/dev/null | tr '\n' ' ')"; exit 1; fi
