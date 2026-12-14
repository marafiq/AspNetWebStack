// System.Web.Routing on .NET 10 routing (RouteTemplateEngine: RoutePatternFactory, TemplateMatcher, TemplateBinder) checked
// against the .NET Framework 4.8 implementation (Oracle48: the reference-source RouteParser and ParsedRoute, kept only here).
// Every case is generated from a fixed seed, so a failure is reproducible; the corpus adds templates real MVC 5 apps use.
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using Xunit;
using Oracle = Oracle48.Routing;

namespace System.Web.Routing.Test;

public class RouteParityTest
{
    const int Cases = 40000;

    // A default that behaves like MVC's UrlParameter.Optional: an object whose string form is empty.
    sealed class OptionalLike { public override string ToString() => ""; }
    static readonly object Optional = new OptionalLike();

    static readonly string[] Corpus =
    {
        "{controller}/{action}/{id}", "{resource}.axd/{*pathInfo}", "{*catchall}", "", "Home", "{controller}", "{controller}/{action}",
        "api/{controller}/{id}", "{lang}/{controller}/{action}/{id}", "Products/{category}/{page}", "Page{page}", "{controller}/Page{page}",
        "{culture}-{region}/{controller}/{action}", "{year}/{month}/{day}", "Archive/{year}-{month}-{day}", "{filename}.{ext}",
        "{a}.{b}.{c}", "files/{*path}", "{controller}/{action}.{format}", "blog/{slug}/comments/{commentId}", "{a}-{b}", "a/{b}/c/{d}",
        "Admin/{controller}/{action}/{id}", "{area}/{controller}/{action}/{id}", "{controller}/{action}/{id}/{*rest}", "{p1}x{p2}",
        "xyz{p1}", "{p1}xyz", "a{p1}b{p2}c", "{favicon}.ico", "robots.txt", "{*path}", "{controller}.mvc/{action}/{id}",
    };

    [Fact]
    public void TemplateValidity()
    {
        var rng = new Random(1);
        var templates = Corpus.Concat(Enumerable.Range(0, Cases).Select(_ => RandomTemplateText(rng))).ToList();
        var failures = new List<string>();
        foreach (var t in templates)
        {
            bool oldOk = Try(() => Oracle.RouteParser.Parse(t));
            bool newOk = Try(() => RouteTemplateEngine.Parse(t));
            // Breaking change (BREAKING-CHANGES.md): '=', ':' and '?' inside braces, or '*' anywhere but the start of a name,
            // were plain name characters in 4.8; .NET 10 reads them as default, constraint and optional markers.
            if (oldOk && !newOk && (HasPunctuatedParameterName(t) || HasStrayClosingBrace(t))) continue;
            if (oldOk != newOk) failures.Add($"'{t}': 4.8 {(oldOk ? "accepts" : "rejects")}, .NET 10 {(newOk ? "accepts" : "rejects")}");
        }
        Report(failures);
    }

    [Fact]
    public void Matching()
    {
        var rng = new Random(2);
        var failures = new List<string>();
        for (int i = 0; i < Cases; i++)
        {
            var (template, parameters) = i < Corpus.Length ? (Corpus[i], ParamsOf(Corpus[i])) : RandomTemplate(rng);
            if (!Try(() => Oracle.RouteParser.Parse(template))) continue;
            var defaults = RandomDefaults(rng, parameters);
            for (int j = 0; j < 4; j++)
            {
                var path = RandomPathFor(rng, template, parameters, defaults);
                var expected = Oracle.RouteParser.Parse(template).Match(path, defaults);
                var actual = RouteTemplateEngine.Parse(template).Match(path, defaults);
                var diff = Compare(expected, actual);
                // Breaking change (BREAKING-CHANGES.md): a request path with an empty segment ('//', or a lone '/') matches
                // no route on .NET 10; 4.8 matched some of them.
                if (diff != null && actual == null && (path.StartsWith('/') || path.Contains("//"))) continue;
                if (diff != null) failures.Add($"template '{template}' defaults {Show(defaults)} path '{path}': {diff}");
            }
        }
        Report(failures);
    }

    [Fact]
    public void UrlGeneration() => UrlGenerationCore(realistic: true);

    [Fact]
    public void UrlGenerationWithEmptyValues() => UrlGenerationCore(realistic: false);

