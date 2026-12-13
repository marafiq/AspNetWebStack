# Test-side adjustments for running on Linux / .NET 10. Each one changes how a test compares, never product code.
import re
def patch(p, old, new):
    s=open(p,encoding='utf-8-sig').read(); assert old in s, (p, old[:60]); open(p,'w',encoding='utf-8').write(s.replace(old,new))
R='/home/user/work/mvc6/test/System.Web.Razor.Test/'
# 1. .NET's CodeDOM omits the "Runtime Version" comment line in the auto-generated header.
patch(R+'Utils/MiscUtils.cs','''            return Regex.Replace(s, @"Runtime Version:[\\d.]*", "Runtime Version:N.N.NNNNN.N");''','''            return Regex.Replace(s, @"(//|')\\s*Runtime Version:[\\dN.]*\\r?\\n", "");''')
# 2. Razor's code writer emits Environment.NewLine ("\\n" on Linux) between generated lines; compare line by line.
patch(R+'Generator/RazorCodeGeneratorTest.cs',"Assert.Equal(expectedOutput, textOutput);",'Assert.Equal(MiscUtils.StripRuntimeVersion(expectedOutput).Replace("\\r\\n", "\\n"), textOutput.Replace("\\r\\n", "\\n"));')
print("test fixes applied")

# 3. Test files left out on .NET 10. Each one tests 4.8 private internals by reflection, not the public contract.
EXCLUDE = {
    "System.Web.WebPages.Test": {
        "PreApplicationStartCodeTest.cs": "reads FormsAuthentication._LoginUrl and other private 4.8 fields by reflection",
    },
    "System.Web.Helpers.Test": {
        "ChartTest.cs": "the Chart helper is dropped: System.Web.DataVisualization does not exist on .NET 10",
    },
}
import os as _os
for proj, files in EXCLUDE.items():
    cp = _os.path.join("test", proj, proj + ".csproj")
    t = open(cp).read()
    for f in files:
        t = t.replace(f'    <Compile Include="{f}" />\n', "")
    open(cp, "w").write(t)

# 4. EF4's EntityObject stand-in for the MVC template tests.
cp = _os.path.join("test", "System.Web.Mvc.Test", "System.Web.Mvc.Test.csproj")
t = open(cp).read()
if "EntityObjectStandIn" not in t:
    t = t.replace("  </ItemGroup>", '    <Compile Include="../../test-net10/EntityObjectStandIn.cs" Link="Net10/EntityObjectStandIn.cs" />\n  </ItemGroup>', 1)
    open(cp, "w").write(t)

# 5. Test helpers and test code that use .NET Framework-only machinery, rewritten to the .NET 10 equivalent.
import re as _re
def _edit(path, fn):
    p = _os.path.join("test", path); t = open(p, encoding="utf-8-sig").read(); n = fn(t)
    if n == t: print("test-fixes: no change in", path)
    open(p, "w", encoding="utf-8").write(n)
# ThrowsHttpException was compiled out for .NET Core because it had no System.Web; ours has one.
_edit("Microsoft.TestCommon/ExceptionAssertions.cs", lambda t: _re.sub(r"#if !NETCOREAPP(\r?\n\s*/// <summary>\r?\n\s*/// Verifies that the code throws an HttpException)", r"#if true\1", t, count=1))
# Dynamic test assemblies saved to disk: .NET 9+ PersistedAssemblyBuilder replaces AssemblyBuilderAccess.Save.
def _mvchelper(t):
    t = _re.sub(r'AssemblyBuilder assemblyBuilder = AppDomain\.CurrentDomain\.DefineDynamicAssembly\(\s*new AssemblyName\("(\w+)"\),\s*AssemblyBuilderAccess\.Save\);',
                r'var assemblyBuilder = new PersistedAssemblyBuilder(new AssemblyName("\1"), typeof(object).Assembly);', t)
    t = _re.sub(r'DefineDynamicModule\(\s*"(\w+)", "\w+\.dll"\)', r'DefineDynamicModule("\1")', t)
    return t
