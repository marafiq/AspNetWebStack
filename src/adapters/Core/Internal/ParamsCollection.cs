using System;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.Primitives;

namespace Microsoft.AspNetCore.SystemWebAdapters.Internal;

internal class ParamsCollection : NoGetByIntNameValueCollection
{
    private readonly HttpRequestCore _request;

    public ParamsCollection(HttpRequestCore request)
    {
        _request = request;

        IsReadOnly = true;
    }

    // 4.8: Params is QueryString, Form, Cookies and ServerVariables added in that order into one collection, so a key in
    // several of them has all their values.
    public override string?[] AllKeys
    {
        get
        {
            var keys = new System.Collections.Generic.List<string>();
            var seen = new System.Collections.Generic.HashSet<string>(StringComparer.OrdinalIgnoreCase);
            void Add(System.Collections.Generic.IEnumerable<string> names)
            {
                foreach (var name in names)
                {
                    if (seen.Add(name))
                    {
                        keys.Add(name);
                    }
                }
            }

            Add(_request.Query.Keys);
            if (_request.HasFormContentType)
            {
                Add(_request.Form.Keys);
            }

            Add(_request.Cookies.Keys);
            if (_request.HttpContext.Features.Get<IServerVariablesFeature>() is IisServerVariablesFeature iis)
            {
                Add(iis.Names);
            }

            return keys.ToArray();
        }
    }

    public override int Count => AllKeys.Length;

    public override string? Get(string? name) => GetStringValues(name) is { Count: > 0 } result ? string.Join(",", (string?[])result!) : null;

    public override string[]? GetValues(string? name) => GetStringValues(name) is { Count: > 0 } result ? result.ToArray() : null;

    public override System.Collections.IEnumerator GetEnumerator() => AllKeys.GetEnumerator();

    private StringValues GetStringValues(string? key)
    {
        if (key is null)
        {
            return StringValues.Empty;
        }

        var values = StringValues.Empty;

        if (_request.Query.TryGetValue(key, out var query))
        {
            values = StringValues.Concat(values, query);
        }

        if (_request.HasFormContentType && _request.Form.TryGetValue(key, out var form))
        {
            values = StringValues.Concat(values, form);
        }

        if (_request.Cookies.TryGetValue(key, out var cookie))
        {
            values = StringValues.Concat(values, cookie);
        }

        if (_request.HttpContext.Features.Get<IServerVariablesFeature>() is { } serverVariables && serverVariables[key] is { } server)
        {
            values = StringValues.Concat(values, server);
        }

        return values;
    }
}
