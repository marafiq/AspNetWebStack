#!/bin/bash
# Stops the host the way a service manager does (SIGTERM) and checks 4.8's shutdown order in the sample:
# registered objects get Stop(false), then Application_End runs once.
LOG=/home/user/work/sample/Contoso/App_Data/shutdown.log; rm -f $LOG
curl -s -o /dev/null http://127.0.0.1:5080/
for p in $(pgrep -f "mvc6host.dll.*5080"); do kill -TERM $p; done
for i in $(seq 1 80); do pgrep -f "mvc6host.dll.*5080" >/dev/null || break; sleep 0.5; done
if [ "$(cat $LOG 2>/dev/null)" == $'Stop(False)\nApplication_End' ]; then echo "PASS shutdown: Stop(false) then Application_End"; else echo "FAIL shutdown: $(cat $LOG 2>/dev/null | tr '\n' ' ')"; fi
