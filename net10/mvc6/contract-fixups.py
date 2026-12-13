# Post-generation rules for the System.Web contract: strip what the 4.8 reference assemblies show but no public code can use.
import re, glob, sys
internal_ifaces = ["IAssemblyDependencyParser", "INonBindingContainer"]
internal_ns = ["System.Web.Management", "System.Web.Security.Cryptography"]
for f in glob.glob(sys.argv[1] + "/*.cs"):
    s = open(f).read(); o = s
    for ns in internal_ns: s = s.replace(f"using {ns};\n", "")
    for i in internal_ifaces: s = re.sub(r",\s*" + i + r"\b", "", s); s = re.sub(r"\b" + i + r",\s*", "", s)
    s = re.sub(r"\n\tinternal [A-Za-z]+\([^)]*\)\n\{ throw new global::System.PlatformNotSupportedException\(\); \}", "", s)
    if s != o: open(f, "w").write(s); print("fixed", f.split("/")[-1])
