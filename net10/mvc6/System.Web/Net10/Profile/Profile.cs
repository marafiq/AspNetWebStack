// 4.8's profile feature: ProfileManager (static facade over the configured ProfileProvider), ProfileProvider(Collection),
// ProfileInfo(Collection), ProfileModule, DefaultProfile, the event args and attributes, ported from reference source.
// ProfileBase itself is in the adapters assembly (HttpContext.Profile returns it); ProfileBaseRuntime below gives it the
// providers and the property list from <system.web><profile> (ProfileSection.GetAppSection). 4.8 compiled a typed ProfileCommon
// class from <properties>; this runtime does not, so profiles are read and written through ProfileBase's indexer,
// GetPropertyValue / SetPropertyValue and GetProfileGroup (or a class named in "inherits"). Hosting permission checks, ETW
// tracing and the PreStartInit-stage gates are left out.
#nullable disable
using System.Collections;
using System.Collections.Specialized;
using System.Configuration;
using System.Configuration.Provider;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Web.Compilation;
using System.Web.Configuration;
using System.Web.Hosting;
using System.Web.Security;
using System.Web.Util;

namespace System.Web.Profile {
  public enum ProfileAuthenticationOption {
    Anonymous = 0,
    Authenticated = 1,
    All = 2
  }

  public class DefaultProfile : ProfileBase {
    public DefaultProfile() { }
  }

  public abstract class ProfileProvider : SettingsProvider {
    protected ProfileProvider() { }
    public abstract int DeleteProfiles(ProfileInfoCollection profiles);
    public abstract int DeleteProfiles(string[] usernames);
    public abstract int DeleteInactiveProfiles(ProfileAuthenticationOption authenticationOption, DateTime userInactiveSinceDate);
    public abstract int GetNumberOfInactiveProfiles(ProfileAuthenticationOption authenticationOption, DateTime userInactiveSinceDate);
    public abstract ProfileInfoCollection GetAllProfiles(ProfileAuthenticationOption authenticationOption, int pageIndex, int pageSize, out int totalRecords);
    public abstract ProfileInfoCollection GetAllInactiveProfiles(ProfileAuthenticationOption authenticationOption, DateTime userInactiveSinceDate, int pageIndex, int pageSize, out int totalRecords);
    public abstract ProfileInfoCollection FindProfilesByUserName(ProfileAuthenticationOption authenticationOption, string usernameToMatch, int pageIndex, int pageSize, out int totalRecords);
    public abstract ProfileInfoCollection FindInactiveProfilesByUserName(ProfileAuthenticationOption authenticationOption, string usernameToMatch, DateTime userInactiveSinceDate, int pageIndex, int pageSize, out int totalRecords);
  }

  public sealed class ProfileProviderCollection : SettingsProviderCollection {
    public ProfileProviderCollection() { }

    public override void Add(ProviderBase provider) {
      if (provider == null) throw new ArgumentNullException(nameof(provider));
      if (provider is not ProfileProvider)
        throw new ArgumentException(MembershipSR.Format(MembershipSR.Provider_must_implement_type, typeof(ProfileProvider).ToString()), nameof(provider));
      base.Add(provider);
    }

    public new ProfileProvider this[string name] => (ProfileProvider)base[name];
  }

  [Serializable]
  public class ProfileInfo {
    public ProfileInfo(string username, bool isAnonymous, DateTime lastActivityDate, DateTime lastUpdatedDate, int size) {
      if (username != null) username = username.Trim();
      _UserName = username;
      if (lastActivityDate.Kind == DateTimeKind.Local) lastActivityDate = lastActivityDate.ToUniversalTime();
      _LastActivityDate = lastActivityDate;
      if (lastUpdatedDate.Kind == DateTimeKind.Local) lastUpdatedDate = lastUpdatedDate.ToUniversalTime();
      _LastUpdatedDate = lastUpdatedDate;
      _IsAnonymous = isAnonymous;
      _Size = size;
    }

    protected ProfileInfo() { }

    public virtual string UserName => _UserName;
    public virtual DateTime LastActivityDate => _LastActivityDate.ToLocalTime();
    public virtual DateTime LastUpdatedDate => _LastUpdatedDate.ToLocalTime();
    public virtual bool IsAnonymous => _IsAnonymous;
    public virtual int Size => _Size;

