// 4.8's BrowserCapabilitiesCodeGenerator (System.Web/Configuration/BrowserCapabilitiesCodeGenerator.cs), public API only.
// On 4.8 it is the engine of aspnet_regbrowsers.exe: Create() parses the machine's %FrameworkDir%\Config\Browsers\*.browser
// files, generates the ASP.BrowserCapsFactory assembly with CodeDom, strong-names it, installs it in the GAC and restarts
// W3SVC; Uninstall() removes it from the GAC. There is no GAC, no Framework config\browsers directory and no W3SVC for a
// .NET 10 application, so both throw PlatformNotSupportedException. ProcessBrowserFiles parses the browser files queued on
// the generator; only 4.8's internal subclasses (the App_Browsers compiler) could queue files, and that machinery (the
// internal BrowserTree/BrowserDefinition model and AddFile) is not ported, so for any caller the queue is empty and the call
// does what 4.8 did for an empty queue: it starts empty browser trees and returns.
#nullable disable
using System.Collections;

namespace System.Web.Configuration {
  public class BrowserCapabilitiesCodeGenerator {
    // the files 4.8's internal AddFile queued; never filled here
    private ArrayList _browserFileList;
    private Hashtable _browserTree;
    private Hashtable _defaultTree;
    private ArrayList _customTreeNames;

    public BrowserCapabilitiesCodeGenerator() { }

    // parse the config info and create BrowserTree, then generate code for, compile, and gac the object
    public virtual void Create() {
      throw new PlatformNotSupportedException(BrowserCapsCodeGenSR.Create_not_supported);
    }

    public bool Uninstall() {
      throw new PlatformNotSupportedException(BrowserCapsCodeGenSR.Uninstall_not_supported);
    }

    protected void ProcessBrowserFiles(bool useVirtualPath, string virtualDir) {
      _browserTree = new Hashtable(StringComparer.OrdinalIgnoreCase);
      _defaultTree = new Hashtable(StringComparer.OrdinalIgnoreCase);
      _customTreeNames = new ArrayList();
      _browserFileList ??= new ArrayList();
      // 4.8 loaded each queued file here and built the browser trees; with no file queued it only normalized the empty
      // trees (nothing to do) and found no "Default" browser to add.
    }
  }

  internal static class BrowserCapsCodeGenSR {
    internal const string Create_not_supported =
      "BrowserCapabilitiesCodeGenerator.Create is not supported on .NET 10: it compiles the machine's browser definition files into the " +
      "ASP.BrowserCapsFactory assembly and installs it in the global assembly cache (aspnet_regbrowsers.exe), and .NET 10 has no GAC. " +
      "Put .browser files in the application's App_Browsers folder instead.";
    internal const string Uninstall_not_supported =
      "BrowserCapabilitiesCodeGenerator.Uninstall is not supported on .NET 10: it removes the ASP.BrowserCapsFactory assembly from the " +
      "global assembly cache, and .NET 10 has no GAC.";
  }
}
