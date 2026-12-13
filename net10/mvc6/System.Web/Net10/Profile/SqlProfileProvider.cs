// 4.8's SqlProfileProvider, with its public API and its Initialize (the settings 4.8 read and the checks it made, so
// configuration errors surface as they did). Reading and writing the aspnet_Profile tables needs a SQL Server data provider,
// which this System.Web does not depend on; every data method throws PlatformNotSupportedException (see SqlMembershipProvider).
#nullable disable
using System.Collections.Specialized;
using System.Configuration;
using System.Configuration.Provider;
using System.Web.Security;
using System.Web.Util;

namespace System.Web.Profile {
  public class SqlProfileProvider : ProfileProvider {
    internal const string NotSupportedMessage =
      "SqlProfileProvider needs a SQL Server data provider, which System.Web on .NET 10 does not include. Configure a custom ProfileProvider in <profile><providers>.";

    string _AppName;
    string _sqlConnectionString;
    int _CommandTimeout;

    public SqlProfileProvider() { }

    public override void Initialize(string name, NameValueCollection config) {
      if (config == null) throw new ArgumentNullException(nameof(config));
      if (name == null || name.Length < 1) name = "SqlProfileProvider";
      if (string.IsNullOrEmpty(config["description"])) {
        config.Remove("description");
        config.Add("description", ProfileSR.ProfileSqlProvider_description);
      }
      base.Initialize(name, config);

      _sqlConnectionString = SecUtility.GetConnectionString(config);
      _AppName = config["applicationName"];
      if (string.IsNullOrEmpty(_AppName)) _AppName = SecUtility.GetDefaultAppName();
      if (_AppName.Length > 256) throw new ProviderException(MembershipSR.Provider_application_name_too_long);

      _CommandTimeout = SecUtility.GetIntValue(config, "commandTimeout", 30, true, 0);
      config.Remove("commandTimeout");
      config.Remove("connectionStringName");
      config.Remove("connectionString");
      config.Remove("applicationName");
      if (config.Count > 0) {
        string attribUnrecognized = config.GetKey(0);
        if (!string.IsNullOrEmpty(attribUnrecognized)) throw new ProviderException(MembershipSR.Format(MembershipSR.Provider_unrecognized_attribute, attribUnrecognized));
      }
    }

    public override string ApplicationName {
      get => _AppName;
      set {
        if (value.Length > 256) throw new ProviderException(MembershipSR.Provider_application_name_too_long);
        _AppName = value;
      }
    }

    static Exception NotSupported() => new PlatformNotSupportedException(NotSupportedMessage);

    public override SettingsPropertyValueCollection GetPropertyValues(SettingsContext sc, SettingsPropertyCollection properties) {
      var svc = new SettingsPropertyValueCollection();
      if (properties.Count < 1) return svc;
      string username = (string)sc["UserName"];
      foreach (SettingsProperty prop in properties) {
        if (prop.SerializeAs == SettingsSerializeAs.ProviderSpecific)
          prop.SerializeAs = prop.PropertyType.IsPrimitive || prop.PropertyType == typeof(string) ? SettingsSerializeAs.String : SettingsSerializeAs.Xml;
        svc.Add(new SettingsPropertyValue(prop));
      }
      // 4.8 read the stored values only for a named user; without one the defaults are returned.
      if (!string.IsNullOrEmpty(username)) throw NotSupported();
      return svc;
    }

    public override void SetPropertyValues(SettingsContext sc, SettingsPropertyValueCollection properties) {
      string username = (string)sc["UserName"];
      if (string.IsNullOrEmpty(username) || properties.Count < 1) return;
      throw NotSupported();
    }

    public override int DeleteProfiles(ProfileInfoCollection profiles) {
      if (profiles == null) throw new ArgumentNullException(nameof(profiles));
      if (profiles.Count < 1) throw new ArgumentException(MembershipSR.Format(ProfileSR.Parameter_collection_empty, "profiles"), nameof(profiles));
      throw NotSupported();
    }

    public override int DeleteProfiles(string[] usernames) {
      SecUtility.CheckArrayParameter(ref usernames, true, true, true, 256, "usernames");
      throw NotSupported();
    }

    public override int DeleteInactiveProfiles(ProfileAuthenticationOption authenticationOption, DateTime userInactiveSinceDate) => throw NotSupported();

    public override int GetNumberOfInactiveProfiles(ProfileAuthenticationOption authenticationOption, DateTime userInactiveSinceDate) => throw NotSupported();

    public override ProfileInfoCollection GetAllProfiles(ProfileAuthenticationOption authenticationOption, int pageIndex, int pageSize, out int totalRecords) => throw NotSupported();

    public override ProfileInfoCollection GetAllInactiveProfiles(ProfileAuthenticationOption authenticationOption, DateTime userInactiveSinceDate, int pageIndex, int pageSize, out int totalRecords) => throw NotSupported();

    public override ProfileInfoCollection FindProfilesByUserName(ProfileAuthenticationOption authenticationOption, string usernameToMatch, int pageIndex, int pageSize, out int totalRecords) {
      SecUtility.CheckParameter(ref usernameToMatch, true, true, false, 256, "username");
      throw NotSupported();
    }

    public override ProfileInfoCollection FindInactiveProfilesByUserName(ProfileAuthenticationOption authenticationOption, string usernameToMatch, DateTime userInactiveSinceDate, int pageIndex, int pageSize, out int totalRecords) {
      SecUtility.CheckParameter(ref usernameToMatch, true, true, false, 256, "username");
      throw NotSupported();
    }
  }
}