    string _UserName;
    DateTime _LastActivityDate;
    DateTime _LastUpdatedDate;
    bool _IsAnonymous;
    int _Size;
  }

  [Serializable]
  public sealed class ProfileInfoCollection : IEnumerable, ICollection {
    Hashtable _Hashtable;
    ArrayList _ArrayList;
    bool _ReadOnly;
    int _CurPos;
    int _NumBlanks;

    public ProfileInfoCollection() {
      _Hashtable = new Hashtable(10, StringComparer.CurrentCultureIgnoreCase);
      _ArrayList = new ArrayList();
    }

    public void Add(ProfileInfo profileInfo) {
      if (_ReadOnly) throw new NotSupportedException();
      if (profileInfo == null || profileInfo.UserName == null) throw new ArgumentNullException(nameof(profileInfo));
      _Hashtable.Add(profileInfo.UserName, _CurPos);
      _ArrayList.Add(profileInfo);
      _CurPos++;
    }

    public void Remove(string name) {
      if (_ReadOnly) throw new NotSupportedException();
      object pos = _Hashtable[name];
      if (pos == null) return;
      _Hashtable.Remove(name);
      _ArrayList[(int)pos] = null;
      _NumBlanks++;
    }

    public ProfileInfo this[string name] {
      get {
        object pos = _Hashtable[name];
        if (pos == null) return null;
        return _ArrayList[(int)pos] as ProfileInfo;
      }
    }

    public IEnumerator GetEnumerator() {
      DoCompact();
      return _ArrayList.GetEnumerator();
    }

    public void SetReadOnly() {
      if (_ReadOnly) return;
      _ReadOnly = true;
    }

    public void Clear() {
      if (_ReadOnly) throw new NotSupportedException();
      _Hashtable.Clear();
      _ArrayList.Clear();
      _CurPos = 0;
      _NumBlanks = 0;
    }

    public int Count => _Hashtable.Count;
    public bool IsSynchronized => false;
    public object SyncRoot => this;

    public void CopyTo(Array array, int index) {
      DoCompact();
      _ArrayList.CopyTo(array, index);
    }

    public void CopyTo(ProfileInfo[] array, int index) {
      DoCompact();
      _ArrayList.CopyTo(array, index);
    }

    void DoCompact() {
      if (_NumBlanks < 1) return;
      var al = new ArrayList(_CurPos - _NumBlanks);
      int firstBlankPos = -1;
      for (int iter = 0; iter < _CurPos; iter++) {
        if (_ArrayList[iter] != null) al.Add(_ArrayList[iter]);
        else if (firstBlankPos == -1) firstBlankPos = iter;
      }
      _NumBlanks = 0;
      _ArrayList = al;
      _CurPos = _ArrayList.Count;
      for (int iter = firstBlankPos; iter < _CurPos; iter++) {
        var profileInfo = _ArrayList[iter] as ProfileInfo;
        _Hashtable[profileInfo.UserName] = iter;
      }
    }
  }

  [AttributeUsage(AttributeTargets.Property)]
  public sealed class ProfileProviderAttribute : Attribute {
    readonly string _ProviderName;
    public ProfileProviderAttribute(string providerName) { _ProviderName = providerName; }
    public string ProviderName => _ProviderName;
  }

  [AttributeUsage(AttributeTargets.Property)]
  public sealed class SettingsAllowAnonymousAttribute : Attribute {
    readonly bool _Allow;
    public SettingsAllowAnonymousAttribute(bool allow) { _Allow = allow; }
    public bool Allow => _Allow;
    public override bool IsDefaultAttribute() => !_Allow;
  }

  [AttributeUsage(AttributeTargets.Property)]
  public sealed class CustomProviderDataAttribute : Attribute {
    readonly string _CustomProviderData;
    public CustomProviderDataAttribute(string customProviderData) { _CustomProviderData = customProviderData; }
    public string CustomProviderData => _CustomProviderData;
    public override bool IsDefaultAttribute() => string.IsNullOrEmpty(_CustomProviderData);
  }

