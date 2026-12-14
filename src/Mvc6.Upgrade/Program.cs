// mvc6-upgrade <project.csproj | folder> [--version <Mvc6 version>]
// Rewrites a classic (.NET Framework, packages.config) ASP.NET MVC 5 web project, and every project it references, as an SDK-style
// net10.0 project. The web project becomes a program that references the Mvc6 package and gets a Program.cs that starts it
// (builder.AddMvc6(), app.UseMvc6()); Microsoft.AspNet.Mvc, WebPages, Razor and Microsoft.Web.Infrastructure go, and so does OWIN
// (Katana): sign-in moves to .NET 10 authentication in Program.cs. Every other package stays at its version. Sources, views,
// Web.config and Global.asax are not touched. The original project file is kept beside the new one as <name>.csproj.net48.
using System.Xml.Linq;

var argsList = args.ToList();
string version = typeof(Upgrader).Assembly.GetCustomAttributes(typeof(System.Reflection.AssemblyInformationalVersionAttribute), false)
    .OfType<System.Reflection.AssemblyInformationalVersionAttribute>().FirstOrDefault()?.InformationalVersion.Split('+')[0] ?? "6.0.0-preview.1";
bool restore = argsList.Remove("--no-restore") is false;
var vi = argsList.IndexOf("--version");
if (vi >= 0 && vi + 1 < argsList.Count) { version = argsList[vi + 1]; argsList.RemoveRange(vi, 2); }
if (argsList.Count != 1) { Console.Error.WriteLine("usage: mvc6-upgrade <project.csproj | folder> [--version <Mvc6 version>]"); return 2; }
var target = Path.GetFullPath(argsList[0]);
string csproj = target;
if (Directory.Exists(target))
{
    var found = Directory.GetFiles(target, "*.csproj");
    if (found.Length != 1) { Console.Error.WriteLine($"mvc6-upgrade: {target} holds {found.Length} .csproj files; name the one to upgrade."); return 2; }
    csproj = found[0];
}
if (!File.Exists(csproj)) { Console.Error.WriteLine($"mvc6-upgrade: {csproj} not found."); return 2; }
try
{
    var u = new Upgrader(version);
    u.Upgrade(csproj, isRoot: true);
    if (restore) u.SettleVersions(csproj);
    foreach (var line in u.Report) Console.WriteLine(line);
    return 0;
}
catch (UpgradeException e) { Console.Error.WriteLine("mvc6-upgrade: " + e.Message); return 1; }

sealed class UpgradeException(string message) : Exception(message);

sealed class Upgrader(string mvc6Version)
{
    static readonly XNamespace Ns = "http://schemas.microsoft.com/developer/msbuild/2003";
    // Web application project types (MVC 1-5, Web Application, Web Site project converted).
    static readonly string[] WebProjectTypes = { "349c5851-65df-11da-9384-00065b846f21", "e3e379df-f4c6-4180-9b81-6769533abe47", "e53f8fea-eae0-44a6-8774-ffd645390401", "f85e285d-a4e0-4152-9332-ab1d724d3325", "603c0e0b-db56-11dc-be95-000d561079b0" };
    // Packages whose .NET 10 builds come with Mvc6 (same assemblies), or that only served the .NET Framework build.
    static readonly string[] Replaced = { "microsoft.aspnet.mvc", "microsoft.aspnet.webpages", "microsoft.aspnet.razor", "microsoft.web.infrastructure",
        "microsoft.codedom.providers.dotnetcompilerplatform", "microsoft.net.compilers", "microsoft.net.compilers.toolset" };
    // Language packs (Microsoft.AspNet.Mvc.fr, Microsoft.AspNet.WebPages.zh-Hans, ...): resources for the .NET Framework assemblies.
    static readonly System.Text.RegularExpressions.Regex LanguagePack = new(@"^microsoft\.aspnet\.(mvc|webpages|razor)\.[a-z]{2,3}(-[a-z]{2,4})?$");
    static readonly string[] SystemWebAssemblies = { "System.Web", "System.Web.Mvc", "System.Web.WebPages", "System.Web.Razor", "System.Web.Helpers", "System.Web.Extensions", "System.Web.Abstractions", "System.Web.Routing", "System.Web.ApplicationServices", "Microsoft.Web.Infrastructure" };

    readonly HashSet<string> _done = new(StringComparer.OrdinalIgnoreCase);
    public List<string> Report { get; } = new();

