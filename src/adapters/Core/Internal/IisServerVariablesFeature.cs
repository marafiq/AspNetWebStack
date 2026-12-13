// Request.ServerVariables on Kestrel: the variables IIS gave a 4.8 app in integrated mode, computed from the request on first read.
// Values an app sets win over computed ones, as in 4.8 (which let modules set server variables).
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;

namespace Microsoft.AspNetCore.SystemWebAdapters.Internal;

internal sealed class IisServerVariablesFeature(HttpContext context, string applicationPhysicalPath) : IServerVariablesFeature
{
    static readonly string[] Fixed =
    {
        "ALL_HTTP", "ALL_RAW", "APPL_MD_PATH", "APPL_PHYSICAL_PATH", "AUTH_TYPE", "AUTH_USER", "AUTH_PASSWORD", "LOGON_USER", "REMOTE_USER",
        "CERT_COOKIE", "CERT_FLAGS", "CERT_ISSUER", "CERT_KEYSIZE", "CERT_SECRETKEYSIZE", "CERT_SERIALNUMBER", "CERT_SERVER_ISSUER",
        "CERT_SERVER_SUBJECT", "CERT_SUBJECT", "CONTENT_LENGTH", "CONTENT_TYPE", "GATEWAY_INTERFACE", "HTTPS", "HTTPS_KEYSIZE",
        "HTTPS_SECRETKEYSIZE", "HTTPS_SERVER_ISSUER", "HTTPS_SERVER_SUBJECT", "INSTANCE_ID", "INSTANCE_META_PATH", "LOCAL_ADDR", "PATH_INFO",
        "PATH_TRANSLATED", "QUERY_STRING", "REMOTE_ADDR", "REMOTE_HOST", "REMOTE_PORT", "REQUEST_METHOD", "SCRIPT_NAME", "SERVER_NAME",
        "SERVER_PORT", "SERVER_PORT_SECURE", "SERVER_PROTOCOL", "SERVER_SOFTWARE", "URL",
    };

    Dictionary<string, string?>? _set;

    static string HeaderVar(string header) => "HTTP_" + header.ToUpperInvariant().Replace('-', '_');

    public IEnumerable<string> Names
    {
        get
        {
            var names = new List<string>(Fixed);
            names.AddRange(context.Request.Headers.Keys.Select(HeaderVar));
            if (_set != null) foreach (var k in _set.Keys) if (!names.Contains(k, StringComparer.OrdinalIgnoreCase) && _set[k] != null) names.Add(k);
            return names;
        }
    }

    public string? this[string variableName]
    {
        get
        {
            if (_set != null && _set.TryGetValue(variableName, out var v)) return v;
            return Compute(variableName.ToUpperInvariant());
        }
        set => (_set ??= new(StringComparer.OrdinalIgnoreCase))[variableName] = value;
    }

    string? Compute(string name)
    {
        var req = context.Request;
        var conn = context.Connection;
        var user = context.User?.Identity is { IsAuthenticated: true } id ? id : null;
        var path = req.PathBase.Add(req.Path).Value ?? "/";
        switch (name)
        {
            case "ALL_HTTP":
                var sb = new StringBuilder();
                foreach (var h in req.Headers) sb.Append(HeaderVar(h.Key)).Append(':').Append(h.Value.ToString()).Append("\r\n");
                return sb.ToString();
            case "ALL_RAW":
                var raw = new StringBuilder();
                foreach (var h in req.Headers) raw.Append(h.Key).Append(": ").Append(h.Value.ToString()).Append("\r\n");
                return raw.ToString();
            case "APPL_MD_PATH": return "/LM/W3SVC/1/ROOT";
            case "APPL_PHYSICAL_PATH": return applicationPhysicalPath;
            case "AUTH_TYPE": return user?.AuthenticationType ?? "";
            case "AUTH_USER": case "LOGON_USER": case "REMOTE_USER": return user?.Name ?? "";
            case "AUTH_PASSWORD": return "";
            case "CERT_COOKIE": case "CERT_ISSUER": case "CERT_SERIALNUMBER": case "CERT_SUBJECT":
                var cert = conn.ClientCertificate;
                if (cert == null) return "";
                return name switch { "CERT_ISSUER" => cert.Issuer, "CERT_SERIALNUMBER" => cert.SerialNumber, "CERT_SUBJECT" => cert.Subject, _ => cert.Thumbprint };
            case "CERT_FLAGS": return conn.ClientCertificate != null ? "1" : "";
            case "CERT_KEYSIZE": case "CERT_SECRETKEYSIZE": case "HTTPS_KEYSIZE": case "HTTPS_SECRETKEYSIZE":
            case "CERT_SERVER_ISSUER": case "CERT_SERVER_SUBJECT": case "HTTPS_SERVER_ISSUER": case "HTTPS_SERVER_SUBJECT": return "";
            case "CONTENT_LENGTH": return (req.ContentLength ?? 0).ToString(System.Globalization.CultureInfo.InvariantCulture);
            case "CONTENT_TYPE": return req.ContentType ?? "";
            case "GATEWAY_INTERFACE": return "CGI/1.1";
            case "HTTPS": return req.IsHttps ? "on" : "off";
            case "SERVER_PORT_SECURE": return req.IsHttps ? "1" : "0";
            case "INSTANCE_ID": return "1";
            case "INSTANCE_META_PATH": return "/LM/W3SVC/1";
            case "LOCAL_ADDR": return conn.LocalIpAddress?.ToString() ?? "127.0.0.1";
            case "REMOTE_ADDR": case "REMOTE_HOST": return conn.RemoteIpAddress?.ToString() ?? "127.0.0.1";
            case "REMOTE_PORT": return conn.RemotePort.ToString(System.Globalization.CultureInfo.InvariantCulture);
            case "PATH_INFO": case "URL": case "SCRIPT_NAME": return path;
            case "PATH_TRANSLATED":
                return System.IO.Path.Combine(applicationPhysicalPath, (req.Path.Value ?? "/").TrimStart('/').Replace('/', System.IO.Path.DirectorySeparatorChar));
            case "QUERY_STRING": return req.QueryString.HasValue ? req.QueryString.Value!.Substring(1) : "";
            case "REQUEST_METHOD": return req.Method;
            case "SERVER_NAME": return req.Host.Host;
            case "SERVER_PORT": return (conn.LocalPort != 0 ? conn.LocalPort : req.Host.Port ?? (req.IsHttps ? 443 : 80)).ToString(System.Globalization.CultureInfo.InvariantCulture);
            case "SERVER_PROTOCOL": return req.Protocol;
            case "SERVER_SOFTWARE": return "Kestrel";
            case "HTTP_URL": return path + req.QueryString.Value;
        }
        if (name.StartsWith("HTTP_", StringComparison.Ordinal))
        {
            foreach (var h in req.Headers)
                if (string.Equals(HeaderVar(h.Key), name, StringComparison.Ordinal)) return h.Value.ToString();
        }
        return null;
    }
}
