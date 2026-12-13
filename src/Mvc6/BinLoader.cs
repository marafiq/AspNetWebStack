// Loads the app's bin folder the way 4.8 did, with one addition: a library compiled for .NET Framework that calls a member
// whose .NET 10 behavior differs in a hosted app is loaded from a rewritten copy (like 4.8's shadow copy under
// Temporary ASP.NET Files) whose calls go to System.Web.Net10.FrameworkShims instead. The original file is never changed.
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Runtime.Loader;
using Mono.Cecil;
using Mono.Cecil.Cil;

internal static class BinLoader
{
    // "Declaring type::member" -> shim method name in System.Web.Net10.FrameworkShims (first argument is the instance).
    static readonly Dictionary<string, string> Patches = new()
    {
        ["System.AppDomain::get_RelativeSearchPath"] = "AppDomain_get_RelativeSearchPath",
        ["System.AppDomain::get_ShadowCopyFiles"] = "AppDomain_get_ShadowCopyFiles",
        ["System.AppDomain::get_Evidence"] = "AppDomain_get_Evidence",
        ["System.AppDomainSetup::get_ShadowCopyFiles"] = "AppDomainSetup_get_ShadowCopyFiles",
        ["System.AppDomainSetup::get_PrivateBinPath"] = "AppDomainSetup_get_PrivateBinPath",
        ["System.AppDomainSetup::get_PrivateBinPathProbe"] = "AppDomainSetup_get_PrivateBinPathProbe",
        ["System.AppDomainSetup::get_ConfigurationFile"] = "AppDomainSetup_get_ConfigurationFile",
        ["System.AppDomainSetup::get_ApplicationName"] = "AppDomainSetup_get_ApplicationName",
        ["System.AppDomainSetup::get_CachePath"] = "AppDomainSetup_get_CachePath",
        ["System.AppDomainSetup::get_DynamicBase"] = "AppDomainSetup_get_DynamicBase",
        ["System.AppDomainSetup::get_ShadowCopyDirectories"] = "AppDomainSetup_get_ShadowCopyDirectories",
        // Static members: the arguments are passed through unchanged.
        // "/N" keys match only the overload with N parameters.
        ["System.AppDomain::CreateDomain/1"] = "AppDomain_CreateDomain",
        ["System.AppDomain::CreateDomain/2"] = "AppDomain_CreateDomain",
        ["System.AppDomain::CreateDomain/3"] = "AppDomain_CreateDomain",
        ["System.AppDomain::CreateDomain/5"] = "AppDomain_CreateDomain",
        ["System.AppDomain::Unload"] = "AppDomain_Unload",

        ["System.Runtime.Remoting.Messaging.CallContext::LogicalGetData"] = "CallContext_LogicalGetData",
        ["System.Runtime.Remoting.Messaging.CallContext::LogicalSetData"] = "CallContext_LogicalSetData",
        ["System.Runtime.Remoting.Messaging.CallContext::GetData"] = "CallContext_GetData",
        ["System.Runtime.Remoting.Messaging.CallContext::SetData"] = "CallContext_SetData",
        ["System.Runtime.Remoting.Messaging.CallContext::FreeNamedDataSlot"] = "CallContext_FreeNamedDataSlot",
        ["System.Runtime.Remoting.Messaging.CallContext::get_HostContext"] = "CallContext_get_HostContext",
        ["System.Runtime.Remoting.Messaging.CallContext::set_HostContext"] = "CallContext_set_HostContext",
    };

