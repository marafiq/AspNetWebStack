# Replaces individual throwing members of the generated contract with real bodies, where the rest of the type stays a stub
# (e.g. PageParser is the Web Forms parser, but Web Pages sets one of its static switches at startup).
import re, sys, pathlib
gen = pathlib.Path("/home/user/work/mvc6/System.Web/Generated")
def prop(file, name, typ, static=True):
    p = gen / file; s = p.read_text(encoding="utf-8-sig")
    pat = re.compile(r"(public (?:static )?" + re.escape(typ) + r" " + name + r")\s*\{\s*get\s*\{[^}]*\}\s*set\s*\{[^}]*\}\s*\}", re.S)
    t, n = pat.subn(r"\1 { get; set; }", s)
    if n != 1: print("no match", file, name); return
    p.write_text(t, encoding="utf-8"); print("real:", file, name)
prop("System.Web.UI.PageParser.cs", "EnableLongStringsAsResources", "bool")