  public delegate void ProfileEventHandler(object sender, ProfileEventArgs e);

  public sealed class ProfileEventArgs : EventArgs {
    readonly HttpContext _Context;
    public HttpContext Context => _Context;
    public ProfileBase Profile { get; set; }
    public ProfileEventArgs(HttpContext context) { _Context = context; }
  }

  public delegate void ProfileMigrateEventHandler(object sender, ProfileMigrateEventArgs e);

  public sealed class ProfileMigrateEventArgs : EventArgs {
    readonly HttpContext _Context;
    readonly string _AnonymousId;
    public HttpContext Context => _Context;
    public string AnonymousID => _AnonymousId;
    public ProfileMigrateEventArgs(HttpContext context, string anonymousId) {
      _Context = context;
      _AnonymousId = anonymousId;
    }
  }

  public delegate void ProfileAutoSaveEventHandler(object sender, ProfileAutoSaveEventArgs e);

  public sealed class ProfileAutoSaveEventArgs : EventArgs {
    readonly HttpContext _Context;
    bool _ContinueSave = true;
    public HttpContext Context => _Context;
    public bool ContinueWithProfileAutoSave { get => _ContinueSave; set => _ContinueSave = value; }
    public ProfileAutoSaveEventArgs(HttpContext context) { _Context = context; }
  }

  public static class ProfileManager {
    static readonly ProfilePropertySettingsCollection s_dynamicProperties = new ProfilePropertySettingsCollection();

    internal static ProfilePropertySettingsCollection DynamicProfileProperties => s_dynamicProperties;

    // 4.8 only allows this from a PreApplicationStart method (BuildManager.ThrowIfPreAppStartNotRunning); here it is refused
    // once the profile property list has been built, which is when 4.8's check would have failed too.
    public static void AddDynamicProfileProperty(ProfilePropertySettings property) {
      if (ProfileBaseRuntime.PropertiesBuilt) throw new InvalidOperationException(ProfileSR.MethodCanOnlyBeCalledBeforeAppStart);
      s_dynamicProperties.Add(property);
    }

    public static bool DeleteProfile(string username) {
      SecUtility.CheckParameter(ref username, true, true, true, 0, "username");
      return Provider.DeleteProfiles(new string[] { username }) != 0;
    }

    public static int DeleteProfiles(ProfileInfoCollection profiles) {
      if (profiles == null) throw new ArgumentNullException(nameof(profiles));
      if (profiles.Count < 1) throw new ArgumentException(MembershipSR.Format(ProfileSR.Parameter_collection_empty, "profiles"), nameof(profiles));
      foreach (ProfileInfo pi in profiles) {
        string username = pi.UserName;
        SecUtility.CheckParameter(ref username, true, true, true, 0, "UserName");
      }
      return Provider.DeleteProfiles(profiles);
    }

    public static int DeleteProfiles(string[] usernames) {
      SecUtility.CheckArrayParameter(ref usernames, true, true, true, 0, "usernames");
      return Provider.DeleteProfiles(usernames);
    }

    public static int DeleteInactiveProfiles(ProfileAuthenticationOption authenticationOption, DateTime userInactiveSinceDate)
      => Provider.DeleteInactiveProfiles(authenticationOption, userInactiveSinceDate);

    public static int GetNumberOfProfiles(ProfileAuthenticationOption authenticationOption)
      => Provider.GetNumberOfInactiveProfiles(authenticationOption, DateTime.Now.AddDays(1));

    public static int GetNumberOfInactiveProfiles(ProfileAuthenticationOption authenticationOption, DateTime userInactiveSinceDate)
      => Provider.GetNumberOfInactiveProfiles(authenticationOption, userInactiveSinceDate);

    public static ProfileInfoCollection GetAllProfiles(ProfileAuthenticationOption authenticationOption)
      => Provider.GetAllProfiles(authenticationOption, 0, int.MaxValue, out _);

    public static ProfileInfoCollection GetAllProfiles(ProfileAuthenticationOption authenticationOption, int pageIndex, int pageSize, out int totalRecords)
      => Provider.GetAllProfiles(authenticationOption, pageIndex, pageSize, out totalRecords);

