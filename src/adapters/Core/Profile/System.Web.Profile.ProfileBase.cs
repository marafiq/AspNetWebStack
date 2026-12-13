// 4.8's ProfileBase (System.Web/Profile/HttpProfileBase.cs), ported. It lives in the adapters assembly because HttpContext.Profile
// and HttpContextBase.Profile return it; what 4.8 read from ProfileManager and <system.web><profile> (enabled, the providers, the
// "inherits" type and the property list built from configuration) is supplied by System.Web through ProfileBase.Runtime, set
// when System.Web loads. 4.8 compiled a typed ProfileCommon class (and ProfileGroup<name> classes) from <profile><properties>;
// this runtime compiles no such class, so Create returns an instance of the "inherits" type (ProfileBase by default) and
// GetProfileGroup returns a plain ProfileGroupBase over the group's properties. Code access security asserts are left out.
#nullable disable
using System.Collections;
using System.Configuration;
using System.Configuration.Provider;

namespace System.Web.Profile;

public class ProfileBase : SettingsBase
{
    // What ProfileBase needs from System.Web (ProfileManager and the <profile> section).
    internal abstract class ProfileRuntime
    {
        internal abstract bool Enabled { get; }

        // ProfileManager.Providers.
        internal abstract SettingsProviderCollection Providers { get; }

        // The "inherits" type (ProfileBase when none is configured); 4.8 created its compiled ProfileCommon, derived from it.
        internal abstract Type ProfileType { get; }

        // 4.8's InitializeStatic: the properties of the "inherits" type, dynamic properties and <properties> (with groups).
        internal abstract SettingsPropertyCollection BuildProperties();

        internal abstract ProfileBase CreateDefaultProfile();

        // ProfileManager.Provider.FindProfilesByUserName(All, userName, 0, 1): the first profile's dates, in UTC.
        internal abstract bool TryGetDates(string userName, out DateTime lastActivityDateUtc, out DateTime lastUpdatedDateUtc);
    }

    internal static ProfileRuntime Runtime;

    internal const string Profile_not_enabled = "Profile has not been enabled.";
    internal const string Profile_group_not_found = "The profile group '{0}' has not been defined.";
    internal const string Profile_anonoymous_not_allowed_to_set_property = "This property cannot be set for anonymous users.";

    private static bool ProfileEnabled => Runtime != null && Runtime.Enabled;

    //////////////////////////////////////////////////////////////////////
    // Public (instance) functions and properties

    public override object this[string propertyName]
    {
        get => GetInternal(propertyName);
        set => SetInternal(propertyName, value);
    }

    private object GetInternal(string propertyName) => base[propertyName];

    private void SetInternal(string propertyName, object value)
    {
        if (!_IsAuthenticated)
        {
            SettingsProperty p = s_Properties[propertyName];

            if (p != null)
            {
                bool fAllowAnonymous = (bool)p.Attributes["AllowAnonymous"];
                if (!fAllowAnonymous)
                    throw new ProviderException(Profile_anonoymous_not_allowed_to_set_property);
            }
        }

        base[propertyName] = value;
    }

    public object GetPropertyValue(string propertyName) { return this[propertyName]; }

    public void SetPropertyValue(string propertyName, object propertyValue) { this[propertyName] = propertyValue; }