    public void Upgrade(string csproj, bool isRoot)
    {
        csproj = Path.GetFullPath(csproj);
        if (!_done.Add(csproj)) return;
        var dir = Path.GetDirectoryName(csproj)!;
        var backup = csproj + ".net48";
        XDocument doc;
        try { doc = XDocument.Load(File.Exists(backup) ? backup : csproj); }
        catch (Exception e) { throw new UpgradeException($"{csproj} could not be read: {e.Message}"); }
        var root = doc.Root!;
        if (root.Attribute("Sdk") != null && !File.Exists(backup))
        {
            Report.Add($"{Rel(csproj)}: already an SDK-style project, left as is (add <PackageReference Include=\"Mvc6\" Version=\"{mvc6Version}\" /> and target net10.0).");
            return;
        }
        XNamespace ns = root.Name.Namespace;
        string Prop(string name) => root.Elements(ns + "PropertyGroup").Elements(ns + name).Select(e => e.Value.Trim()).FirstOrDefault(v => v.Length > 0);
        var projectTypes = (Prop("ProjectTypeGuids") ?? "").ToLowerInvariant();
        bool isWeb = WebProjectTypes.Any(projectTypes.Contains) || File.Exists(Path.Combine(dir, "Global.asax"));
        var outputType = isWeb ? "Exe" : (Prop("OutputType") ?? "Library");
        var assemblyName = Prop("AssemblyName") ?? Path.GetFileNameWithoutExtension(csproj);
        var rootNamespace = Prop("RootNamespace") ?? assemblyName;

        // packages.config: every package stays at its version except the ones Mvc6 replaces.
        var packages = new List<(string Id, string Version, bool Dev)>();
        var glimpse = new List<string>();
        var owin = new List<string>();
        var pc = Path.Combine(dir, "packages.config");
        if (!File.Exists(pc) && File.Exists(pc + ".net48")) pc += ".net48"; // upgrading again
        bool usesMvc = false;
        if (File.Exists(pc))
            foreach (var p in XDocument.Load(pc).Root!.Elements("package"))
            {
                var id = (string)p.Attribute("id"); var ver = (string)p.Attribute("version");
                if (string.IsNullOrEmpty(id) || string.IsNullOrEmpty(ver)) continue;
                var lower = id.ToLowerInvariant();
                if (Replaced.Contains(lower) || LanguagePack.IsMatch(lower)) { usesMvc = true; continue; }
                // Glimpse (a 2013-era diagnostics page) does not come along; .NET 10's own diagnostics (OpenTelemetry, dotnet-counters,
                // dotnet-trace) take its place.
                if (lower == "glimpse" || lower.StartsWith("glimpse.")) { glimpse.Add(id); continue; }
                // OWIN (Katana) is not part of MVC 6: .NET 10's own middleware and authentication take its place, set up in Program.cs.
                if (IsOwinPackage(lower)) { owin.Add(id); continue; }
                packages.Add((id, ver, (string)p.Attribute("developmentDependency") == "true"));
            }

        var items = root.Elements(ns + "ItemGroup").Elements().ToList();
        var compile = items.Where(e => e.Name == ns + "Compile").ToList();
        var embedded = items.Where(e => e.Name == ns + "EmbeddedResource").ToList();
        var references = new List<XElement>();
        var dropped = new List<string>();
        foreach (var r in items.Where(e => e.Name == ns + "Reference"))
        {
            var name = ((string)r.Attribute("Include") ?? "").Split(',')[0].Trim();
            if (SystemWebAssemblies.Contains(name, StringComparer.OrdinalIgnoreCase)) usesMvc = true;
            var hint = r.Element(ns + "HintPath")?.Value.Trim();
            if (hint == null) continue; // .NET Framework assembly: the shared framework or Mvc6 brings it
            var norm = hint.Replace('\\', '/');
            if (norm.Contains("/packages/", StringComparison.OrdinalIgnoreCase) || norm.StartsWith("packages/", StringComparison.OrdinalIgnoreCase)) continue; // comes from its PackageReference
            if (SystemWebAssemblies.Contains(name, StringComparer.OrdinalIgnoreCase)) { dropped.Add(name); continue; }
            references.Add(new XElement("Reference", new XAttribute("Include", name), new XElement("HintPath", hint)));
        }
        var projectRefs = items.Where(e => e.Name == ns + "ProjectReference").Select(e => (string)e.Attribute("Include")).Where(s => !string.IsNullOrEmpty(s)).ToList();

        var x = new XElement("Project", new XAttribute("Sdk", "Microsoft.NET.Sdk"),
            new XComment(isWeb
                ? $" Upgraded from the .NET Framework project by mvc6-upgrade: runs on .NET 10 through the Mvc6 package. The original is {Path.GetFileName(backup)}. "
                : $" Upgraded from the .NET Framework project by mvc6-upgrade. The original is {Path.GetFileName(backup)}. "),
            new XElement("PropertyGroup",
                new XElement("TargetFramework", "net10.0"),
                new XElement("OutputType", outputType),
                new XElement("AssemblyName", assemblyName),
                new XElement("RootNamespace", rootNamespace),
                new XElement("LangVersion", "latest"),
                new XElement("Nullable", "disable"),
                new XElement("ImplicitUsings", "disable"),
                // The project lists its own files, as before; the Mvc6 package publishes the site's content (views, scripts, Web.config).
                new XElement("EnableDefaultItems", "false"),
                new XElement("GenerateAssemblyInfo", "false"),
                new XElement("NoWarn", "$(NoWarn);CS0618;CS0612;CS1591;NU1701;SYSLIB0011;SYSLIB0014;SYSLIB0051")));
        var ig = new XElement("ItemGroup");
        var webForms = new List<string>();
        var owinStartup = new List<string>();
        foreach (var c in compile)
        {
            var inc = (string)c.Attribute("Include");
            if (inc == null) continue;
            // Web Forms is not part of MVC 6: code-behind of .aspx, .ascx and .master files stays out of the build, the MVC part runs.
            var dep = c.Element(ns + "DependentUpon")?.Value ?? "";
            if (IsWebForms(inc) || IsWebForms(dep)) { webForms.Add(inc); continue; }
            // An OWIN startup class (IAppBuilder) has no place to run; its sign-in setup moves to Program.cs.
            if (owin.Count > 0 && ReadSource(dir, inc) is { } src && src.Contains("IAppBuilder")) { owinStartup.Add(inc); continue; }
            if (glimpse.Count > 0 && File.Exists(Path.Combine(dir, inc.Replace('\\', Path.DirectorySeparatorChar))) &&
                File.ReadAllText(Path.Combine(dir, inc.Replace('\\', Path.DirectorySeparatorChar))).Contains("using Glimpse")) { glimpse.Add(inc); continue; }
            var e = new XElement("Compile", new XAttribute("Include", inc));
            var link = c.Element(ns + "Link")?.Value; if (link != null) e.Add(new XAttribute("Link", link));
            ig.Add(e);
        }
        foreach (var r in embedded)
        {
            var inc = (string)r.Attribute("Include");
            if (inc == null) continue;
            var e = new XElement("EmbeddedResource", new XAttribute("Include", inc));
            foreach (var m in new[] { "LogicalName", "DependentUpon", "Link" })
                if (r.Element(ns + m)?.Value is { } v) e.Add(new XElement(m, v));
            ig.Add(e);
        }
        // The entry point: Program.cs, which the application owns from here on.
        string program = null;
        if (isWeb)
        {
            var existing = Path.Combine(dir, "Program.cs");
            program = File.Exists(existing) && !File.ReadAllText(existing).Contains("UseMvc6()") ? "Mvc6Program.cs" : "Program.cs";
            var programPath = Path.Combine(dir, program);
            if (!File.Exists(programPath)) File.WriteAllText(programPath, ProgramTemplate(owin.Count > 0));
            ig.Add(new XElement("Compile", new XAttribute("Include", program)));
        }
        if (ig.HasElements) x.Add(ig);
        var pkg = new XElement("ItemGroup");
        if (isWeb || usesMvc) pkg.Add(new XElement("PackageReference", new XAttribute("Include", "Mvc6"), new XAttribute("Version", mvc6Version)));
        foreach (var (id, ver, dev) in packages)
        {
            var e = new XElement("PackageReference", new XAttribute("Include", id), new XAttribute("Version", ver));
            if (dev) e.Add(new XAttribute("PrivateAssets", "all"));
            pkg.Add(e);
        }
        if (pkg.HasElements) x.Add(pkg);
        if (references.Count > 0) x.Add(new XElement("ItemGroup", references));
        if (projectRefs.Count > 0) x.Add(new XElement("ItemGroup", projectRefs.Select(p => new XElement("ProjectReference", new XAttribute("Include", p)))));

        if (!File.Exists(backup)) File.Copy(csproj, backup);
        Save(new XDocument(x), csproj);
        var pkgsDir = Path.Combine(dir, "packages.config");
        if (File.Exists(pkgsDir)) File.Move(pkgsDir, pkgsDir + ".net48", overwrite: true);

        Report.Add($"{Rel(csproj)}: {(isWeb ? "web app" : outputType.ToLowerInvariant())} -> net10.0" +
            $"{(isWeb || usesMvc ? ", Mvc6 " + mvc6Version : "")}, {packages.Count} package(s) kept, {compile.Count} source file(s)" +
            (dropped.Count > 0 ? $"; dropped local copies of {string.Join(", ", dropped)}" : "") +
            (glimpse.Count > 0 ? $"; removed Glimpse ({string.Join(", ", glimpse)})" : "") +
            (program != null ? $"; added {program}" : "") +
            (owin.Count > 0 ? $"; removed OWIN ({string.Join(", ", owin)})" + (owinStartup.Count > 0 ? $" and left out its startup code ({string.Join(", ", owinStartup)})" : "") +
                ": set up sign-in in Program.cs with .NET 10 authentication and replace GetOwinContext() calls (BREAKING-CHANGES.md, OWIN)" : "") +
            (webForms.Count > 0 ? $"; left out {webForms.Count} Web Forms code-behind file(s) (Web Forms is not part of MVC 6): {string.Join(", ", webForms.Take(6))}{(webForms.Count > 6 ? ", ..." : "")}" : ""));
        if (isWeb) UpgradeWebConfig(Path.Combine(dir, "Web.config"), removeGlimpse: glimpse.Count > 0);
        foreach (var p in projectRefs) Upgrade(Path.Combine(dir, p.Replace('\\', Path.DirectorySeparatorChar)), false);
    }

