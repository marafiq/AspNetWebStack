# Real-app check

71 open-source ASP.NET MVC 5 apps, upgraded with `mvc6-upgrade` and run on .NET 10 against the Mvc6 packages.

```
dotnet pack Mvc6.slnx -c Release -o artifacts/packages
tools/realapps/fetch.sh
tools/realapps/build.sh
tools/realapps/crawlall.sh
python3 tools/realapps/summary.py
```

`summary.py` lists each app as clean, as needing only a database (the books' apps expect SQL Server LocalDB), or with failures.

`build.sh` prints one line per app. The 14 apps that use OWIN for sign-in print BUILDFAIL at their OWIN code: `mvc6-upgrade`
removes OWIN, and moving sign-in to .NET 10 authentication is the app's own change (see the README's "Sign-in without OWIN").
