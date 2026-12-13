// What 4.8's machine.config gave every app and .NET 10 doesn't: the ADO.NET provider factory list, plus the app's own
// <system.data><DbProviderFactories> changes from Web.config (add/remove/clear), as 4.8's config system merged them.
using System.Data.Common;
using System.Xml.Linq;

internal static class MachineConfig
{
    public static void Apply(string appPath)
    {
        // machine.config: <add name="SqlClient Data Provider" invariant="System.Data.SqlClient" ... />
        DbProviderFactories.RegisterFactory("System.Data.SqlClient", System.Data.SqlClient.SqlClientFactory.Instance);
        var file = Path.Combine(appPath, "Web.config");
        if (!File.Exists(file)) file = Path.Combine(appPath, "web.config");
        if (!File.Exists(file)) return;
        var section = XDocument.Load(file).Root?.Element("system.data")?.Element("DbProviderFactories");
        if (section == null) return;
        foreach (var e in section.Elements())
        {
            var invariant = (string)e.Attribute("invariant");
            switch (e.Name.LocalName)
            {
                case "clear":
                    foreach (var name in DbProviderFactories.GetProviderInvariantNames().ToArray()) DbProviderFactories.UnregisterFactory(name);
                    break;
                case "remove":
                    if (invariant != null) DbProviderFactories.UnregisterFactory(invariant);
                    break;
                case "add":
                    var type = (string)e.Attribute("type");
                    if (invariant != null && type != null) DbProviderFactories.RegisterFactory(invariant, type);
                    break;
            }
        }
    }
}
