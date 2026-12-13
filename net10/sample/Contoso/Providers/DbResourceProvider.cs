using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Resources;
using System.Web.Compilation;

namespace Contoso.Providers
{
    // A database-like resource provider: <globalization resourceProviderFactoryType="Contoso.Providers.DbResourceProviderFactory, Contoso" />.
    public class DbResourceProviderFactory : ResourceProviderFactory
    {
        public override IResourceProvider CreateGlobalResourceProvider(string classKey) => new DbResourceProvider("global:" + classKey);
        public override IResourceProvider CreateLocalResourceProvider(string virtualPath) => new DbResourceProvider("local:" + virtualPath);
    }

    public class DbResourceProvider : IResourceProvider
    {
        // (scope, key, culture) -> value; "" is the neutral culture.
        static readonly Dictionary<string, string> Table = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            // The App_GlobalResources strings the app had before moving them to the DB.
            { "global:Strings|Hello|", "Hello" },
            { "global:Strings|Hello|fr", "Bonjour" },
            { "global:Db|Greeting|", "Hello from the DB" },
            { "global:Db|Greeting|fr", "Bonjour de la DB" },
            { "local:/Views/ResCheck/Page.cshtml|Title|", "DB local title" },
        };
        public static int Created;
        readonly string _scope;
        public DbResourceProvider(string scope) { _scope = scope; Created++; }

        public object GetObject(string resourceKey, CultureInfo culture)
        {
            culture = culture ?? CultureInfo.CurrentUICulture;
            for (var c = culture; ; c = c.Parent)
            {
                if (Table.TryGetValue(_scope + "|" + resourceKey + "|" + c.Name, out var v)) return v;
                if (c.Equals(CultureInfo.InvariantCulture)) return null;
            }
        }

        public IResourceReader ResourceReader => new Reader(_scope);

        class Reader : IResourceReader
        {
            readonly string _scope;
            public Reader(string scope) { _scope = scope; }
            public IDictionaryEnumerator GetEnumerator()
            {
                var h = new Hashtable();
                foreach (var kv in Table) { var p = kv.Key.Split('|'); if (p[0] == _scope && p[2] == "") h[p[1]] = kv.Value; }
                return h.GetEnumerator();
            }
            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
            public void Close() { }
            public void Dispose() { }
        }
    }
}