    static string ShadowRoot(string bin) =>
        Path.Combine(Path.GetTempPath(), "mvc6-shadow", Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(bin)))[..16]);

    // Returns the file to load for a bin assembly: the original, or a rewritten copy when it calls a patched member.
    public static string PathToLoad(string bin, string file)
    {
        if (!NeedsPatch(file)) return file;
        var shadowDir = ShadowRoot(bin);
        Directory.CreateDirectory(shadowDir);
        var target = Path.Combine(shadowDir, Path.GetFileName(file));
        // A cached copy is reused only while it is newer than the original and than the host and shims that made it.
        if (File.Exists(target) && File.GetLastWriteTimeUtc(target) >= Max(File.GetLastWriteTimeUtc(file), HostStamp)) return target;
        try
        {
            Rewrite(bin, file, target);
            return target;
        }
        catch (Exception e)
        {
            // The rewrite is an improvement, never a requirement: load the original as 4.8 would and say why.
            Console.Error.WriteLine($"mvc6host: {Path.GetFileName(file)} loaded unchanged; rewrite failed: {e.GetType().Name}: {e.Message}");
            try { File.Delete(target); } catch { }
            return file;
        }
    }

    static readonly DateTime HostStamp = Max(File.GetLastWriteTimeUtc(typeof(BinLoader).Assembly.Location), File.GetLastWriteTimeUtc(typeof(System.Web.Net10.FrameworkShims).Assembly.Location));

    static DateTime Max(DateTime a, DateTime b) => a > b ? a : b;

    sealed class TolerantResolver : DefaultAssemblyResolver
    {
        public override Mono.Cecil.AssemblyDefinition Resolve(AssemblyNameReference name)
        {
            try { return base.Resolve(name); }
            catch (AssemblyResolutionException) { return null; }
        }
    }

    internal static void Rewrite(string bin, string file, string target)
    {
        using var resolver = new TolerantResolver();
        resolver.AddSearchDirectory(bin);
        resolver.AddSearchDirectory(Path.GetDirectoryName(typeof(object).Assembly.Location));
        resolver.AddSearchDirectory(AppContext.GetData("MVC6_HOST_DIR") as string ?? Path.GetDirectoryName(typeof(BinLoader).Assembly.Location));
        var tmp = target + "." + Environment.ProcessId + ".tmp";
        var portablePdb = IsPortablePdb(Path.ChangeExtension(file, ".pdb"));
        using (var module = Mono.Cecil.ModuleDefinition.ReadModule(file, new ReaderParameters { AssemblyResolver = resolver, ReadSymbols = portablePdb, SymbolReaderProvider = portablePdb ? new Mono.Cecil.Cil.PortablePdbReaderProvider() : null, ReadingMode = ReadingMode.Deferred }))
        {
            var shims = module.ImportReference(typeof(System.Web.Net10.FrameworkShims));
            int count = 0;
            foreach (Mono.Cecil.TypeDefinition type in module.GetTypes())
                foreach (var method in type.Methods.Where(m => m.HasBody))
                    foreach (var ins in method.Body.Instructions)
                    {
                        if ((ins.OpCode != OpCodes.Call && ins.OpCode != OpCodes.Callvirt) || ins.Operand is not MethodReference mr) continue;
                        var key = mr.DeclaringType.FullName + "::" + mr.Name;
                        if (!Patches.TryGetValue(key + "/" + mr.Parameters.Count, out var shim) && !Patches.TryGetValue(key, out shim)) continue;
                        // Instance members get the instance as the shim's first argument; overloads are told apart by their parameter count.
                        var arity = mr.Parameters.Count + (mr.HasThis ? 1 : 0);
                        var shimMethod = typeof(System.Web.Net10.FrameworkShims).GetMethods().FirstOrDefault(m => m.Name == shim && m.GetParameters().Length == arity);
                        if (shimMethod == null) continue;
                        ins.OpCode = OpCodes.Call;
                        ins.Operand = module.ImportReference(shimMethod);
                        count++;
                    }
            module.Write(tmp, new WriterParameters { WriteSymbols = module.HasSymbols, SymbolWriterProvider = module.HasSymbols ? new Mono.Cecil.Cil.PortablePdbWriterProvider() : null });
            Console.Error.WriteLine($"mvc6host: {Path.GetFileName(file)}: {count} call(s) redirected to System.Web.Net10.FrameworkShims ({target})");
        }
        File.Move(tmp, target, overwrite: true);
        var pdb = Path.ChangeExtension(tmp, ".pdb");
        if (File.Exists(pdb)) File.Move(pdb, Path.ChangeExtension(target, ".pdb"), overwrite: true);
    }

    // Windows (native) PDBs, which older packages ship, can only be written through COM on Windows; those libraries are rewritten without symbols.
    static bool IsPortablePdb(string pdb)
    {
        try
        {
            if (!File.Exists(pdb)) return false;
            using var f = File.OpenRead(pdb);
            Span<byte> magic = stackalloc byte[4];
            return f.Read(magic) == 4 && magic[0] == (byte)'B' && magic[1] == (byte)'S' && magic[2] == (byte)'J' && magic[3] == (byte)'B';
        }
        catch { return false; }
    }

    // Cheap check with System.Reflection.Metadata: does the assembly reference any patched member at all?
    static readonly HashSet<string> PatchedNames = Patches.Keys.Select(k => k.Split('/')[0]).ToHashSet();

    internal static bool NeedsPatch(string file)
    {
        try
        {
            using var pe = new PEReader(File.OpenRead(file));
            if (!pe.HasMetadata) return false;
            var md = pe.GetMetadataReader();
            foreach (var h in md.MemberReferences)
            {
                var mr = md.GetMemberReference(h);
                if (mr.Parent.Kind != HandleKind.TypeReference) continue;
                var tr = md.GetTypeReference((TypeReferenceHandle)mr.Parent);
                var key = md.GetString(tr.Namespace) + "." + md.GetString(tr.Name) + "::" + md.GetString(mr.Name);
                if (PatchedNames.Contains(key)) return true;
            }
        }
        catch (BadImageFormatException) { }
        return false;
    }
}
