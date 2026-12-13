// HttpRuntime members from System.Web 4.8 that the adapters did not have, found by the member-level contract diff.
// They were C# extension members before, which compile but are not binary compatible: a 4.8-compiled assembly
// looks for a real static member on HttpRuntime.
#nullable disable
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Web.Hosting;

namespace System.Web;

public sealed partial class HttpRuntime
{
    public static string ClrInstallDirectory => RuntimeEnvironment.GetRuntimeDirectory();

    public static string CodegenDir => Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "mvc6-codegen")).FullName;

    public static string AspInstallDirectory => RuntimeEnvironment.GetRuntimeDirectory();

    public static string MachineConfigurationDirectory => RuntimeEnvironment.GetRuntimeDirectory();

    public static string AppDomainId => AppDomain.CurrentDomain.Id.ToString(CultureInfo.InvariantCulture);

    public static string AppDomainAppId => AppDomain.CurrentDomain.FriendlyName;

    public static string AspClientScriptPhysicalPath => null;

    public static string AspClientScriptVirtualPath => null;

    public static bool IsOnUNCShare => false;

    // The pipeline always behaves as IIS integrated mode.
    public static bool UsingIntegratedPipeline => true;

    // The IIS version that integrated mode corresponds to (IIS 10).
    public static Version IISVersion => new(10, 0);

    // 4.8 reports the targetFramework from web.config (<httpRuntime targetFramework="4.8">); apps read it to pick behavior.
    public static Version TargetFramework => new(4, 8);

    public static void Close() => HostingEnvironment.InitiateShutdown();

    public static void UnloadAppDomain() => HostingEnvironment.InitiateShutdown();
}
