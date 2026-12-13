# Generates .NET 10 test projects for MVC 5.3's own unit tests from AspNetWebStack's test .csproj file lists.
import os, re, shutil
srcT="/home/user/src/aspnetwebstack/test"; out="/home/user/work/mvc6/test"
os.makedirs(out,exist_ok=True)
pk='''    <PackageReference Include="Microsoft.NET.Test.Sdk" Version="17.14.1" />
    <PackageReference Include="xunit" Version="2.9.3" />
    <PackageReference Include="xunit.runner.visualstudio" Version="3.1.4" />
    <PackageReference Include="Moq" Version="4.21.0" />
    <PackageReference Include="Newtonsoft.Json" Version="13.0.4" />'''
common='''    <TargetFramework>net10.0</TargetFramework>
    <LangVersion>preview</LangVersion>
    <GenerateAssemblyInfo>false</GenerateAssemblyInfo>
    <Nullable>disable</Nullable>
    <IsPackable>false</IsPackable>
    <SignAssembly>true</SignAssembly>
    <PublicSign>true</PublicSign>
    <AssemblyOriginatorKeyFile>/home/user/src/aspnetwebstack/tools/35MSSharedLib1024.snk</AssemblyOriginatorKeyFile>
    <NoWarn>$(NoWarn);CS0618;CS1591;SYSLIB0011;SYSLIB0050;SYSLIB0051;CS8981;CS0436;CA2022;xUnit1013;xUnit1026;xUnit2013;NU1603;NU1608</NoWarn>
    <TreatWarningsAsErrors>false</TreatWarningsAsErrors>'''
# Shared test sources (../Common)
cm=os.path.join(out,"Common")
if os.path.exists(cm): shutil.rmtree(cm)
shutil.copytree(os.path.join(srcT,"Common"),cm)
# TestCommon
tc=os.path.join(out,"Microsoft.TestCommon")
if os.path.exists(tc): shutil.rmtree(tc)
shutil.copytree(os.path.join(srcT,"Microsoft.TestCommon"),tc,ignore=shutil.ignore_patterns("bin","obj","*.csproj"))
open(os.path.join(tc,"Microsoft.TestCommon.csproj"),"w").write(f'''<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
{common}
  </PropertyGroup>
  <ItemGroup>
    <Compile Remove="AppDomainUtils.cs;Microsoft/TestCommon/RuntimeEnvironment.cs;WebUtils.cs" />
    <Compile Include="../../test-net10/AppDomainUtils.cs;../../test-net10/WebUtils.cs;../../test-net10/NewLineAssert.cs;../../test-net10/RuntimeEnvironment.cs" Link="Net10/%(Filename)%(Extension)" />
    <PackageReference Include="Moq" Version="4.21.0" />
    <PackageReference Include="xunit.abstractions" Version="2.0.3" />
    <PackageReference Include="xunit.assert" Version="2.9.3" />
    <PackageReference Include="xunit.extensibility.core" Version="2.9.3" />
    <PackageReference Include="xunit.extensibility.execution" Version="2.9.3" />
    <ProjectReference Include="../../System.Web/System.Web.csproj" />
  </ItemGroup>
</Project>
''')
tests={"System.Web.Razor.Test":(["System.Web.Razor"],[],""),
 "System.Web.WebPages.Test":(["System.Web.Razor","System.Web.WebPages"],[],""),
 "System.Web.WebPages.Razor.Test":(["System.Web.Razor","System.Web.WebPages","System.Web.WebPages.Razor"],[],""),
 "System.Web.Helpers.Test":(["System.Web.WebPages","System.Web.Helpers"],[],""),
 "System.Web.Mvc.Test":(["System.Web.Razor","System.Web.WebPages","System.Web.WebPages.Razor","System.Web.Mvc"],["System.Web.Razor.Test"],"ASPNETMVC")}
for p,(deps,tdeps,define) in tests.items():
    sdir=os.path.join(srcT,p); d=os.path.join(out,p)
    if os.path.exists(d): shutil.rmtree(d)
    shutil.copytree(sdir,d,ignore=shutil.ignore_patterns("bin","obj"))
    text=open(os.path.join(sdir,p+".csproj"),encoding="utf-8-sig").read()
    root=re.search(r"<RootNamespace>([^<]*)",text).group(1)
    comp=[c.replace("\\","/") for c in re.findall(r'<Compile Include="([^"]+)"',text)]
    emb=[c.replace("\\","/") for c in re.findall(r'<EmbeddedResource Include="([^"]+)"',text)]
    os.remove(os.path.join(d,p+".csproj"))
    items="\n".join(f'    <Compile Include="{c}" />' for c in comp)
    items+="\n"+"\n".join(f'    <EmbeddedResource Include="{e}" />' for e in emb)
    refs="\n".join(f'    <ProjectReference Include="../../{x}/{x}.csproj" />' for x in deps)
    refs+="\n"+"\n".join(f'    <ProjectReference Include="../{x}/{x}.csproj" />' for x in tdeps+["Microsoft.TestCommon"])
    open(os.path.join(d,p+".csproj"),"w").write(f'''<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
{common}
    <RootNamespace>{root}</RootNamespace>
    <AssemblyName>{p}</AssemblyName>
    <EnableDefaultCompileItems>false</EnableDefaultCompileItems>
    <EnableDefaultEmbeddedResourceItems>false</EnableDefaultEmbeddedResourceItems>
    <DefineConstants>$(DefineConstants);{define}</DefineConstants>
  </PropertyGroup>
  <ItemGroup>
{items}
{pk}
    <Content Include="../../test-net10/xunit.runner.json" Link="xunit.runner.json" CopyToOutputDirectory="PreserveNewest" />
    <ProjectReference Include="../../System.Web/System.Web.csproj" />
{refs}
  </ItemGroup>
</Project>
''')
print("ok")
