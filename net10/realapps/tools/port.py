#!/usr/bin/env python3
# Builds an unchanged classic (non-SDK) MVC 5 web project for net48 on Linux: restores its packages.config from nuget.org
# into a shared cache, writes an SDK-style net48 project next to it with the same sources and references, and builds bin\.
import sys, os, re, zipfile, urllib.request, subprocess, xml.etree.ElementTree as ET
CACHE = '/home/user/work/realapps/packages'
NS = '{http://schemas.microsoft.com/developer/msbuild/2003}'
def fetch(pid, ver):
    d = os.path.join(CACHE, f'{pid}.{ver}')
    if os.path.isdir(d): return d
    vs = [ver]; v = ver.split('.')
    while len(v) > 3 and v[-1] == '0': v = v[:-1]; vs.append('.'.join(v))
    p = ver.split('.')
    while len(p) < 3: p.append('0')
    vs.append('.'.join(p))
    for vv in vs:
        url = f'https://api.nuget.org/v3-flatcontainer/{pid.lower()}/{vv.lower()}/{pid.lower()}.{vv.lower()}.nupkg'
        try:
            data = urllib.request.urlopen(url, timeout=120).read()
        except Exception: continue
        tmp = f'{d}.{os.getpid()}.zip'; open(tmp, 'wb').write(data)
        tdir = f'{d}.{os.getpid()}.tmp'
        zipfile.ZipFile(tmp).extractall(tdir); os.remove(tmp)
        try: os.rename(tdir, d)
        except OSError: subprocess.run(['rm', '-rf', tdir])
        return d
    print(f'  ! package not found: {pid} {ver}'); return None
def main(csproj):
    pdir = os.path.dirname(os.path.abspath(csproj))
    t = ET.parse(csproj).getroot()
    pc = os.path.join(pdir, 'packages.config')
    pcver = {}
    if os.path.exists(pc):
        for p in ET.parse(pc).getroot():
            fetch(p.get('id'), p.get('version'))
            pcver[p.get('id').lower()] = p.get('version')
    refs, comps, projrefs = [], [], []
    for r in t.iter(NS + 'Reference'):
        inc = r.get('Include'); name = inc.split(',')[0].strip()
        hp = r.find(NS + 'HintPath')
        if hp is not None and 'packages' in hp.text.replace('\\', '/').lower():
            rel = re.split(r'packages[\\/]', hp.text, flags=re.I)[-1].replace('\\', '/')
            pkgdir, rest = rel.split('/', 1)
            path = os.path.join(CACHE, pkgdir, rest)
            if not os.path.exists(path):
                # package folder name may carry a different version spelling; match case-insensitively
                cand = [x for x in os.listdir(CACHE) if x.lower() == pkgdir.lower()]
                if cand: path = os.path.join(CACHE, cand[0], rest)
            if not os.path.exists(path):
                # The project's HintPath names a version packages.config doesn't restore: take the restored version of the same
                # package, the best .NET Framework lib folder (net4x newest first, then net35/net20, portable last).
                pkgid = re.sub(r'(\.\d+)+(-[^/]*)?$', '', pkgdir).lower()
                ver = pcver.get(pkgid)
                dll = rest.split('/')[-1]
                def rank(h):
                    tfm = h.split('/lib/')[1].split('/')[0].lower()
                    m = re.match(r'net(\d+)$', tfm)
                    return (0, -int(m.group(1).ljust(3, '0'))) if m and m.group(1).startswith('4') else (1, 0) if m else (2, 0) if 'portable' in tfm and 'net4' in tfm else (3, 0)
                hits = []
                if ver:
                    d = os.path.join(CACHE, f'{pkgid}.{ver}')
                    cand = [x for x in os.listdir(CACHE) if x.lower() == f'{pkgid}.{ver}'.lower()]
                    if cand:
                        hits = subprocess.run(['find', os.path.join(CACHE, cand[0]), '-iname', dll], capture_output=True, text=True).stdout.split('\n')
                if not [h for h in hits if h]:
                    hits = subprocess.run(['find', CACHE, '-ipath', f'*{dll}'], capture_output=True, text=True).stdout.split('\n')
                hits = sorted([h for h in hits if h and '/lib/' in h], key=rank)
                path = hits[0] if hits else path
            refs.append((name, path))
        elif hp is not None and os.path.exists(os.path.join(pdir, hp.text.replace('\\', '/'))):
            refs.append((name, os.path.join(pdir, hp.text.replace('\\', '/'))))
        else:
            refs.append((name, None))
    for c in t.iter(NS + 'Compile'):
        comps.append(c.get('Include').replace('\\', '/'))
    for p in t.iter(NS + 'ProjectReference'):
        projrefs.append(p.get('Include').replace('\\', '/'))
    out = ['<Project Sdk="Microsoft.NET.Sdk">', '  <!-- Generated on Linux from the unchanged classic project; builds the same sources for net48 into bin\\. -->',
           '  <PropertyGroup><TargetFramework>net48</TargetFramework><OutputPath>bin\\</OutputPath><AppendTargetFrameworkToOutputPath>false</AppendTargetFrameworkToOutputPath>',
           '  <EnableDefaultItems>false</EnableDefaultItems><LangVersion>latest</LangVersion><Nullable>disable</Nullable><GenerateAssemblyInfo>false</GenerateAssemblyInfo><NoWarn>$(NoWarn);CS0618;CS1591;MSB3277;MSB3243</NoWarn>',
           '  <AssemblyName>%s</AssemblyName><RootNamespace>%s</RootNamespace><ProduceReferenceAssembly>false</ProduceReferenceAssembly></PropertyGroup>' % (
               (t.find(f'.//{NS}AssemblyName').text if t.find(f'.//{NS}AssemblyName') is not None else os.path.basename(pdir)),
               (t.find(f'.//{NS}RootNamespace').text if t.find(f'.//{NS}RootNamespace') is not None else os.path.basename(pdir))),
           '  <ItemGroup>']
    for c in comps: out.append(f'    <Compile Include="{c}" />')
    for n, p in refs:
        if p: out.append(f'    <Reference Include="{n}"><HintPath>{p.replace("%", "%25")}</HintPath><Private>true</Private></Reference>')
        else: out.append(f'    <Reference Include="{n}" />')
    for pr in projrefs:
        out.append(f'    <ProjectReference Include="{os.path.join(os.path.dirname(pr), "mvc6build.csproj")}" />')
    out += ['  </ItemGroup>', '</Project>']
    open(os.path.join(pdir, 'mvc6build.csproj'), 'w').write('\n'.join(out))
    for pr in projrefs:
        main(os.path.join(pdir, pr))
if __name__ == '__main__':
    main(sys.argv[1])
