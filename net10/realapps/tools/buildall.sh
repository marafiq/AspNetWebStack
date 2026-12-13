#!/bin/bash
# Restores and builds every web project in apps.txt for net48 into its own bin\ (unchanged sources). One line per project.
export MSBUILDDISABLENODEREUSE=1
cd /home/user/work/realapps/src
build() {
  f="$1"; d=$(dirname "$f")
  python3 /home/user/work/realapps/tools/port.py "$f" > /tmp/port-$$.log 2>&1 || { echo "PORTFAIL|$f|$(tail -1 /tmp/port-$$.log)"; return; }
  out=$(cd "$d" && dotnet build mvc6build.csproj -v q -nologo 2>&1)
  n=$(echo "$out" | grep -c " error ")
  if [ "$n" = "0" ]; then echo "OK|$f"; else echo "BUILDFAIL|$f|$(echo "$out" | grep " error " | sed 's/ \[.*//' | sort -u | head -3 | tr '\n' ' ')"; fi
}
export -f build
cat ../apps.txt | tr '\n' '\0' | xargs -0 -P 4 -I{} bash -c 'build "$@"' _ {}
