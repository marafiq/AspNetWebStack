#!/bin/bash
# Regenerates MVC 5.3's own test projects for .NET 10, builds them and runs them. Summary per suite at the end.
cd "$(dirname "$0")"
./prep-tests.sh > /tmp/prep.log 2>&1 || { cat /tmp/prep.log; exit 1; }
for p in System.Web.Razor.Test System.Web.WebPages.Test System.Web.WebPages.Razor.Test System.Web.Helpers.Test System.Web.Mvc.Test; do
  (cd test/$p && dotnet build -c Release 2>&1 | grep -E " error " | sed 's/ \[.*//' | sort -u | head -5
   timeout 1500 dotnet test -c Release --no-build --logger "trx;LogFileName=r.trx" 2>&1 | grep -E "^(Failed|Passed)!" | sed "s/, Duration.*//;s/^/$p: /")
done