    public static ProfileInfoCollection GetAllInactiveProfiles(ProfileAuthenticationOption authenticationOption, DateTime userInactiveSinceDate)
      => Provider.GetAllInactiveProfiles(authenticationOption, userInactiveSinceDate, 0, int.MaxValue, out _);

    public static ProfileInfoCollection GetAllInactiveProfiles(ProfileAuthenticationOption authenticationOption, DateTime userInactiveSinceDate, int pageIndex, int pageSize, out int totalRecords)
      => Provider.GetAllInactiveProfiles(authenticationOption, userInactiveSinceDate, pageIndex, pageSize, out totalRecords);

    public static ProfileInfoCollection FindProfilesByUserName(ProfileAuthenticationOption authenticationOption, string usernameToMatch) {
      SecUtility.CheckParameter(ref usernameToMatch, true, true, false, 0, "usernameToMatch");
      return Provider.FindProfilesByUserName(authenticationOption, usernameToMatch, 0, int.MaxValue, out _);
    }

    public static ProfileInfoCollection FindProfilesByUserName(ProfileAuthenticationOption authenticationOption, string usernameToMatch, int pageIndex, int pageSize, out int totalRecords) {
      if (pageIndex < 0) throw new ArgumentException(MembershipSR.PageIndex_bad, nameof(pageIndex));
      if (pageSize < 1) throw new ArgumentException(MembershipSR.PageSize_bad, nameof(pageSize));
      SecUtility.CheckParameter(ref usernameToMatch, true, true, false, 0, "usernameToMatch");
      return Provider.FindProfilesByUserName(authenticationOption, usernameToMatch, pageIndex, pageSize, out totalRecords);
    }

    public static ProfileInfoCollection FindInactiveProfilesByUserName(ProfileAuthenticationOption authenticationOption, string usernameToMatch, DateTime userInactiveSinceDate) {
      SecUtility.CheckParameter(ref usernameToMatch, true, true, false, 0, "usernameToMatch");
      return Provider.FindInactiveProfilesByUserName(authenticationOption, usernameToMatch, userInactiveSinceDate, 0, int.MaxValue, out _);
    }

    public static ProfileInfoCollection FindInactiveProfilesByUserName(ProfileAuthenticationOption authenticationOption, string usernameToMatch, DateTime userInactiveSinceDate, int pageIndex, int pageSize, out int totalRecords) {
      if (pageIndex < 0) throw new ArgumentException(MembershipSR.PageIndex_bad, nameof(pageIndex));
      if (pageSize < 1) throw new ArgumentException(MembershipSR.PageSize_bad, nameof(pageSize));
      SecUtility.CheckParameter(ref usernameToMatch, true, true, false, 0, "usernameToMatch");
      return Provider.FindInactiveProfilesByUserName(authenticationOption, usernameToMatch, userInactiveSinceDate, pageIndex, pageSize, out totalRecords);
    }

    public static bool Enabled {
      get {
        if (!s_Initialized && !s_InitializedEnabled) InitializeEnabled(false);
        return s_Enabled;
      }
    }

    public static string ApplicationName {
      get => Provider.ApplicationName;
      set => Provider.ApplicationName = value;
    }

    public static bool AutomaticSaveEnabled {
      get {
        InitializeEnabled(false);
        return s_AutomaticSaveEnabled;
      }
    }

    public static ProfileProvider Provider {
      get {
        Initialize(true);
        if (s_Provider == null) throw new InvalidOperationException(ProfileSR.Profile_default_provider_not_found);
        return s_Provider;
      }
    }

    public static ProfileProviderCollection Providers {
      get {
        Initialize(true);
        return s_Providers;
      }
    }

    static void InitializeEnabled(bool initProviders) {
      if (!s_Initialized || !s_InitializedProviders || !s_InitializeDefaultProvider) {
        lock (s_Lock) {
          if (!s_Initialized || !s_InitializedProviders || !s_InitializeDefaultProvider) {
            try {
              ProfileSection config = ProfileSection.GetAppSection();
              if (!s_InitializedEnabled) {
                s_Enabled = config.Enabled;
                s_AutomaticSaveEnabled = s_Enabled && config.AutomaticSaveEnabled;
                s_InitializedEnabled = true;
              }
              if (initProviders && s_Enabled && (!s_InitializedProviders || !s_InitializeDefaultProvider)) InitProviders(config);
            }
            catch (Exception e) {
              s_InitException = e;
            }
            s_Initialized = true;
          }
        }
      }
    }

