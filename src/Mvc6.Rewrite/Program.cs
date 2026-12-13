// mvc6rewrite <out dir> <list file>: for each .NET Framework library in the list that calls a member .NET 10 removed, writes a copy
// whose calls go to System.Web.Net10.FrameworkShims into <out dir>. Libraries that need nothing get no copy. Run by the Mvc6 package's build.
if (args.Length != 2) { Console.Error.WriteLine("usage: mvc6rewrite <out dir> <list file>"); return 2; }
var outDir = Path.GetFullPath(args[0]);
Directory.CreateDirectory(outDir);
var files = File.ReadAllLines(args[1]).Select(l => l.Trim()).Where(l => l.Length > 0 && File.Exists(l)).ToList();
var wanted = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
var self = File.GetLastWriteTimeUtc(typeof(BinLoader).Assembly.Location);
foreach (var file in files)
{
    if (!IsNetFramework(file) || !BinLoader.NeedsPatch(file)) continue;
    var target = Path.Combine(outDir, Path.GetFileName(file));
    wanted.Add(target);
    if (File.Exists(target) && File.GetLastWriteTimeUtc(target) >= File.GetLastWriteTimeUtc(file) && File.GetLastWriteTimeUtc(target) >= self) continue;
    try { BinLoader.Rewrite(Path.GetDirectoryName(file)!, file, target); }
    catch (Exception e)
    {
        // The rewrite is an improvement, never a requirement: the library is used unchanged, as before.
        wanted.Remove(target);
        Console.WriteLine($"warning MVC6001: {Path.GetFileName(file)} is used unchanged; it calls .NET Framework members .NET 10 removed and could not be rewritten: {e.GetType().Name}: {e.Message}");
    }
}
// Copies from an earlier build that are no longer needed go, so the build never picks up a stale one.
foreach (var f in Directory.EnumerateFiles(outDir, "*.dll").Where(f => !wanted.Contains(f)).ToList()) { File.Delete(f); File.Delete(Path.ChangeExtension(f, ".pdb")); }
return 0;

// Only .NET Framework builds (they reference mscorlib) can call the members .NET 10 removed; .NET 10 libraries are never touched.
static bool IsNetFramework(string file)
{
    try
    {
        using var pe = new System.Reflection.PortableExecutable.PEReader(File.OpenRead(file));
        if (!pe.HasMetadata) return false;
        var md = System.Reflection.Metadata.PEReaderExtensions.GetMetadataReader(pe);
        foreach (var h in md.AssemblyReferences)
            if (md.GetString(md.GetAssemblyReference(h).Name) == "mscorlib") return true;
        return false;
    }
    catch { return false; }
}
