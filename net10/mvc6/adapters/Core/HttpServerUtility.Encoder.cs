// 4.8 routes HttpServerUtility's HTML and URL encoding through System.Web.Util.HttpEncoder.Current (<httpRuntime encoderType>).
// HttpEncoder lives in System.Web, which sets Hook from a module initializer; without it the methods use .NET's HttpUtility.
#nullable disable
using System.IO;
using System.Text;

namespace System.Web;

internal abstract class HttpServerEncoderHook
{
    internal static HttpServerEncoderHook Hook;

    internal abstract string HtmlEncode(string s);
    internal abstract void HtmlEncode(string s, TextWriter output);
    internal abstract string HtmlDecode(string s);
    internal abstract void HtmlDecode(string s, TextWriter output);
    internal abstract string UrlEncode(string s, Encoding e);
    internal abstract string UrlPathEncode(string s);
}