    static void Initialize(bool throwIfNotEnabled) {
      InitializeEnabled(true);
      if (s_InitException != null) throw s_InitException;
      if (throwIfNotEnabled && !s_Enabled) throw new ProviderException(ProfileSR.Profile_not_enabled);
    }

    static void InitProviders(ProfileSection config) {
      if (!s_InitializedProviders) {
        s_Providers = new ProfileProviderCollection();
        if (config.Providers != null) ProvidersHelper.InstantiateProviders(config.Providers, s_Providers, typeof(ProfileProvider));
        s_InitializedProviders = true;
      }
      if (!s_InitializeDefaultProvider) {
        s_Providers.SetReadOnly();
        if (config.DefaultProvider == null) throw new ProviderException(ProfileSR.Profile_default_provider_not_specified);
        s_Provider = s_Providers[config.DefaultProvider];
        if (s_Provider == null)
          throw new ConfigurationErrorsException(ProfileSR.Profile_default_provider_not_found, config.ElementInformation.Properties["providers"]?.Source ?? config.SourceFile, config.ElementInformation.Properties["providers"]?.LineNumber ?? 0);
        s_InitializeDefaultProvider = true;
      }
    }

    static ProfileProvider s_Provider;
    static ProfileProviderCollection s_Providers;
    static bool s_Enabled;
    static bool s_Initialized;
    static bool s_InitializedProviders;
    static bool s_InitializeDefaultProvider;
    static readonly object s_Lock = new object();
    static Exception s_InitException;
    static bool s_InitializedEnabled;
    static bool s_AutomaticSaveEnabled;
  }

  public sealed class ProfileModule : IHttpModule {
    ProfileEventHandler _eventHandler;
    ProfileMigrateEventHandler _MigrateEventHandler;
    ProfileAutoSaveEventHandler _AutoSaveEventHandler;

    public ProfileModule() { }

    public event ProfileEventHandler Personalize {
      add { _eventHandler += value; }
      remove { _eventHandler -= value; }
    }

    public event ProfileMigrateEventHandler MigrateAnonymous {
      add { _MigrateEventHandler += value; }
      remove { _MigrateEventHandler -= value; }
    }

    public event ProfileAutoSaveEventHandler ProfileAutoSaving {
      add { _AutoSaveEventHandler += value; }
      remove { _AutoSaveEventHandler -= value; }
    }

    public void Dispose() { }

    public void Init(HttpApplication app) {
      if (ProfileManager.Enabled) {
        app.AcquireRequestState += OnEnter;
        if (ProfileManager.AutomaticSaveEnabled) app.EndRequest += OnLeave;
      }
    }

    void OnPersonalize(ProfileEventArgs e) {
      _eventHandler?.Invoke(this, e);
      if (e.Profile != null) {
        e.Context._Profile = e.Profile;
        return;
      }
      e.Context._ProfileDelayLoad = true;
    }

    void OnEnter(object source, EventArgs eventArgs) {
      HttpContext context = ((HttpApplication)source).Context;
      OnPersonalize(new ProfileEventArgs(context));
      if (context.Request.IsAuthenticated && !string.IsNullOrEmpty(context.Request.AnonymousID) && _MigrateEventHandler != null) {
        var e = new ProfileMigrateEventArgs(context, context.Request.AnonymousID);
        _MigrateEventHandler(this, e);
      }
    }

    void OnLeave(object source, EventArgs eventArgs) {
      var app = (HttpApplication)source;
      HttpContext context = app.Context;
      if (context._Profile == null || (object)context._Profile == ProfileBase.SingletonInstance) return;
      if (_AutoSaveEventHandler != null) {
        var args = new ProfileAutoSaveEventArgs(context);
        _AutoSaveEventHandler(this, args);
        if (!args.ContinueWithProfileAutoSave) return;
      }
      context.Profile.Save();
    }
  }

