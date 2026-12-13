# Generates the .NET 10 project files for the MVC 5.3 assemblies from AspNetWebStack's own .csproj file lists.
import os, re
src="/home/user/work/mvc6/src"; out="/home/user/work/mvc6"
projs={"System.Web.Razor":([], "ASPNETWEBPAGES"),"System.Web.WebPages.Deployment":([], "ASPNETWEBPAGES"),
 "System.Web.WebPages":(["System.Web.Razor","System.Web.WebPages.Deployment"],"ASPNETWEBPAGES"),
 "System.Web.Helpers":(["System.Web.WebPages"],"ASPNETWEBPAGES"),
 "System.Web.WebPages.Razor":(["System.Web.Razor","System.Web.WebPages"],"ASPNETWEBPAGES"),
 "System.Web.Mvc":(["System.Web.Razor","System.Web.WebPages","System.Web.WebPages.Razor"],"ASPNETMVC")}
extra={"System.Web.Helpers":'    <Compile Remove="'+src+'/System.Web.Helpers/Chart/**" />\n    <PackageReference Include="System.Drawing.Common" Version="10.0.0" />'}
for p,(deps,define) in projs.items():
    pdir=os.path.join(src,p); text=open(os.path.join(pdir,p+".csproj"),encoding="utf-8-sig").read()
    links=[l.replace("\\","/") for l in re.findall(r'Compile Include="(\.\.[^"]+)"',text) if "GlobalSuppressions" not in l]
    items="\n".join(f'    <Compile Include="{os.path.normpath(os.path.join(pdir,l))}" Link="Linked/{os.path.basename(l)}" />' for l in links)
    # Shared resources linked from outside the project folder (e.g. ../CommonResources.resx), under the same Link path as the original.
    for inc,link in re.findall(r'<EmbeddedResource Include="(\.\.[^"]+)">\s*<Link>([^<]+)</Link>',text):
        items+=f'\n    <EmbeddedResource Include="{os.path.normpath(os.path.join(pdir,inc.replace(chr(92),"/")))}" Link="{link.replace(chr(92),"/")}" />'

    refs="\n".join(f'    <ProjectReference Include="../{d}/{d}.csproj" />' for d in deps)
    os.makedirs(os.path.join(out,p),exist_ok=True)
    open(os.path.join(out,p,p+".csproj"),"w").write(f'''<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <AssemblyName>{p}</AssemblyName>
    <RootNamespace>{p}</RootNamespace>
    <LangVersion>preview</LangVersion>
    <EnableDefaultCompileItems>false</EnableDefaultCompileItems>
    <EnableDefaultEmbeddedResourceItems>false</EnableDefaultEmbeddedResourceItems>
    <GenerateAssemblyInfo>false</GenerateAssemblyInfo>
    <Nullable>disable</Nullable>
    <DefineConstants>$(DefineConstants);{define}</DefineConstants>
    <SignAssembly>true</SignAssembly>
    <PublicSign>true</PublicSign>
    <AssemblyOriginatorKeyFile>/home/user/src/aspnetwebstack/tools/35MSSharedLib1024.snk</AssemblyOriginatorKeyFile>
    <NoWarn>$(NoWarn);CS0618;CS1591;SYSLIB0011;SYSLIB0050;SYSLIB0051;CS8981;CS0436;CA2022</NoWarn>
  </PropertyGroup>
  <ItemGroup>
    <Compile Include="{pdir}/**/*.cs" Exclude="{pdir}/obj/**;{pdir}/bin/**" />
{items}
    <EmbeddedResource Include="{pdir}/**/*.resx" />
{extra.get(p,"")}
    <ProjectReference Include="../System.Web/System.Web.csproj" />
    <ProjectReference Include="../System.Data.Linq/System.Data.Linq.csproj" />
{refs}
  </ItemGroup>
</Project>
''')
print("ok")
