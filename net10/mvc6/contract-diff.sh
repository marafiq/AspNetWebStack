#!/bin/bash
# Member-level contract diff: every public and protected member of the .NET Framework 4.8 System.Web family, on the types
# we ship, that our .NET 10 System.Web (with the assemblies it forwards to) does not have. Output: /tmp/mmissing.txt (+ names in /tmp/mmissing+.txt).
O=/home/user/work/mvc6/Mvc6.Host/bin/Release/net10.0
R=/root/.nuget/packages/microsoft.netframework.referenceassemblies.net48/1.0.3/build/.NETFramework/v4.8
P="dotnet /home/user/work/pktool/bin/Debug/net10.0/pktool.dll"
$P members+ $R/System.Web.dll $R/System.Web.Abstractions.dll $R/System.Web.Routing.dll $R/System.Web.ApplicationServices.dll | sort -u > /tmp/m48+.txt
cut -f1 /tmp/m48+.txt | sort -u > /tmp/m48.txt
$P members $O/System.Web.dll $O/Microsoft.AspNetCore.SystemWebAdapters.dll $O/Microsoft.AspNetCore.SystemWebAdapters.Abstractions.dll | sort -u > /tmp/mours.txt
grep "::type" /tmp/mours.txt | sed 's/::type.*//' | sort -u > /tmp/ourtypes.txt
grep "::type" /tmp/m48.txt | sed 's/::type.*//' | sort -u > /tmp/t48.txt
awk -F'::' 'NR==FNR{t[$1]=1;next} ($1 in t)' /tmp/ourtypes.txt /tmp/m48.txt | sort > /tmp/m48-common.txt
comm -23 /tmp/m48-common.txt /tmp/mours.txt > /tmp/mmissing.txt
awk -F'\t' 'NR==FNR{m[$1]=1;next} ($1 in m)' /tmp/mmissing.txt /tmp/m48+.txt > /tmp/mmissing+.txt
echo "4.8 types: $(wc -l < /tmp/t48.txt); ours: $(comm -12 /tmp/t48.txt /tmp/ourtypes.txt | wc -l); members missing on shipped types: $(wc -l < /tmp/mmissing.txt)"