  // What ProfileBase (in the adapters assembly) reads from ProfileManager and <profile>: 4.8's ProfileBase.InitializeStatic,
  // InheritsFromType and RetrieveDates.
  internal sealed class ProfileBaseRuntime : ProfileBase.ProfileRuntime {
    internal static volatile bool PropertiesBuilt;

    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Init() => ProfileBase.Runtime = new ProfileBaseRuntime();

    internal override bool Enabled => ProfileManager.Enabled;

    internal override SettingsProviderCollection Providers => ProfileManager.Providers;

    internal override ProfileBase CreateDefaultProfile() => new DefaultProfile();

    internal override bool TryGetDates(string userName, out DateTime lastActivityDateUtc, out DateTime lastUpdatedDateUtc) {
      lastActivityDateUtc = lastUpdatedDateUtc = default;
      ProfileInfoCollection coll = ProfileManager.Provider.FindProfilesByUserName(ProfileAuthenticationOption.All, userName, 0, 1, out _);
      foreach (ProfileInfo p in coll) {
        lastActivityDateUtc = p.LastActivityDate.ToUniversalTime();
        lastUpdatedDateUtc = p.LastUpdatedDate.ToUniversalTime();
        return true;
      }
      return false;
    }

    internal override Type ProfileType => InheritsFromType;

    static Type InheritsFromType {
      get {
        if (!ProfileManager.Enabled) return typeof(DefaultProfile);
        ProfileSection config = ProfileSection.GetAppSection();
        string inheritsType = config.Inherits?.Trim();
        if (string.IsNullOrEmpty(inheritsType)) return typeof(ProfileBase);
        Type t = BuildManager.GetType(inheritsType, true, true);
        if (!typeof(ProfileBase).IsAssignableFrom(t))
          throw new ConfigurationErrorsException(ProfileSR.Wrong_profile_base_type, null, Source(config, "inherits"), Line(config, "inherits"));
        return t;
      }
    }

    static string Source(ConfigurationElement e, string property) => e.ElementInformation.Properties[property]?.Source ?? (e as ProfileSection)?.SourceFile;
    static int Line(ConfigurationElement e, string property) => e.ElementInformation.Properties[property]?.LineNumber ?? 0;

    internal override SettingsPropertyCollection BuildProperties() {
      PropertiesBuilt = true;
      var properties = new SettingsPropertyCollection();
      ProfileSection config = ProfileSection.GetAppSection();
      bool fAnonEnabled = HostingEnvironment.IsHosted ? AnonymousIdentificationModule.Enabled : true;
      Type baseType = InheritsFromType;

      // Step 0: Add all dynamic profile properties set programatically during PreAppStart
      AddPropertySettingsFromConfig(properties, baseType, fAnonEnabled, ProfileManager.DynamicProfileProperties, null);

      // Step 1: Add Properties from the base class (if not ProfileBase)
      if (baseType != typeof(ProfileBase)) {
        // Step 2: Construct a hashtable containing a list of all the property-names in the ProfileBase type
        PropertyInfo[] baseProps = typeof(ProfileBase).GetProperties();
        var baseProperties = new NameValueCollection(baseProps.Length);
        foreach (PropertyInfo baseProp in baseProps) baseProperties.Add(baseProp.Name, string.Empty);

        // Step 3: For each property in the derived class, add it to the properties.
        PropertyInfo[] props = baseType.GetProperties();
        foreach (PropertyInfo prop in props) {
          if (baseProperties[prop.Name] != null) continue; // in the base class

          ProfileProvider prov = ProfileManager.Provider;
          bool readOnly = false;
          SettingsSerializeAs serializeAs = SettingsSerializeAs.ProviderSpecific;
          string defaultValue = string.Empty;
          bool allowAnonymous = false;
          string customData = null;

          // Step 4: For the property, get the attributes
          Attribute[] attribs = Attribute.GetCustomAttributes(prop, true);
          foreach (Attribute attrib in attribs) {
            if (attrib is SettingsSerializeAsAttribute ssa) {
              serializeAs = ssa.SerializeAs;
            }
            else if (attrib is SettingsAllowAnonymousAttribute saa) {
              allowAnonymous = saa.Allow;
              if (!fAnonEnabled && allowAnonymous)
                throw new ConfigurationErrorsException(MembershipSR.Format(ProfileSR.Annoymous_id_module_not_enabled, prop.Name), Source(config, "inherits"), Line(config, "inherits"));
            }
            else if (attrib is System.ComponentModel.ReadOnlyAttribute roa) {
              readOnly = roa.IsReadOnly;
            }
            else if (attrib is DefaultSettingValueAttribute dsva) {
              defaultValue = dsva.Value;
            }
            else if (attrib is CustomProviderDataAttribute cpda) {
              customData = cpda.CustomProviderData;
            }
            else if (attrib is ProfileProviderAttribute ppa) {
              prov = ProfileManager.Providers[ppa.ProviderName];
              if (prov == null)
                throw new ConfigurationErrorsException(MembershipSR.Format(ProfileSR.Profile_provider_not_found, ppa.ProviderName), Source(config, "inherits"), Line(config, "inherits"));
            }
          }

          // Step 5: Add the property
          var settings = new SettingsAttributeDictionary();
          settings.Add("AllowAnonymous", allowAnonymous);
          if (!string.IsNullOrEmpty(customData)) settings.Add("CustomProviderData", customData);
          properties.Add(new SettingsProperty(prop.Name, prop.PropertyType, prov, readOnly, defaultValue, serializeAs, settings, false, true));
        }
      }

      // Step 6: Add all properties from config
      if (config.PropertySettings != null) {
        AddPropertySettingsFromConfig(properties, baseType, fAnonEnabled, config.PropertySettings, null);
        foreach (ProfileGroupSettings pgs in config.PropertySettings.GroupSettings)
          AddPropertySettingsFromConfig(properties, baseType, fAnonEnabled, pgs.PropertySettings, pgs.Name);
      }
      return properties;
    }

