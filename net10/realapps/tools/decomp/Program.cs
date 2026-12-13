using ICSharpCode.Decompiler; using ICSharpCode.Decompiler.CSharp; using ICSharpCode.Decompiler.TypeSystem;
// decomp <dll> [type full name]  : prints C# for one type, or the whole assembly.
var d = new CSharpDecompiler(args[0], new DecompilerSettings { ThrowOnAssemblyResolveErrors = false });
Console.WriteLine(args.Length > 1 ? d.DecompileTypeAsString(new FullTypeName(args[1])) : d.DecompileWholeModuleAsString());
