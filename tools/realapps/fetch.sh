#!/bin/bash
# Fetches the 71 open-source MVC 5 apps the check runs: the Apress "Pro ASP.NET MVC 5" and "Pro ASP.NET MVC 5 Platform"
# books' code and aspnet/samples. WORK defaults to /tmp/mvc6-realapps; the apps land in $WORK/src.
WORK=${WORK:-/tmp/mvc6-realapps}; mkdir -p "$WORK/src"; cd "$WORK/src" || exit 1
for r in Apress/pro-asp.net-mvc-5 Apress/pro-asp.net-mvc-5-platform aspnet/samples; do
  d=${r/\//_}; [ -d "$d" ] || git clone --depth 1 "https://github.com/$r" "$d"
done