    void UrlGenerationCore(bool realistic)
    {
        var rng = new Random(realistic ? 3 : 4);
        var failures = new List<string>();
        for (int i = 0; i < Cases; i++)
        {
            var (template, parameters) = i < Corpus.Length ? (Corpus[i], ParamsOf(Corpus[i])) : RandomTemplate(rng);
            if (!Try(() => Oracle.RouteParser.Parse(template))) continue;
            var defaults = RandomDefaults(rng, parameters);
            var constraints = RandomConstraints(rng, parameters);
            for (int j = 0; j < 4; j++)
            {
                var current = RandomValues(rng, parameters, 0.5, realistic);
                var values = RandomValues(rng, parameters, 0.5, realistic);
                var expected = Oracle.RouteParser.Parse(template).Bind(Copy(current), Copy(values), defaults, constraints);
                var actual = RouteTemplateEngine.Parse(template).Bind(Copy(current), Copy(values), defaults, constraints);
                string diff = null;
                if ((expected == null) != (actual == null)) diff = $"4.8 {(expected == null ? "no URL" : "'" + expected.Url + "'")}, .NET 10 {(actual == null ? "no URL" : "'" + actual.Url + "'")}";
                else if (expected != null && expected.Url != actual.Url) diff = $"URL 4.8 '{expected.Url}', .NET 10 '{actual.Url}'";
                else if (expected != null) diff = Compare(expected.Values, actual.Values);
                if (diff != null) failures.Add($"template '{template}' defaults {Show(defaults)} constraints [{string.Join(",", constraints.Keys)}] current {Show(current)} values {Show(values)}: {diff}");
            }
        }
        Report(failures);
    }

    // ---- generators ----

    static readonly string[] Names = { "controller", "action", "id", "p1", "p2", "Category" };
    static readonly string[] Literals = { "a", "B", "abc", "x-y", "file.txt", "Page", ".", "-", "api", "v1", "Ü" };

    static (string, List<string>) RandomTemplate(Random rng)
    {
        var parameters = new List<string>();
        var sb = new StringBuilder();
        int segments = rng.Next(0, 5);
        for (int s = 0; s < segments; s++)
        {
            if (s > 0) sb.Append('/');
            int parts = rng.Next(4) == 0 ? rng.Next(2, 4) : 1;
            bool lastWasParam = false;
            for (int p = 0; p < parts; p++)
            {
                bool param = !lastWasParam && rng.Next(3) != 0;
                if (param)
                {
                    var name = Names[rng.Next(Names.Length)];
                    if (parameters.Contains(name, StringComparer.OrdinalIgnoreCase)) name += parameters.Count;
                    bool catchAll = s == segments - 1 && parts == 1 && rng.Next(5) == 0;
                    sb.Append('{').Append(catchAll ? "*" : "").Append(name).Append('}');
                    parameters.Add(name);
                }
                else sb.Append(Literals[rng.Next(Literals.Length)]);
                lastWasParam = param;
            }
        }
        return (sb.ToString(), parameters);
    }

    static string RandomTemplateText(Random rng)
    {
        const string alphabet = "{}/ab*.-~?:=x{}/";
        var sb = new StringBuilder();
        int n = rng.Next(0, 12);
        for (int i = 0; i < n; i++) sb.Append(alphabet[rng.Next(alphabet.Length)]);
        return sb.ToString();
    }

    static List<string> ParamsOf(string template) =>
        System.Text.RegularExpressions.Regex.Matches(template, "\\{\\*?([^}]+)\\}").Select(m => m.Groups[1].Value).ToList();

    static RouteValueDictionary RandomDefaults(Random rng, List<string> parameters)
    {
        var d = new RouteValueDictionary();
        foreach (var p in parameters)
        {
            switch (rng.Next(5))
            {
                case 0: d[p] = "def" + p; break;
                case 1: d[p] = Optional; break;
                case 2: d[p] = ""; break;
            }
        }
        if (rng.Next(3) == 0) d["area"] = rng.Next(2) == 0 ? "Admin" : "";
        if (rng.Next(4) == 0) d["controller"] = "Home";
        return d;
    }

    static RouteValueDictionary RandomConstraints(Random rng, List<string> parameters)
    {
        var c = new RouteValueDictionary();
        if (parameters.Count > 0 && rng.Next(3) == 0) c[parameters[rng.Next(parameters.Count)]] = ".*";
        if (rng.Next(4) == 0) c["httpMethod"] = "GET";
        return c;
    }

    static readonly string[] ValueChoices = { "v", "Home", "home", "Index", "42", "a b", "a/b", "x.y", "ü", "a&b", "a#b", "%41", "q?r", "", null, "x+y", "a=b", "(c)" };

    static RouteValueDictionary RandomValues(Random rng, List<string> parameters, double chance, bool realistic)
    {
        object Pick(Random r) { object o; do o = RouteParityTest.Pick(r); while (realistic && (o == null || o is "" || o == Optional)); return o; }
        var v = new RouteValueDictionary();
        foreach (var p in parameters)
            if (rng.NextDouble() < chance) v[rng.Next(4) == 0 ? p.ToUpperInvariant() : p] = Pick(rng);
        if (rng.Next(3) == 0) v["extra"] = Pick(rng);
        if (rng.Next(5) == 0) v["area"] = rng.Next(2) == 0 || realistic ? "Admin" : "";
        if (rng.Next(6) == 0) v["httpMethod"] = "GET";
        if (rng.Next(6) == 0) v["controller"] = rng.Next(2) == 0 ? "Home" : "Other";
        return v;
    }