_edit("System.Web.Mvc.Test/Test/MvcTestHelper.cs", _mvchelper)
# SimpleWorkerRequest (IIS worker plumbing) -> the public HttpContext(HttpRequest, HttpResponse) constructor.
_edit("System.Web.Mvc.Test/Test/HttpHandlerUtilTest.cs", lambda t: t.replace('new HttpContext(new SimpleWorkerRequest("/", "/", "Page", "Query", TextWriter.Null))', 'new HttpContext(new HttpRequest("Page", "http://localhost/Page", "Query"), new HttpResponse(TextWriter.Null))'))
# A Web API attribute used only as sample data: Web API is not part of this port.
_edit("System.Web.Mvc.Test/Test/GlobalFilterCollectionTest.cs", lambda t: _re.sub(r'\s*new object\[\] \{ new System\.Web\.Http\.AuthorizeAttribute\(\), \},', '', t))
# Legacy Code Access Security does not exist on .NET 10 (ServerInfo reports none).
def _cas(t):
    t = t.replace("var setup = new AppDomainSetup();", "AppDomainSetup setup = null;").replace('setup.SetCompatibilitySwitches(new[] { "NetFx40_LegacySecurityPolicy" });', "")
    t = _re.sub(r"\[Fact\](\r?\n\s*public void ServerInfoProducesLegacyCasForNonHomogenousAppDomain)", r'[Fact(Skip = "Legacy Code Access Security does not exist on .NET 10")]\1', t)
    return t
_edit("System.Web.Helpers.Test/ServerInfoTest.cs", _cas)

# 6. Test-runner and Moq behavior that .NET Framework supplied.
# Moq answers an unset GetCustomAttributes with object[]; the runtime's ParameterInfo returns Attribute[], which .NET's
# Attribute.GetCustomAttribute casts to (4.8 used "as" and got null). Set up the [Bind] lookup ReflectedParameterBindingInfo makes.
_edit("System.Web.Mvc.Test/Test/ReflectedParameterDescriptorTest.cs", lambda t: t.replace(
    "return new ReflectedParameterDescriptor(parameterInfo, new Mock<ActionDescriptor>().Object);",
    "if (parameterInfo is IMocked<ParameterInfo> mocked) mocked.Mock.Setup(pi => pi.GetCustomAttributes(typeof(BindAttribute), It.IsAny<bool>())).Returns(new BindAttribute[0]);\n            return new ReflectedParameterDescriptor(parameterInfo, new Mock<ActionDescriptor>().Object);"))
# The expected generated code still has the "Runtime Version" header line that fix 1 strips from the actual output; strip both.
_edit("System.Web.Razor.Test/Editor/RazorEditorParserTest.cs", lambda t: t.replace(
    "SimpleCSHTMLDocumentGenerated.ReadAllText(),", "MiscUtils.StripRuntimeVersion(SimpleCSHTMLDocumentGenerated.ReadAllText()),"))
# .NET Framework's runner made the test assembly's app.config the AppDomain's configuration file; on .NET the configuration
# file of the process is testhost.dll.config.
cp = _os.path.join("test", "System.Web.WebPages.Razor.Test", "System.Web.WebPages.Razor.Test.csproj")
t = open(cp).read()
if "testhost.dll.config" not in t:
    t = t.replace("  </ItemGroup>", '    <None Include="app.config" Link="testhost.dll.config" CopyToOutputDirectory="PreserveNewest" />\n  </ItemGroup>', 1)
    open(cp, "w").write(t)
# BuildProvider internals read by reflection: on .NET 10 the virtual path is kept as a string (4.8: System.Web.VirtualPath) and
# dynamically registered providers are in BuildProvider.Registered (4.8: s_dynamicallyRegisteredProviders).
_edit("System.Web.WebPages.Razor.Test/RazorBuildProviderTest.cs", lambda t: t.replace(
    'var vPath = typeof(BuildProvider).Assembly.GetType("System.Web.VirtualPath");',
    'var vPath = typeof(BuildProvider).Assembly.GetType("System.Web.VirtualPath");\n            if (vPath == null) return path;'))
_edit("System.Web.WebPages.Razor.Test/PreApplicationStartCodeTest.cs", lambda t: t.replace(
    'GetField("s_dynamicallyRegisteredProviders", BindingFlags.Static | BindingFlags.NonPublic)',
    'GetField("Registered", BindingFlags.Static | BindingFlags.NonPublic)'))
