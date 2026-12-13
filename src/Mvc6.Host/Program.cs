// mvc6host <app folder> [ASP.NET Core arguments]: runs a .NET Framework build of an MVC 5 app from its folder, the way IIS did.
// Used by the repository's tests against unchanged net48 binaries. Apps built for net10.0 reference the Mvc6 package instead.
Mvc6.Hosting.Mvc6Application.Run(args);
