#!/bin/bash
# Upgrades every app with mvc6-upgrade and builds it for net10.0 against the Mvc6 packages in artifacts/packages
# (run `dotnet pack Mvc6.slnx -c Release -o artifacts/packages` first). One line per app: OK, UPFAIL or BUILDFAIL.
ROOT=$(cd "$(dirname "$0")/../.." && pwd); export WORK=${WORK:-/tmp/mvc6-realapps}
dotnet build "$ROOT/src/Mvc6.Upgrade" -c Release -v q -nologo > /dev/null || exit 1
export UP="$ROOT/src/Mvc6.Upgrade/bin/Release/net10.0/mvc6-upgrade.dll"
sed "s#@FEED@#$ROOT/artifacts/packages#" > "$WORK/NuGet.config" <<'XML'
<?xml version="1.0" encoding="utf-8"?>
<configuration>
  <packageSources>
    <clear />
    <add key="local" value="@FEED@" />
    <add key="nuget.org" value="https://api.nuget.org/v3/index.json" />
  </packageSources>
  <packageSourceMapping>
    <packageSource key="local"><package pattern="Mvc6" /><package pattern="Mvc6.*" /></packageSource>
    <packageSource key="nuget.org"><package pattern="*" /></packageSource>
  </packageSourceMapping>
</configuration>
XML
export MSBUILDDISABLENODEREUSE=1
one() {
  d="$WORK/src/$1"; f=$(ls "$d"/*.csproj | head -1)
  up=$(cd "$WORK" && dotnet "$UP" "$f" 2>&1) || { echo "UPFAIL|$1|$(echo "$up" | tail -1)"; return; }
  out=$(cd "$d" && dotnet build "$f" -c Release -v q -nologo 2>&1)
  n=$(echo "$out" | grep -c " error ")
  if [ "$n" = "0" ]; then echo "OK|$1"; else echo "BUILDFAIL|$1|$(echo "$out" | grep " error " | sed 's/ \[.*//;s#.*/src/##' | sort -u | head -4 | tr '\n' ' ')"; fi
}
export -f one
tr "\n" "\0" < "${LIST:-$(dirname "$0")/apps.txt}" | xargs -0 -P 4 -I{} bash -c 'one "$@"' _ {}