    // packages.config never checked that the versions it lists fit together; binding redirects papered over it on 4.8.
    // NuGet does check, and stops at a downgrade. As a redirect did, the listed version is raised to the one its dependents need.
    public void SettleVersions(string rootProject)
    {
        var re = new System.Text.RegularExpressions.Regex(@"Detected package downgrade: (?<id>\S+) from (?<from>\S+) to (?<to>\S+?)\.?(?:\s|$)");
        for (int round = 0; round < 8; round++)
        {
            var psi = new System.Diagnostics.ProcessStartInfo("dotnet", new[] { "restore", rootProject, "-nologo", "-v", "q" }) { RedirectStandardOutput = true, RedirectStandardError = true };
            using var proc = System.Diagnostics.Process.Start(psi)!;
            var output = proc.StandardOutput.ReadToEnd() + proc.StandardError.ReadToEnd();
            proc.WaitForExit();
            var raises = re.Matches(output).Select(m => (Id: m.Groups["id"].Value, From: m.Groups["from"].Value, To: m.Groups["to"].Value)).Distinct().ToList();
            if (raises.Count == 0)
            {
                if (proc.ExitCode != 0) Report.Add("restore did not succeed; run dotnet restore to see why:\n" + string.Join("\n", output.Split('\n').Where(l => l.Contains("error")).Distinct().Take(10)));
                return;
            }
            bool changed = false;
            foreach (var project in _done.Where(File.Exists))
            {
                var doc = XDocument.Load(project);
                bool touched = false;
                foreach (var (id, from, to) in raises)
                    foreach (var pr in doc.Descendants("PackageReference").Where(e => string.Equals((string)e.Attribute("Include"), id, StringComparison.OrdinalIgnoreCase) && (string)e.Attribute("Version") == to))
                    {
                        pr.SetAttributeValue("Version", from); touched = true;
                        Report.Add($"{Rel(project)}: {id} {to} -> {from}, the version other packages in packages.config need");
                    }
                if (touched) { Save(doc, project); changed = true; }
            }
            if (!changed) { Report.Add("restore reports package downgrades the upgrade could not settle:\n" + string.Join("\n", raises.Select(r => $"  {r.Id} {r.To} (needs {r.From})"))); return; }
        }
    }

