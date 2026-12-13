// Same identity as .NET Framework's System.Web (4.0.0.0, b03f5f7f11d50a3a), so compiled MVC 5 apps and libraries bind to it unchanged.
// The file version is above the .NET 10 System.Web facade's, so this assembly wins over that facade, which only forwards HttpUtility.
[assembly: System.Reflection.AssemblyVersion("4.0.0.0")]
[assembly: System.Reflection.AssemblyFileVersion("99.0.0.0")]
[assembly: System.Runtime.CompilerServices.TypeForwardedTo(typeof(System.Web.HttpUtility))]
