# Mechanical source rules for APIs .NET 10 does not have. Applied to a copy of AspNetWebStack/src; MVC itself is not edited by hand.
import re, sys, pathlib
root = pathlib.Path(sys.argv[1]); n = 0
def rule(path, old, new, regex=False):
    global n; p = root / path; s = p.read_text(encoding="utf-8-sig"); t = re.sub(old, new, s) if regex else s.replace(old, new)
    if t == s: print("rule did not apply:", path, old[:40]); return
    p.write_text(t, encoding="utf-8"); n += 1
# 1. SHA256Cng is Windows-only; SHA256.Create() gives the same hash.
for f in ["System.Web.WebPages/Helpers/CryptoUtil.cs", "System.Web.Mvc/OutputCacheAttribute.cs"]:
    rule(f, r"SHA256Cng (\w+) = new SHA256Cng\(\)", r"SHA256 \1 = SHA256.Create()", True)
# 2. Binary serialization constructors: the adapters' HttpException has none (obsolete on .NET 10).
for f in ["System.Web.Mvc/Async/SynchronousOperationException.cs", "System.Web.WebPages/Mvc/HttpAntiForgeryException.cs"]:
    rule(f, r"\n\s*private \w+\(SerializationInfo info, StreamingContext context\)\s*: base\(info, context\)\s*\{\s*\}", "", True)
# 3. Browser override: build the capabilities from the user agent instead of a fake HttpWorkerRequest.
rule("System.Web.WebPages/BrowserHelpers.cs", "new HttpContext(new UserAgentWorkerRequest(userAgent)).Request.Browser", "Net10BrowserCapabilities.FromUserAgent(userAgent)")
# 4. No AppDomains on .NET 10: read assembly references in process with System.Reflection.Metadata (no load).
(root / "System.Web.WebPages.Deployment/AppDomainHelper.cs").write_text('''using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;

namespace System.Web.WebPages.Deployment
{
    // .NET 10 has no AppDomains. Same result as the 4.8 version: each bin assembly's references plus its own name, read from metadata.
    internal static class AppDomainHelper
    {
        public static IDictionary<string, IEnumerable<string>> GetBinAssemblyReferences(string appPath, string configPath)
        {
            string binDirectory = Path.Combine(appPath, "bin");
            if (!Directory.Exists(binDirectory)) return null;
            return Directory.EnumerateFiles(binDirectory, "*.dll").ToDictionary(p => p, p => (IEnumerable<string>)Read(p));
        }

        private static string[] Read(string path)
        {
            using var pe = new PEReader(File.OpenRead(path));
            var md = pe.GetMetadataReader();
            return md.AssemblyReferences.Select(h => md.GetAssemblyReference(h).GetAssemblyName().FullName)
                .Concat(new[] { md.GetAssemblyDefinition().GetAssemblyName().FullName }).ToArray();
        }
    }
}
''', encoding="utf-8"); n += 1
print(n, "rules applied")