    static void AddPropertySettingsFromConfig(SettingsPropertyCollection properties, Type baseType, bool fAnonEnabled, ProfilePropertySettingsCollection settingsCollection, string groupName) {
      foreach (ProfilePropertySettings pps in settingsCollection) {
        string name = groupName != null ? groupName + "." + pps.Name : pps.Name;
        if (baseType != typeof(ProfileBase) && properties[name] != null)
          throw new ConfigurationErrorsException(ProfileSR.Profile_property_already_added, null, Source(pps, "name"), Line(pps, "name"));

        try {
          if (pps.TypeInternal == null) pps.TypeInternal = ResolvePropertyType(pps.Type);
        }
        catch (Exception e) {
          throw new ConfigurationErrorsException(MembershipSR.Format(ProfileSR.Profile_could_not_create_type, e.Message), e, Source(pps, "type"), Line(pps, "type"));
        }
        if (!fAnonEnabled && pps.AllowAnonymous)
          throw new ConfigurationErrorsException(MembershipSR.Format(ProfileSR.Annoymous_id_module_not_enabled, pps.Name), Source(pps, "allowAnonymous"), Line(pps, "allowAnonymous"));

        SetProviderForProperty(pps);

        // Providers that use NetDataContractSerializer do not require Serializable attributes any longer, only enforce this for the SqlProfileProvider
        bool requireSerializationCheck = pps.ProviderInternal == null || pps.ProviderInternal.GetType() == typeof(SqlProfileProvider);
        if (requireSerializationCheck && pps.SerializeAs == SerializationMode.Binary && !pps.TypeInternal.IsSerializable)
          throw new ConfigurationErrorsException(MembershipSR.Format(ProfileSR.Property_not_serializable, pps.Name), Source(pps, "serializeAs"), Line(pps, "serializeAs"));

        var settings = new SettingsAttributeDictionary();
        settings.Add("AllowAnonymous", pps.AllowAnonymous);
        if (!string.IsNullOrEmpty(pps.CustomProviderData)) settings.Add("CustomProviderData", pps.CustomProviderData);
        properties.Add(new SettingsProperty(name, pps.TypeInternal, pps.ProviderInternal, pps.ReadOnly, pps.DefaultValue, (SettingsSerializeAs)pps.SerializeAs, settings, false, true));
      }
    }

