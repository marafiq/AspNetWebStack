// HttpServerUtility members from System.Web 4.8 that the adapters did not have, found by the member-level contract diff.
#nullable disable
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.AspNetCore.SystemWebAdapters;

namespace System.Web;

public partial class HttpServerUtility
{
    // 4.8's default executionTimeout is 110 seconds.
    private int _scriptTimeout = 110;

    public int ScriptTimeout
    {
        get => _scriptTimeout;
        set
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(value);
            _scriptTimeout = value;
        }
    }

    // ProgIDs are COM; .NET 10 resolves them on Windows only.
    public object CreateObject(string progID)
    {
        Type type = null;
        try
        {
            type = OperatingSystem.IsWindows() ? Type.GetTypeFromProgID(progID) : null;
        }
        catch
        {
        }

        if (type is null)
        {
            throw new HttpException($"Server.CreateObject failed: the ProgID '{progID}' could not be found.");
        }

        return Activator.CreateInstance(type);
    }

    public object CreateObject(Type type) => Activator.CreateInstance(type);

    public object CreateObjectFromClsid(string clsid)
    {
        var guid = new Guid(clsid);
        var type = OperatingSystem.IsWindows() ? Type.GetTypeFromCLSID(guid) : null;
        if (type is null)
        {
            throw new HttpException($"Server.CreateObject failed: the class '{clsid}' could not be found.");
        }

        return Activator.CreateInstance(type);
    }

    public string HtmlDecode(string s) => HttpServerEncoderHook.Hook is { } h ? h.HtmlDecode(s) : HttpUtility.HtmlDecode(s);

    public void HtmlDecode(string s, TextWriter output)
    {
        if (HttpServerEncoderHook.Hook is { } h) h.HtmlDecode(s, output);
        else HttpUtility.HtmlDecode(s, output);
    }

    public string HtmlEncode(string s) => HttpServerEncoderHook.Hook is { } h ? h.HtmlEncode(s) : HttpUtility.HtmlEncode(s);

    public void HtmlEncode(string s, TextWriter output)
    {
        if (HttpServerEncoderHook.Hook is { } h) h.HtmlEncode(s, output);
        else HttpUtility.HtmlEncode(s, output);
    }

    // 4.8 decodes and encodes with the response's ContentEncoding.
    public string UrlDecode(string s) => HttpUtility.UrlDecode(s, _context.AsSystemWeb().Response.ContentEncoding);

    public void UrlDecode(string s, TextWriter output)
    {
        if (s is not null)
        {
            output.Write(UrlDecode(s));
        }
    }

    public string UrlEncode(string s) => HttpServerEncoderHook.Hook is { } h
        ? h.UrlEncode(s, _context.AsSystemWeb().Response.ContentEncoding)
        : HttpUtility.UrlEncode(s, _context.AsSystemWeb().Response.ContentEncoding);

    public void UrlEncode(string s, TextWriter output)
    {
        if (s is not null)
        {
            output.Write(UrlEncode(s));
        }
    }

    public string UrlPathEncode(string s) => HttpServerEncoderHook.Hook is { } h ? h.UrlPathEncode(s) : HttpUtility.UrlPathEncode(s);

    public void Transfer(IHttpHandler handler, bool preserveForm)
    {
        Execute(handler, null, preserveForm);
        _context.AsSystemWeb().Response.End();
    }
}