    static object Pick(Random rng)
    {
        int k = rng.Next(ValueChoices.Length + 2);
        if (k == ValueChoices.Length) return 7;
        if (k == ValueChoices.Length + 1) return Optional;
        return ValueChoices[k];
    }

    static string RandomPathFor(Random rng, string template, List<string> parameters, RouteValueDictionary defaults)
    {
        if (rng.Next(6) == 0)
        {
            // Unrelated paths.
            string[] noise = { "", "a", "a/", "a//b", "Home/Index", "x/y/z/w/v", "file.txt", "Page2", "abc/def.ghi", "-", ".", "a-b-c" };
            return noise[rng.Next(noise.Length)];
        }
        var sb = new StringBuilder();
        foreach (char c in FillTemplate(rng, template))
            sb.Append(rng.Next(15) == 0 ? (char.IsUpper(c) ? char.ToLowerInvariant(c) : char.ToUpperInvariant(c)) : c);
        var path = sb.ToString();
        // Drop trailing segments now and then (defaults), add a trailing slash now and then.
        if (rng.Next(3) == 0 && path.Contains('/')) path = path.Substring(0, path.LastIndexOf('/'));
        if (rng.Next(3) == 0 && path.Contains('/')) path = path.Substring(0, path.LastIndexOf('/'));
        if (rng.Next(8) == 0) path += "/";
        return path;
    }

    static string FillTemplate(Random rng, string template)
    {
        string[] fills = { "v", "Home", "42", "a.b", "a-b", "x", "Page", "file.txt", "abc", "", "a b", "1-2-3" };
        return System.Text.RegularExpressions.Regex.Replace(template, "\\{(\\*?)[^}]+\\}", m =>
            m.Groups[1].Value == "*" ? string.Join("/", Enumerable.Range(0, rng.Next(0, 3)).Select(_ => fills[rng.Next(fills.Length)])) : fills[rng.Next(fills.Length)]);
    }

    // ---- comparison ----

    static RouteValueDictionary Copy(RouteValueDictionary d) => d == null ? null : new RouteValueDictionary(d);

    static string Compare(RouteValueDictionary expected, RouteValueDictionary actual)
    {
        if (expected == null && actual == null) return null;
        if (expected == null || actual == null) return $"4.8 {(expected == null ? "no match" : Show(expected))}, .NET 10 {(actual == null ? "no match" : Show(actual))}";
        if (expected.Count != actual.Count) return $"values 4.8 {Show(expected)}, .NET 10 {Show(actual)}";
        foreach (var kv in expected)
        {
            if (!actual.TryGetValue(kv.Key, out var v)) return $"values 4.8 {Show(expected)}, .NET 10 {Show(actual)}";
            if (!(ReferenceEquals(kv.Value, v) || Equals(kv.Value, v) || (kv.Value is string a && v is string b && a == b)))
                return $"values 4.8 {Show(expected)}, .NET 10 {Show(actual)}";
        }
        return null;
    }

    static string Show(RouteValueDictionary d) => d == null ? "null" :
        "{" + string.Join(", ", d.Select(kv => kv.Key + "=" + (kv.Value == null ? "null" : ReferenceEquals(kv.Value, Optional) ? "Optional" : kv.Value is string s ? "'" + s + "'" : kv.Value.ToString()))) + "}";

    static bool HasPunctuatedParameterName(string template) =>
        System.Text.RegularExpressions.Regex.Matches(template.Replace("{{", "").Replace("}}", ""), "\\{([^}]*)\\}")
            .Any(m => m.Groups[1].Value.IndexOfAny(new[] { '=', ':', '?' }) >= 0 || m.Groups[1].Value.TrimStart('*').Contains('*') || m.Groups[1].Value.Length == 0);

    // Breaking change (BREAKING-CHANGES.md): a '}' outside a parameter, or inside a name, must be written '}}' on .NET 10.
    static bool HasStrayClosingBrace(string template) =>
        System.Text.RegularExpressions.Regex.Replace(template.Replace("{{", ""), "\\{[^{}]*\\}", "").Contains('}');

    static bool Try(Action a) { try { a(); return true; } catch (ArgumentException) { return false; } }

    static void Report(List<string> failures)
    {
        if (failures.Count == 0) return;
        Assert.Fail($"{failures.Count} differences from .NET Framework 4.8, first ones:\n" + string.Join("\n", failures.Take(25)));
    }
}
