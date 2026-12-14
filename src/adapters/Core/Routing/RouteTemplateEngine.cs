namespace System.Web.Routing {
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using System.Text;
    using System.Threading;
    using Microsoft.AspNetCore.Http;
    using Microsoft.AspNetCore.Routing;
    using Microsoft.AspNetCore.Routing.Patterns;
    using Microsoft.AspNetCore.Routing.Template;
    using CoreValues = Microsoft.AspNetCore.Routing.RouteValueDictionary;

    // A Route's URL template on .NET 10 routing: RoutePatternFactory parses it and TemplateMatcher matches request paths.
    // System.Web.Routing keeps only its public API on top of this.
    internal sealed class RouteTemplateEngine {
        private readonly RouteTemplate _template;
        private readonly HashSet<string> _parameterNames;
        private readonly RoutePatternParameterPart[] _parameters;
        private Snapshot? _matcher;

        private RouteTemplateEngine(RoutePattern pattern) {
            Pattern = pattern;
            _template = new RouteTemplate(pattern);
            _parameters = pattern.PathSegments.SelectMany(s => s.Parts).OfType<RoutePatternParameterPart>().ToArray();
            _parameterNames = new HashSet<string>(_parameters.Select(p => p.Name), StringComparer.OrdinalIgnoreCase);
        }

        public RoutePattern Pattern { get; }

        public static RouteTemplateEngine Parse(string? routeUrl) {
            routeUrl ??= String.Empty;
            // The template syntax System.Web.Routing defined: no leading '/' or '~', no '?', and parameters are plain names.
            if (routeUrl.StartsWith('~') || routeUrl.StartsWith('/') || routeUrl.Contains('?')) {
                throw new ArgumentException(SR.GetString(SR.Route_InvalidRouteUrl), "routeUrl");
            }
            RoutePattern pattern;
            try {
                pattern = RoutePatternFactory.Parse(routeUrl);
                foreach (var parameter in pattern.Parameters) {
                    // .NET 10 reads '=', ':' and '**' inside a parameter as a default, a constraint and a catch-all mode; in
                    // System.Web.Routing they were part of the name. A route that relied on that fails here instead of changing meaning.
                    if (parameter.Default != null || parameter.ParameterPolicies.Count > 0 || (parameter.IsCatchAll && !parameter.EncodeSlashes)) {
                        throw new ArgumentException(SR.GetString(SR.Route_InvalidParameterName, parameter.Name) +
                            " Inline defaults (=), constraints (:) and '**' are not part of System.Web.Routing templates; set Defaults and Constraints instead.",
                            "routeUrl");
                    }
                }
                if (pattern.Parameters.Any(p => p.IsCatchAll)) {
                    // A catch-all ends the template; .NET 10 also allows a trailing '/' after it.
                    if (routeUrl.EndsWith('/')) {
                        throw new ArgumentException(SR.GetString(SR.Route_CatchAllMustBeLast), "routeUrl");
                    }
                    // System.Web.Routing's {*name} keeps '/' in generated URLs, as .NET 10's {**name} does.
                    pattern = RoutePatternFactory.Parse(routeUrl.Replace("{*", "{**"));
                }
            }
            catch (RoutePatternException e) {
                throw new ArgumentException(e.Message, "routeUrl", e);
            }
            return new RouteTemplateEngine(pattern);
        }

        // The values for a request path ("Products/Details/5", no leading '/'), or null when it doesn't match.
        public RouteValueDictionary? Match(string virtualPath, RouteValueDictionary? defaults) {
            var matcher = (TemplateMatcher)GetOrCreate(ref _matcher, defaults, d => new TemplateMatcher(_template, d));
            var values = new CoreValues();
            if (!matcher.TryMatch(new PathString("/" + virtualPath), values)) {
                return null;
            }
            var result = new RouteValueDictionary();
            foreach (var kv in values) {
                result.Add(kv.Key, kv.Value);
            }
            return result;
        }

        // The URL for the given values ("Products/Details/5?x=1", no leading '/') and the values it used, or null.
        // .NET 10's TemplateBinder descends from this algorithm but builds different URLs for empty segments, trailing
        // defaults and values equal to defaults, which would silently change the links an app renders. So the System.Web.Routing
        // rules run here, over the template as .NET 10 parsed it.
        public BoundUrl? Bind(RouteValueDictionary? currentValues, RouteValueDictionary? values, RouteValueDictionary? defaultValues, RouteValueDictionary? constraints) {
            currentValues ??= new RouteValueDictionary();
            values ??= new RouteValueDictionary();
            defaultValues ??= new RouteValueDictionary();

            var acceptedValues = new RouteValueDictionary();
            var unusedNewValues = new HashSet<string>(values.Keys, StringComparer.OrdinalIgnoreCase);

            // Ambient values are used up to the first parameter whose new value differs from it.
            foreach (var parameter in _parameters) {
                string name = parameter.Name;
                bool hasNew = values.TryGetValue(name, out object? newValue);
                if (hasNew) {
                    unusedNewValues.Remove(name);
                }
                bool hasCurrent = currentValues.TryGetValue(name, out object? currentValue);
                if (hasNew && hasCurrent && !RoutePartsEqual(currentValue, newValue)) {
                    break;
                }
                if (hasNew) {
                    if (IsRoutePartNonEmpty(newValue)) {
                        acceptedValues.Add(name, newValue);
                    }
                }
                else if (hasCurrent) {
                    acceptedValues.Add(name, currentValue);
                }
            }

            foreach (var newValue in values) {
                if (IsRoutePartNonEmpty(newValue.Value) && !acceptedValues.ContainsKey(newValue.Key)) {
                    acceptedValues.Add(newValue.Key, newValue.Value);
                }
            }

            foreach (var currentValue in currentValues) {
                if (!acceptedValues.ContainsKey(currentValue.Key) && !_parameterNames.Contains(currentValue.Key)) {
                    acceptedValues.Add(currentValue.Key, currentValue.Value);
                }
            }

            foreach (var parameter in _parameters) {
                if (!acceptedValues.ContainsKey(parameter.Name) && !IsParameterRequired(parameter, defaultValues, out object? defaultValue)) {
                    acceptedValues.Add(parameter.Name, defaultValue);
                }
            }

            foreach (var parameter in _parameters) {
                if (IsParameterRequired(parameter, defaultValues, out _) && !acceptedValues.ContainsKey(parameter.Name)) {
                    return null;
                }
            }

            // Defaults that aren't parameters act as constraints on explicitly given values.
            foreach (var defaultValue in defaultValues) {
                if (_parameterNames.Contains(defaultValue.Key)) {
                    continue;
                }
                if (values.TryGetValue(defaultValue.Key, out object? value)) {
                    unusedNewValues.Remove(defaultValue.Key);
                    if (!RoutePartsEqual(value, defaultValue.Value)) {
                        return null;
                    }
                }
            }

            var url = new StringBuilder();
            var pendingParts = new StringBuilder();
            bool pendingPartsAreAllSafe = false;
            bool blockAllUrlAppends = false;

            for (int i = 0; i < Pattern.PathSegments.Count; i++) {
                if (i > 0) {
                    // The separator between segments.
                    if (pendingPartsAreAllSafe && pendingParts.Length > 0) {
                        if (blockAllUrlAppends) {
                            return null;
                        }
                        url.Append(pendingParts);
                        pendingParts.Length = 0;
                    }
                    pendingPartsAreAllSafe = false;
                    if (pendingParts.Length > 0 && pendingParts[pendingParts.Length - 1] == '/') {
                        // An empty segment: allowed only when everything after it is empty too.
                        if (blockAllUrlAppends) {
                            return null;
                        }
                        url.Append(pendingParts.ToString(0, pendingParts.Length - 1));
                        pendingParts.Length = 0;
                        blockAllUrlAppends = true;
                    }
                    else {
                        pendingParts.Append('/');
                    }
                }

                // Segments are all-or-none: if any part is written, the whole segment is.
                bool addedAnySubsegments = false;
                foreach (var part in Pattern.PathSegments[i].Parts) {
                    if (part is RoutePatternLiteralPart literal) {
                        pendingPartsAreAllSafe = true;
                        AppendEscapedPath(pendingParts, literal.Content);
                    }
                    else if (part is RoutePatternParameterPart parameter) {
                        if (pendingPartsAreAllSafe && pendingParts.Length > 0) {
                            if (blockAllUrlAppends) {
                                return null;
                            }
                            url.Append(pendingParts);
                            pendingParts.Length = 0;
                            addedAnySubsegments = true;
                        }
                        pendingPartsAreAllSafe = false;

                        if (acceptedValues.TryGetValue(parameter.Name, out object? acceptedValue)) {
                            unusedNewValues.Remove(parameter.Name);
                        }
                        defaultValues.TryGetValue(parameter.Name, out object? defaultValue);
                        string text = Convert.ToString(acceptedValue, CultureInfo.InvariantCulture) ?? String.Empty;
                        if (RoutePartsEqual(acceptedValue, defaultValue)) {
                            // Equal to the default: written only if something after it is.
                            AppendEscapedPath(pendingParts, text);
                        }
                        else {
                            if (blockAllUrlAppends) {
                                return null;
                            }
                            if (pendingParts.Length > 0) {
                                url.Append(pendingParts);
                                pendingParts.Length = 0;
                            }
                            AppendEscapedPath(url, text);
                            addedAnySubsegments = true;
                        }
                    }
                }

                if (addedAnySubsegments && pendingParts.Length > 0) {
                    if (blockAllUrlAppends) {
                        return null;
                    }
                    url.Append(pendingParts);
                    pendingParts.Length = 0;
                }
            }

            if (pendingPartsAreAllSafe && pendingParts.Length > 0) {
                if (blockAllUrlAppends) {
                    return null;
                }
                url.Append(pendingParts);
            }

            // Constraint keys never become query string entries.
            if (constraints != null) {
                foreach (var constraint in constraints) {
                    unusedNewValues.Remove(constraint.Key);
                }
            }

            bool firstParam = true;
            foreach (string unusedNewValue in unusedNewValues) {
                if (acceptedValues.TryGetValue(unusedNewValue, out object? value)) {
                    url.Append(firstParam ? '?' : '&');
                    firstParam = false;
                    url.Append(Uri.EscapeDataString(unusedNewValue));
                    url.Append('=');
                    url.Append(Uri.EscapeDataString(Convert.ToString(value, CultureInfo.InvariantCulture) ?? String.Empty));
                }
            }

            return new BoundUrl { Url = url.ToString(), Values = acceptedValues };
        }

        private static bool IsParameterRequired(RoutePatternParameterPart parameter, RouteValueDictionary defaultValues, out object? defaultValue) {
            if (parameter.IsCatchAll) {
                defaultValue = null;
                return false;
            }
            return !defaultValues.TryGetValue(parameter.Name, out defaultValue);
        }

        private static bool IsRoutePartNonEmpty(object? routePart) =>
            routePart is string s ? s.Length > 0 : routePart != null;

        private static bool RoutePartsEqual(object? a, object? b) {
            if (a is string sa && b is string sb) {
                return String.Equals(sa, sb, StringComparison.OrdinalIgnoreCase);
            }
            if (a != null && b != null) {
                return a.Equals(b);
            }
            return a == b;
        }

        // Path text escaped as System.Web.Routing escaped it (Uri.EscapeUriString, with #;?:@&=+$, as lowercase %xx).
        private static readonly bool[] s_pathSafe = BuildPathSafe();

        private static bool[] BuildPathSafe() {
            var safe = new bool[128];
            for (char c = 'a'; c <= 'z'; c++) safe[c] = true;
            for (char c = 'A'; c <= 'Z'; c++) safe[c] = true;
            for (char c = '0'; c <= '9'; c++) safe[c] = true;
            foreach (char c in "-_.~/[]!'()*") safe[c] = true;
            return safe;
        }

        private static void AppendEscapedPath(StringBuilder sb, string path) {
            Span<byte> utf8 = stackalloc byte[4];
            foreach (var rune in path.EnumerateRunes()) {
                if (rune.Value < 128 && s_pathSafe[rune.Value]) {
                    sb.Append((char)rune.Value);
                    continue;
                }
                string hex = rune.Value < 128 && "#;?:@&=+$,".IndexOf((char)rune.Value) >= 0 ? "0123456789abcdef" : "0123456789ABCDEF";
                int count = rune.EncodeToUtf8(utf8);
                for (int i = 0; i < count; i++) {
                    sb.Append('%').Append(hex[utf8[i] >> 4]).Append(hex[utf8[i] & 0xF]);
                }
            }
        }

        private static CoreValues? ToCore(RouteValueDictionary? values) {
            if (values == null) {
                return null;
            }
            var result = new CoreValues();
            foreach (var kv in values) {
                result[kv.Key] = kv.Value;
            }
            return result;
        }

        // Defaults are public, settable and mutable on Route, so the matcher and binder built from them are reused only while
        // the dictionary holds the same entries.
        private static object GetOrCreate(ref Snapshot? slot, RouteValueDictionary? defaults, Func<CoreValues, object> create) {
            var current = Volatile.Read(ref slot);
            if (current != null && current.Matches(defaults)) {
                return current.Value;
            }
            var made = new Snapshot(defaults, create(ToCore(defaults) ?? new CoreValues()));
            Volatile.Write(ref slot, made);
            return made.Value;
        }

        private sealed class Snapshot {
            private readonly RouteValueDictionary? _defaults;
            private readonly KeyValuePair<string, object>[] _entries;

            public Snapshot(RouteValueDictionary? defaults, object value) {
                _defaults = defaults;
                _entries = defaults?.ToArray() ?? Array.Empty<KeyValuePair<string, object>>();
                Value = value;
            }

            public object Value { get; }

            public bool Matches(RouteValueDictionary? defaults) {
                if (!ReferenceEquals(defaults, _defaults) || (defaults?.Count ?? 0) != _entries.Length) {
                    return false;
                }
                foreach (var kv in _entries) {
                    if (!defaults!.TryGetValue(kv.Key, out var v) || !(ReferenceEquals(v, kv.Value) || Equals(v, kv.Value))) {
                        return false;
                    }
                }
                return true;
            }
        }
    }
}
