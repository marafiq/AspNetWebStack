using System.Collections.Generic;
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