    static void Save(XDocument doc, string path)
    {
        var settings = new System.Xml.XmlWriterSettings { Encoding = new System.Text.UTF8Encoding(false), OmitXmlDeclaration = true, Indent = true, IndentChars = "  " };
        using var w = System.Xml.XmlWriter.Create(path, settings);
        doc.Save(w);
    }

    // <add key="webpages:Version" value="1.0.0.0|2.0.0.0" />: Web Pages refuses to start when it names another version than the one
    // the app runs with. Mvc6 brings Web Pages 3, as Microsoft.AspNet.Mvc 5 did.
    void UpgradeWebConfig(string webConfig, bool removeGlimpse)
    {
        if (!File.Exists(webConfig))
        {
            var any = Directory.GetFiles(Path.GetDirectoryName(webConfig)!, "web.config", new EnumerationOptions { MatchCasing = MatchCasing.CaseInsensitive }).FirstOrDefault();
            if (any == null) return; webConfig = any;
        }
        var text = File.ReadAllText(webConfig);
        var original = text;
        var re = new System.Text.RegularExpressions.Regex(@"(<add\s+key\s*=\s*""webpages:Version""\s+value\s*=\s*"")([^""]*)("")", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        var m = re.Match(text);
        if (m.Success && !m.Groups[2].Value.StartsWith("3."))
        {
            text = re.Replace(text, "${1}3.0.0.0${3}", 1);
            Report.Add($"{Rel(webConfig)}: webpages:Version {m.Groups[2].Value} -> 3.0.0.0, the Web Pages version MVC 5 and Mvc6 use");
        }
        if (removeGlimpse)
        {
            var doc = XDocument.Parse(text, LoadOptions.PreserveWhitespace);
            var gone = doc.Descendants().Where(e =>
                    (e.Name.LocalName == "section" && string.Equals((string)e.Attribute("name"), "glimpse", StringComparison.OrdinalIgnoreCase)) ||
                    (e.Name.LocalName == "glimpse" && e.Parent == doc.Root) ||
                    (e.Name.LocalName == "add" && (((string)e.Attribute("type")) ?? "").Contains("Glimpse", StringComparison.OrdinalIgnoreCase)) ||
                    (e.Name.LocalName == "add" && (((string)e.Attribute("key")) ?? "").StartsWith("Glimpse", StringComparison.OrdinalIgnoreCase)))
                .ToList();
            foreach (var e in gone)
            {
                if (e.PreviousNode is XText ws && string.IsNullOrWhiteSpace(ws.Value)) ws.Remove();
                e.Remove();
            }
            if (gone.Count > 0)
            {
                text = (text.TrimStart().StartsWith("<?xml") ? doc.Declaration + "\n" : "") + doc.Root!.ToString(SaveOptions.DisableFormatting);
                if (!text.EndsWith("\n")) text += "\n";
                Report.Add($"{Rel(webConfig)}: removed Glimpse's {gone.Count} configuration entries");
            }
        }
        if (text != original) File.WriteAllText(webConfig, text);
    }

    static bool IsOwinPackage(string lowerId) =>
        lowerId == "owin" || lowerId.StartsWith("microsoft.owin") || lowerId == "microsoft.aspnet.identity.owin" || lowerId == "microsoft.aspnet.signalr.owin";

    static string ReadSource(string dir, string include)
    {
        var path = Path.Combine(dir, include.Replace('\\', Path.DirectorySeparatorChar));
        return File.Exists(path) ? File.ReadAllText(path) : null;
    }

    static string ProgramTemplate(bool hadOwin) =>
        "// Added by mvc6-upgrade: the application's entry point on .NET 10. MVC 5 runs inside UseMvc6(); anything else from .NET 10\n" +
        "// (authentication, health checks, the app's own middleware) goes around it.\n" +
        "using Microsoft.AspNetCore.Builder;\n" +
        "using Microsoft.Extensions.DependencyInjection;\n\n" +
        "var builder = WebApplication.CreateBuilder(args);\n" +
        "builder.AddMvc6();\n" +
        (hadOwin
            ? "// The OWIN startup code is gone; set up sign-in here, for example:\n" +
              "// builder.Services.AddAuthentication(\"Cookies\").AddCookie(\"Cookies\", o => o.LoginPath = \"/Account/Login\");\n" +
              "// In controllers, HttpContext.GetOwinContext().Authentication becomes HttpContext.AsAspNetCore()\n" +
              "// (using Microsoft.AspNetCore.SystemWebAdapters; and Microsoft.AspNetCore.Authentication): SignInAsync, SignOutAsync, ChallengeAsync.\n"
            : "") +
        "var app = builder.Build();\n" +
        (hadOwin ? "// app.UseAuthentication();\n" : "") +
        "app.UseMvc6();\n" +
        "app.Run();\n";

    static bool IsWebForms(string path)
    {
        var p = path.ToLowerInvariant();
        foreach (var ext in new[] { ".aspx", ".ascx", ".master", ".asmx" })
            if (p.EndsWith(ext) || p.Contains(ext + ".")) return true;
        return false;
    }

    static string Rel(string path) { var r = Path.GetRelativePath(Environment.CurrentDirectory, path); return r.StartsWith("..") ? path : r; }
}
