using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Configuration;
using System.Web.Profile;

namespace Contoso.Providers
{
    // A custom <profile> provider of the kind MVC 5 apps ship: values kept per user in memory.
    public class MemProfileProvider : ProfileProvider
    {
        public static readonly ConcurrentDictionary<string, Dictionary<string, object>> Store = new ConcurrentDictionary<string, Dictionary<string, object>>(StringComparer.OrdinalIgnoreCase);
        public static int Saves;
        public override string ApplicationName { get; set; } = "/";

        public override SettingsPropertyValueCollection GetPropertyValues(SettingsContext context, SettingsPropertyCollection collection)
        {
            var user = (string)context["UserName"];
            Store.TryGetValue(user ?? "", out var saved);
            var values = new SettingsPropertyValueCollection();
            foreach (SettingsProperty p in collection)
            {
                // As SqlProfileProvider does: ProviderSpecific means String for simple types, Xml for the rest.
                if (p.SerializeAs == SettingsSerializeAs.ProviderSpecific)
                    p.SerializeAs = p.PropertyType.IsPrimitive || p.PropertyType == typeof(string) ? SettingsSerializeAs.String : SettingsSerializeAs.Xml;
                var v = new SettingsPropertyValue(p);
                if (saved != null && saved.TryGetValue(p.Name, out var o)) { v.PropertyValue = o; v.IsDirty = false; }
                values.Add(v);
            }
            return values;
        }

        public override void SetPropertyValues(SettingsContext context, SettingsPropertyValueCollection collection)
        {
            var user = (string)context["UserName"];
            var saved = Store.GetOrAdd(user, _ => new Dictionary<string, object>());
            lock (saved) foreach (SettingsPropertyValue v in collection) saved[v.Name] = v.PropertyValue;
            System.Threading.Interlocked.Increment(ref Saves);
        }

        public override int DeleteProfiles(ProfileInfoCollection profiles) => 0;
        public override int DeleteProfiles(string[] usernames) { int n = 0; foreach (var u in usernames) if (Store.TryRemove(u, out _)) n++; return n; }
        public override int DeleteInactiveProfiles(ProfileAuthenticationOption o, DateTime d) => 0;
        public override int GetNumberOfInactiveProfiles(ProfileAuthenticationOption o, DateTime d) => 0;
        public override ProfileInfoCollection GetAllProfiles(ProfileAuthenticationOption o, int i, int s, out int t) { t = 0; return new ProfileInfoCollection(); }
        public override ProfileInfoCollection GetAllInactiveProfiles(ProfileAuthenticationOption o, DateTime d, int i, int s, out int t) { t = 0; return new ProfileInfoCollection(); }
        public override ProfileInfoCollection FindProfilesByUserName(ProfileAuthenticationOption o, string u, int i, int s, out int t) { t = 0; return new ProfileInfoCollection(); }
        public override ProfileInfoCollection FindInactiveProfilesByUserName(ProfileAuthenticationOption o, string u, DateTime d, int i, int s, out int t) { t = 0; return new ProfileInfoCollection(); }
    }
}
