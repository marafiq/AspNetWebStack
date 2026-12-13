# Gives the Web Forms Page the few working members MVC's [OutputCache] relies on (it runs a tiny Page to apply cache settings,
# as 4.8 did): Control.ID, Dispose, FrameworkInitialize, Page.Context/Response/Request, ProcessRequest and InitOutputCache.
# The rest of Page stays as it is (Web Forms rendering is not ported).
import re, pathlib
G = pathlib.Path("/home/user/work/mvc6/System.Web/Generated")
T = "{ throw new global::System.PlatformNotSupportedException(); }"
def method(text, sig, body):
    old = sig + "\n" + T
    assert old in text, sig
    return text.replace(old, sig + "\n{ " + body + " }", 1)
def getset(text, sig, get, set_=None):
    old = sig + "\n\t{\n\t\tget\n" + T + ("\t\tset\n" + T if set_ is not None else "") + "\t}"
    assert old in text, sig
    new = sig + "\n\t{\n\t\tget { " + get + " }" + (" set { " + set_ + " }" if set_ is not None else "") + "\n\t}"
    return text.replace(old, new, 1)

p = G / "System.Web.UI.Control.cs"; s = p.read_text()
if "_net10Id" not in s:
    s = getset(s, "\tpublic virtual string ID", "return _net10Id;", "_net10Id = value;")
    s = method(s, "\tpublic virtual void Dispose()", "")
    s = s.replace("{\n", "{\n\tinternal string _net10Id;\n", 1)
    p.write_text(s)

p = G / "System.Web.UI.TemplateControl.cs"; s = p.read_text()
if "FrameworkInitialize()\n{ }" not in s:
    s = method(s, "\tprotected virtual void FrameworkInitialize()", "")
    p.write_text(s)

p = G / "System.Web.UI.Page.cs"; s = p.read_text()
if "_net10Context" not in s:
    s = getset(s, "\tpublic override string ID", "return base.ID;", "base.ID = value;")
    s = getset(s, "\tprotected internal override HttpContext Context", "return _net10Context ?? HttpContext.Current;")
    s = getset(s, "\tpublic HttpResponse Response", "return Context.Response;")
    s = getset(s, "\tpublic HttpRequest Request", "return Context.Request;")
    s = method(s, "\tprotected override void FrameworkInitialize()", "base.FrameworkInitialize();")
    s = method(s, "\tpublic virtual void ProcessRequest(HttpContext context)", "_net10Context = context; FrameworkInitialize();")
    s = method(s, "\tprotected virtual void InitOutputCache(int duration, string varyByHeader, string varyByCustom, OutputCacheLocation location, string varyByParam)",
               "InitOutputCache(duration, null, varyByHeader, varyByCustom, location, varyByParam);")
    s = method(s, "\tprotected virtual void InitOutputCache(int duration, string varyByContentEncoding, string varyByHeader, string varyByCustom, OutputCacheLocation location, string varyByParam)",
               "InitOutputCache(new OutputCacheParameters { Duration = duration, VaryByContentEncoding = varyByContentEncoding, VaryByHeader = varyByHeader, VaryByCustom = varyByCustom, Location = location, VaryByParam = varyByParam });")
    s = method(s, "\tprotected internal virtual void InitOutputCache(OutputCacheParameters cacheSettings)",
               "global::System.Web.Net10.OutputCacheSupport.Apply(Context, cacheSettings);")
    s = s.replace("{\n", "{\n\tinternal HttpContext _net10Context;\n", 1)
    p.write_text(s)
print("ok")
