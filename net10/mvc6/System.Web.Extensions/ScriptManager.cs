// 4.8's script registry (System.Web.UI.ScriptManager.ScriptResourceMapping). Packages such as AspNet.ScriptManager.jQuery and
// Microsoft.AspNet.ScriptManager.MSAjax register their scripts here from PreApplicationStart code; MVC apps that carry those
// packages start unchanged. The registry behaves as in 4.8; nothing on .NET 10 renders the scripts, because the ScriptManager
// control is Web Forms, which this port does not support.
using System.Collections.Concurrent;
using System.Reflection;

namespace System.Web.UI
{
    public class ScriptManager : Control
    {
        static readonly ScriptResourceMapping s_mapping = new ScriptResourceMapping();

        public ScriptManager() { }

        public static ScriptResourceMapping ScriptResourceMapping => s_mapping;
    }

    public class ScriptResourceDefinition
    {
        public ScriptResourceDefinition() { }
        public string CdnDebugPath { get; set; }
        public string CdnPath { get; set; }
        public bool CdnSupportsSecureConnection { get; set; }
        public string LoadSuccessExpression { get; set; }
        public string DebugPath { get; set; }
        public string Path { get; set; }
        public Assembly ResourceAssembly { get; set; }
        public string ResourceName { get; set; }
    }

    public class ScriptResourceMapping
    {
        readonly ConcurrentDictionary<(string Name, Assembly Assembly), ScriptResourceDefinition> _definitions = new();

        public ScriptResourceMapping() { }

        // 4.8 keys a definition without an assembly by System.Web.Extensions itself.
        static Assembly Normalize(Assembly assembly) => assembly ?? typeof(ScriptManager).Assembly;

        static void CheckName(string name)
        {
            if (string.IsNullOrEmpty(name)) throw new ArgumentException("Value cannot be null or an empty string.", nameof(name));
        }

        public void AddDefinition(string name, ScriptResourceDefinition definition) => AddDefinition(name, null, definition);

        public void AddDefinition(string name, Assembly assembly, ScriptResourceDefinition definition)
        {
            CheckName(name);
            ArgumentNullException.ThrowIfNull(definition);
            _definitions[(name, Normalize(assembly))] = definition;
        }

        public void Clear() => _definitions.Clear();

        public ScriptResourceDefinition GetDefinition(string name) => GetDefinition(name, null);

        public ScriptResourceDefinition GetDefinition(string name, Assembly assembly)
        {
            CheckName(name);
            return _definitions.TryGetValue((name, Normalize(assembly)), out var d) ? d : null;
        }

        public ScriptResourceDefinition RemoveDefinition(string name) => RemoveDefinition(name, null);

        public ScriptResourceDefinition RemoveDefinition(string name, Assembly assembly)
        {
            CheckName(name);
            return _definitions.TryRemove((name, Normalize(assembly)), out var d) ? d : null;
        }
    }
}