    static void SetProviderForProperty(ProfilePropertySettings pps) {
      if (string.IsNullOrEmpty(pps.Provider)) pps.ProviderInternal = ProfileManager.Provider; // Use default provider
      else pps.ProviderInternal = ProfileManager.Providers[pps.Provider]; // Use specified provider

      if (pps.ProviderInternal == null)
        throw new ConfigurationErrorsException(MembershipSR.Format(ProfileSR.Profile_provider_not_found, pps.Provider), Source(pps, "provider"), Line(pps, "provider"));
    }

    static Type ResolvePropertyTypeForCommonTypes(string typeName) => typeName switch {
      "string" => typeof(string),
      "byte" or "int8" => typeof(byte),
      "boolean" or "bool" => typeof(bool),
      "char" => typeof(char),
      "int" or "integer" or "int32" => typeof(int),
      "date" or "datetime" => typeof(DateTime),
      "decimal" => typeof(decimal),
      "double" or "float64" => typeof(double),
      "float" or "float32" => typeof(float),
      "long" or "int64" => typeof(long),
      "short" or "int16" => typeof(short),
      "single" => typeof(float),
      "uint16" or "ushort" => typeof(ushort),
      "uint32" or "uint" => typeof(uint),
      "ulong" or "uint64" => typeof(ulong),
      "object" => typeof(object),
      _ => null,
    };

    static Type ResolvePropertyType(string typeName) {
      Type t = ResolvePropertyTypeForCommonTypes(typeName.ToLower(CultureInfo.InvariantCulture));
      if (t != null) return t;
      t = BuildManager.GetType(typeName, false, true);
      if (t != null) return t;
      // 4.8's root web.config referenced mscorlib, System, System.Configuration, System.Core, System.Data and System.Xml for
      // every app, so a property type="System.Collections.Specialized.StringCollection" (System.dll) resolved without an
      // assembly name. On .NET 10 those are framework facades; try them by name.
      if (typeName.IndexOf(',') < 0) {
        foreach (string asm in s_frameworkAssemblies) {
          try {
            t = Type.GetType(typeName + ", " + asm, false, true);
          }
          catch (Exception e) when (e is IOException or BadImageFormatException) {
            t = null;
          }
          if (t != null) return t;
        }
      }
      return BuildManager.GetType(typeName, true, true);
    }

    static readonly string[] s_frameworkAssemblies = { "System", "System.Core", "System.Configuration", "System.Data", "System.Xml", "System.Drawing", "System.Runtime.Serialization" };
  }

  internal static class ProfileSR {
    internal const string Profile_not_enabled = "Profile has not been enabled.";
    internal const string Profile_default_provider_not_found = "The profile default provider was not found.";
    internal const string Profile_default_provider_not_specified = "The default profile provider not specified.";
    internal const string Profile_provider_not_found = "The profile provider was not found '{0}'";
    internal const string Profile_property_already_added = "This profile property has already been defined.";
    internal const string Profile_could_not_create_type = "Attempting to load this property's type resulted in the following error: {0}";
    internal const string Profile_name_can_not_be_empty = "Profile property and group names must not be empty.";
    internal const string Profile_name_can_not_contain_period = "Profile property and group names must not contain '.'.";
    internal const string Annoymous_id_module_not_enabled = "The Profile property '{0}' allows anonymous users to store data. This requires that the AnonymousIdentification feature be enabled.";
    internal const string Property_not_serializable = "The type for the property '{0}' cannot be serialized using the binary serializer, since the type is not marked as serializable.";
    internal const string Wrong_profile_base_type = "The type specified in the configuration property \"inherits\" must inherit from the type System.Web.Profile.HttpProfileBase";
    internal const string Parameter_collection_empty = "The collection parameter '{0}' should not be empty.";
    internal const string Clear_not_valid = "Cannot specify <clear> on this node.";
    internal const string Nested_group_not_valid = "Cannot nest the <group> element.";
    internal const string Config_base_cannot_remove_inherited_items = "Inherited items may not be removed.";
    internal const string ProfileSqlProvider_description = "SQL profile provider.";
    internal const string MethodCanOnlyBeCalledBeforeAppStart = "This method can only be called during the application's pre-start initialization phase. Use PreApplicationStartMethodAttribute to declare a method that will be invoked in that phase.";
  }
}