    public ProfileGroupBase GetProfileGroup(string groupName)
    {
        ProfileGroupBase grp = groupName == null ? null : (ProfileGroupBase)_Groups[groupName];

        if (grp == null)
        {
            // 4.8 created the compiled ProfileGroup<groupName> class; here a group exists when a property is named "<groupName>.<name>".
            bool found = false;
            if (groupName != null && s_Properties != null)
            {
                string prefix = groupName + ".";
                foreach (SettingsProperty sp in s_Properties)
                {
                    if (sp.Name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                    {
                        found = true;
                        break;
                    }
                }
            }
            if (!found)
                throw new ProviderException(string.Format(Globalization.CultureInfo.CurrentCulture, Profile_group_not_found, groupName));

            grp = new ProfileGroupBase();
            grp.Init(this, groupName);
            _Groups[groupName] = grp;
        }

        return grp;
    }

    public ProfileBase()
    {
        if (!ProfileEnabled)
            throw new ProviderException(Profile_not_enabled);
        if (!s_Initialized)
            InitializeStatic();
    }

    public void Initialize(string username, bool isAuthenticated)
    {
        if (username != null)
            _UserName = username.Trim();
        else
            _UserName = username;
        SettingsContext sc = new SettingsContext();
        sc.Add("UserName", _UserName);
        sc.Add("IsAuthenticated", isAuthenticated);
        _IsAuthenticated = isAuthenticated;
        base.Initialize(sc, s_Properties, Runtime.Providers);
    }

    public override void Save()
    {
        base.Save();
        _IsDirty = false;
        _DatesRetrieved = false;
    }

    public string UserName => _UserName;

    public bool IsAnonymous => !_IsAuthenticated;

    public bool IsDirty
    {
        get
        {
            if (_IsDirty)
                return true;
            foreach (SettingsPropertyValue pv in PropertyValues)
            {
                if (pv.IsDirty)
                {
                    _IsDirty = true;
                    return true;
                }
            }
            return false;
        }
    }

    public DateTime LastActivityDate
    {
        get
        {
            if (!_DatesRetrieved)
                RetrieveDates();
            return _LastActivityDate.ToLocalTime();
        }
    }

    public DateTime LastUpdatedDate
    {
        get
        {
            if (!_DatesRetrieved)
                RetrieveDates();
            return _LastUpdatedDate.ToLocalTime();
        }
    }

    //////////////////////////////////////////////////////////////////////
    // static public Properties and functions

    public static ProfileBase Create(string username)
    {
        return Create(username, true);
    }

    public static ProfileBase Create(string username, bool isAuthenticated)
    {
        if (!ProfileEnabled)
            throw new ProviderException(Profile_not_enabled);
        InitializeStatic();
        if (s_SingletonInstance != null)
            return s_SingletonInstance;
        if (s_Properties.Count == 0)
        {
            lock (s_InitializeLock)
            {
                if (s_SingletonInstance == null)
                    s_SingletonInstance = Runtime.CreateDefaultProfile();
                return s_SingletonInstance;
            }
        }
        return CreateMyInstance(username, isAuthenticated);
    }

    public new static SettingsPropertyCollection Properties
    {
        get
        {
            InitializeStatic();
            return s_Properties;
        }
    }

    //////////////////////////////////////////////////////////////////////
    // Internal static functions and properties

    internal static ProfileBase SingletonInstance => s_SingletonInstance;

    // Forgets the property list built from configuration, so the next use builds it again.
    internal static void ResetStatic()
    {
        lock (s_InitializeLock)
        {
            s_Properties = null;
            s_InitializeException = null;
            s_Initialized = false;
            s_SingletonInstance = null;
        }
    }

    // 4.8 created BuildManager.GetProfileType() (the compiled ProfileCommon) when hosted; that class is not compiled here.
    private static ProfileBase CreateMyInstance(string username, bool isAuthenticated)
    {
        Type t = Runtime.ProfileType;
        ProfileBase hbc = (ProfileBase)Activator.CreateInstance(t);
        hbc.Initialize(username, isAuthenticated);
        return hbc;
    }

    private static void InitializeStatic()
    {
        if (!ProfileEnabled || s_Initialized)
        {
            if (s_InitializeException != null)
                throw s_InitializeException;
            return;
        }
        lock (s_InitializeLock)
        {
            if (s_Initialized)
            {
                if (s_InitializeException != null)
                    throw s_InitializeException;
                return;
            }

            try
            {
                s_Properties = Runtime.BuildProperties();
            }
            catch (Exception e)
            {
                if (s_InitializeException == null)
                    s_InitializeException = e;
            }
            // If there are no properties, create an empty collection.
            if (s_Properties == null)
                s_Properties = new SettingsPropertyCollection();
            // Make the properties collection read-only
            s_Properties.SetReadOnly();
            s_Initialized = true;
        }

        // Throw an exception if there was an exception during initialization
        if (s_InitializeException != null)
            throw s_InitializeException;
    }

    /////////////////////////////////////////////////////////////////////////////
    // Instance data
    private readonly Hashtable _Groups = new Hashtable(StringComparer.OrdinalIgnoreCase);
    private bool _IsAuthenticated = false;
    private string _UserName = null;
    private bool _IsDirty = false;
    private DateTime _LastActivityDate;
    private DateTime _LastUpdatedDate;
    private bool _DatesRetrieved;

    private void RetrieveDates()
    {
        if (_DatesRetrieved || Runtime == null)
            return;
        if (Runtime.TryGetDates(_UserName, out var lastActivity, out var lastUpdated))
        {
            _LastActivityDate = lastActivity;
            _LastUpdatedDate = lastUpdated;
            _DatesRetrieved = true;
        }
    }

    /////////////////////////////////////////////////////////////////////////////
    // Static data
    private static SettingsPropertyCollection s_Properties = null;
    private static readonly object s_InitializeLock = new object();
    private static Exception s_InitializeException = null;
    private static bool s_Initialized = false;
    private static ProfileBase s_SingletonInstance = null;
}
