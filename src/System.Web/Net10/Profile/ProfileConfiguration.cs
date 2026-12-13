// 4.8's <system.web><profile> section (ProfileSection, its <properties> collection with <group> elements, and the property
// settings), ported from reference source, plus the health-monitoring ProfileSettings(Collection) that share the name. As with
// MembershipSection, this runtime reads <system.web> itself: ProfileSection.GetAppSection() takes <profile> from the
// application's root web.config over 4.8's root web.config default (AspNetSqlProfileProvider). The section is
// application-level in 4.8 (MachineToApplication). The compilation hash 4.8 kept for ProfileCommon is left out.
#nullable disable
using System.Collections.Generic;
using System.ComponentModel;
using System.Configuration;
using System.Linq;
using System.Web.Profile;
using System.Xml;
using System.Xml.Linq;

namespace System.Web.Configuration {
  public enum SerializationMode {
    String = 0,
    Xml = 1,
    Binary = 2,
    ProviderSpecific = 3
  }

  internal sealed class ProfilePropertyNameValidator : ConfigurationValidatorBase {
    public override bool CanValidate(Type type) => type == typeof(string);

    public override void Validate(object value) {
      if (value == null) throw new ArgumentNullException(nameof(value));
      string s = value as string;
      if (s != null) s = s.Trim();
      if (string.IsNullOrEmpty(s)) throw new ArgumentException(ProfileSR.Profile_name_can_not_be_empty);
      if (s.Contains('.')) throw new ArgumentException(ProfileSR.Profile_name_can_not_contain_period);
    }

    internal static ProfilePropertyNameValidator SingletonInstance = new ProfilePropertyNameValidator();
  }

  public sealed class ProfileSection : ConfigurationSection {
    internal const string DefaultProviderName = "AspNetSqlProfileProvider";
    static readonly ConfigurationPropertyCollection _properties;
    static readonly ConfigurationProperty _propEnabled = new("enabled", typeof(bool), true, ConfigurationPropertyOptions.None);
    static readonly ConfigurationProperty _propDefaultProvider = new("defaultProvider", typeof(string), DefaultProviderName, null, StdValidatorsAndConverters.NonEmptyStringValidator, ConfigurationPropertyOptions.None);
    static readonly ConfigurationProperty _propProviders = new("providers", typeof(ProviderSettingsCollection), null, ConfigurationPropertyOptions.None);
    static readonly ConfigurationProperty _propProfile = new("properties", typeof(RootProfilePropertySettingsCollection), null, ConfigurationPropertyOptions.IsDefaultCollection);
    static readonly ConfigurationProperty _propInherits = new("inherits", typeof(string), string.Empty, ConfigurationPropertyOptions.None);
    static readonly ConfigurationProperty _propAutomaticSaveEnabled = new("automaticSaveEnabled", typeof(bool), true, ConfigurationPropertyOptions.None);

    static ProfileSection() {
      _properties = new ConfigurationPropertyCollection { _propEnabled, _propDefaultProvider, _propProviders, _propProfile, _propInherits, _propAutomaticSaveEnabled };
    }

    public ProfileSection() { }

    protected override ConfigurationPropertyCollection Properties => _properties;

    [ConfigurationProperty("automaticSaveEnabled", DefaultValue = true)]
    public bool AutomaticSaveEnabled { get => (bool)base[_propAutomaticSaveEnabled]; set => base[_propAutomaticSaveEnabled] = value; }

    [ConfigurationProperty("enabled", DefaultValue = true)]
    public bool Enabled { get => (bool)base[_propEnabled]; set => base[_propEnabled] = value; }

    [ConfigurationProperty("defaultProvider", DefaultValue = DefaultProviderName)]
    [StringValidator(MinLength = 1)]
    public string DefaultProvider { get => (string)base[_propDefaultProvider]; set => base[_propDefaultProvider] = value; }

    [ConfigurationProperty("inherits", DefaultValue = "")]
    public string Inherits { get => (string)base[_propInherits]; set => base[_propInherits] = value; }

    [ConfigurationProperty("providers")]
    public ProviderSettingsCollection Providers => (ProviderSettingsCollection)base[_propProviders];

    [ConfigurationProperty("properties")]
    public RootProfilePropertySettingsCollection PropertySettings => (RootProfilePropertySettingsCollection)base[_propProfile];

    internal string SourceFile { get; set; }

    static readonly object _lock = new();
    static ProfileSection _appSection;

    // 4.8's RuntimeConfig.GetAppConfig().Profile (MTConfigUtil.GetProfileAppConfig). Read once, as 4.8 did.
    internal static ProfileSection GetAppSection() {
      if (_appSection != null) return _appSection;
      lock (_lock) return _appSection ??= AppConfigSections.Load("profile", () => new ProfileSection(), DefaultProviders(), (s, f) => s.SourceFile = f);
    }

    internal static void ResetAppSection() { lock (_lock) _appSection = null; }

    static IEnumerable<XElement> DefaultProviders() {
      yield return new XElement("add",
        new XAttribute("name", DefaultProviderName),
        new XAttribute("type", typeof(SqlProfileProvider).AssemblyQualifiedName),
        new XAttribute("connectionStringName", "LocalSqlServer"),
        new XAttribute("applicationName", "/"));
    }

    internal void Deserialize(XmlReader reader) => DeserializeSection(reader);
  }

  [ConfigurationCollection(typeof(ProfilePropertySettings))]
  public class ProfilePropertySettingsCollection : ConfigurationElementCollection {
    static readonly ConfigurationPropertyCollection _properties = new();

    protected override ConfigurationPropertyCollection Properties => _properties;

    public ProfilePropertySettingsCollection() { }

    protected virtual bool AllowClear => false;

    protected override bool ThrowOnDuplicate => true;

    protected override bool OnDeserializeUnrecognizedElement(string elementName, XmlReader reader) {
      if (!AllowClear) {
        if (elementName == "clear") throw new ConfigurationErrorsException(ProfileSR.Clear_not_valid, reader);
      }
      if (elementName == "group") throw new ConfigurationErrorsException(ProfileSR.Nested_group_not_valid, reader);
      return base.OnDeserializeUnrecognizedElement(elementName, reader);
    }

    public string[] AllKeys => BaseGetAllKeys().Select(k => (string)k).ToArray();

    public new ProfilePropertySettings this[string name] => (ProfilePropertySettings)BaseGet(name);

    public ProfilePropertySettings this[int index] {
      get => (ProfilePropertySettings)BaseGet(index);
      set {
        if (BaseGet(index) != null) BaseRemoveAt(index);
        BaseAdd(index, value);
      }
    }

    protected override ConfigurationElement CreateNewElement() => new ProfilePropertySettings();

    protected override object GetElementKey(ConfigurationElement element) => ((ProfilePropertySettings)element).Name;

    public void Add(ProfilePropertySettings propertySettings) => BaseAdd(propertySettings);
    public ProfilePropertySettings Get(int index) => (ProfilePropertySettings)BaseGet(index);
    public ProfilePropertySettings Get(string name) => (ProfilePropertySettings)BaseGet(name);
    public string GetKey(int index) => (string)BaseGetKey(index);
    public void Remove(string name) => BaseRemove(name);
    public void RemoveAt(int index) => BaseRemoveAt(index);
    public void Set(ProfilePropertySettings propertySettings) => BaseAdd(propertySettings, false);
    public int IndexOf(ProfilePropertySettings propertySettings) => BaseIndexOf(propertySettings);
    public void Clear() => BaseClear();
  }

  [ConfigurationCollection(typeof(ProfilePropertySettings))]
  public sealed class RootProfilePropertySettingsCollection : ProfilePropertySettingsCollection {
    readonly ProfileGroupSettingsCollection _propGroups = new();
    static readonly ConfigurationPropertyCollection _properties = new();

    protected override ConfigurationPropertyCollection Properties => _properties;

    public RootProfilePropertySettingsCollection() { }

    protected override bool AllowClear => true;

    protected override bool ThrowOnDuplicate => true;

    protected override bool OnDeserializeUnrecognizedElement(string elementName, XmlReader reader) {
      bool handled;
      if (elementName == "group") {
        ProfileGroupSettings curGroupSettings = null;
        string name = reader.GetAttribute("name");
        ProfileGroupSettingsCollection groupCollection = GroupSettings;
        if (name != null) curGroupSettings = groupCollection[name];
        var newGroupSettings = new ProfileGroupSettings();
        newGroupSettings.InternalReset(curGroupSettings);
        newGroupSettings.InternalDeserialize(reader, false);
        groupCollection.AddOrReplace(newGroupSettings);
        handled = true;
      }
      else {
        if (elementName == "clear") GroupSettings.Clear();
        handled = base.OnDeserializeUnrecognizedElement(elementName, reader);
      }
      return handled;
    }

    protected override bool IsModified() => base.IsModified() || GroupSettings.InternalIsModified();

    protected override void ResetModified() {
      base.ResetModified();
      GroupSettings.InternalResetModified();
    }

    public override bool Equals(object rootProfilePropertySettingsCollection) {
      var o = rootProfilePropertySettingsCollection as RootProfilePropertySettingsCollection;
      return o != null && base.Equals(o) && Equals(GroupSettings, o.GroupSettings);
    }

    public override int GetHashCode() {
      int h1 = base.GetHashCode(), h2 = GroupSettings.GetHashCode();
      return ((h1 << 5) + h1) ^ h2; // 4.8's HashCodeCombiner.CombineHashCodes
    }

    protected override void Reset(ConfigurationElement parentElement) {
      var parent = parentElement as RootProfilePropertySettingsCollection;
      base.Reset(parentElement);
      GroupSettings.InternalReset(parent?.GroupSettings);
    }

    protected override void Unmerge(ConfigurationElement sourceElement, ConfigurationElement parentElement, ConfigurationSaveMode saveMode) {
      var parent = parentElement as RootProfilePropertySettingsCollection;
      var source = sourceElement as RootProfilePropertySettingsCollection;
      base.Unmerge(sourceElement, parentElement, saveMode);
      GroupSettings.InternalUnMerge(source.GroupSettings, parent?.GroupSettings, saveMode);
    }

    protected override bool SerializeElement(XmlWriter writer, bool serializeCollectionKey) {
      bool dataToWrite = false;
      if (base.SerializeElement(null, false) || GroupSettings.InternalSerialize(null, false)) {
        dataToWrite |= base.SerializeElement(writer, false);
        dataToWrite |= GroupSettings.InternalSerialize(writer, false);
      }
      return dataToWrite;
    }

    [ConfigurationProperty("group")]
    public ProfileGroupSettingsCollection GroupSettings => _propGroups;
  }

  public sealed class ProfilePropertySettings : ConfigurationElement {
    static readonly ConfigurationPropertyCollection _properties;
    static readonly ConfigurationProperty _propName = new("name", typeof(string), null, null, ProfilePropertyNameValidator.SingletonInstance, ConfigurationPropertyOptions.IsRequired | ConfigurationPropertyOptions.IsKey);
    static readonly ConfigurationProperty _propReadOnly = new("readOnly", typeof(bool), false, ConfigurationPropertyOptions.None);
    static readonly ConfigurationProperty _propSerializeAs = new("serializeAs", typeof(SerializationMode), SerializationMode.ProviderSpecific, ConfigurationPropertyOptions.None);
    static readonly ConfigurationProperty _propProviderName = new("provider", typeof(string), "", ConfigurationPropertyOptions.None);
    static readonly ConfigurationProperty _propDefaultValue = new("defaultValue", typeof(string), "", ConfigurationPropertyOptions.None);
    static readonly ConfigurationProperty _propType = new("type", typeof(string), "string", ConfigurationPropertyOptions.IsTypeStringTransformationRequired);
    static readonly ConfigurationProperty _propAllowAnonymous = new("allowAnonymous", typeof(bool), false, ConfigurationPropertyOptions.None);
    static readonly ConfigurationProperty _propCustomProviderData = new("customProviderData", typeof(string), "", ConfigurationPropertyOptions.None);

    static ProfilePropertySettings() {
      _properties = new ConfigurationPropertyCollection { _propName, _propReadOnly, _propSerializeAs, _propProviderName, _propDefaultValue, _propType, _propAllowAnonymous, _propCustomProviderData };
    }

    Type _type;
    SettingsProvider _providerInternal;

    internal ProfilePropertySettings() { }

    public ProfilePropertySettings(string name) {
      Name = name;
    }

    public ProfilePropertySettings(string name, bool readOnly, SerializationMode serializeAs, string providerName, string defaultValue, string profileType,
                                   bool allowAnonymous, string customProviderData) {
      Name = name;
      ReadOnly = readOnly;
      SerializeAs = serializeAs;
      Provider = providerName;
      DefaultValue = defaultValue;
      Type = profileType;
      AllowAnonymous = allowAnonymous;
      CustomProviderData = customProviderData;
    }

    protected override ConfigurationPropertyCollection Properties => _properties;

    [ConfigurationProperty("name", IsRequired = true, IsKey = true)]
    public string Name { get => (string)base[_propName]; set => base[_propName] = value; }

    [ConfigurationProperty("readOnly", DefaultValue = false)]
    public bool ReadOnly { get => (bool)base[_propReadOnly]; set => base[_propReadOnly] = value; }

    [ConfigurationProperty("serializeAs", DefaultValue = SerializationMode.ProviderSpecific)]
    public SerializationMode SerializeAs { get => (SerializationMode)base[_propSerializeAs]; set => base[_propSerializeAs] = value; }

    [ConfigurationProperty("provider", DefaultValue = "")]
    public string Provider { get => (string)base[_propProviderName]; set => base[_propProviderName] = value; }

    internal SettingsProvider ProviderInternal { get => _providerInternal; set => _providerInternal = value; }

    [ConfigurationProperty("defaultValue", DefaultValue = "")]
    public string DefaultValue { get => (string)base[_propDefaultValue]; set => base[_propDefaultValue] = value; }

    [ConfigurationProperty("type", DefaultValue = "string")]
    public string Type { get => (string)base[_propType]; set => base[_propType] = value; }

    internal Type TypeInternal { get => _type; set => _type = value; }

    [ConfigurationProperty("allowAnonymous", DefaultValue = false)]
    public bool AllowAnonymous { get => (bool)base[_propAllowAnonymous]; set => base[_propAllowAnonymous] = value; }

    [ConfigurationProperty("customProviderData", DefaultValue = "")]
    public string CustomProviderData { get => (string)base[_propCustomProviderData]; set => base[_propCustomProviderData] = value; }
  }

  public sealed class ProfileGroupSettings : ConfigurationElement {
    static readonly ConfigurationPropertyCollection _properties;
    static readonly ConfigurationProperty _propName = new("name", typeof(string), null, null, ProfilePropertyNameValidator.SingletonInstance, ConfigurationPropertyOptions.IsRequired | ConfigurationPropertyOptions.IsKey);
    static readonly ConfigurationProperty _propProperties = new(null, typeof(ProfilePropertySettingsCollection), null, ConfigurationPropertyOptions.IsDefaultCollection);

    static ProfileGroupSettings() {
      _properties = new ConfigurationPropertyCollection { _propName, _propProperties };
    }

    internal void InternalDeserialize(XmlReader reader, bool serializeCollectionKey) => DeserializeElement(reader, serializeCollectionKey);

    internal ProfileGroupSettings() { }

    public ProfileGroupSettings(string name) {
      base[_propName] = name;
    }

    public override bool Equals(object obj) {
      var o = obj as ProfileGroupSettings;
      return o != null && Name == o.Name && Equals(PropertySettings, o.PropertySettings);
    }

    public override int GetHashCode() => Name.GetHashCode() ^ PropertySettings.GetHashCode();

    protected override ConfigurationPropertyCollection Properties => _properties;

    [ConfigurationProperty("name", IsRequired = true, IsKey = true)]
    public string Name => (string)base[_propName];

    [ConfigurationProperty("", IsDefaultCollection = true)]
    public ProfilePropertySettingsCollection PropertySettings => (ProfilePropertySettingsCollection)base[_propProperties];

    internal void InternalReset(ProfileGroupSettings parentSettings) {
      if (parentSettings != null) base.Reset(parentSettings);
    }

    internal void InternalUnmerge(ConfigurationElement sourceElement, ConfigurationElement parentElement, ConfigurationSaveMode saveMode)
      => base.Unmerge(sourceElement, parentElement, saveMode);
  }

  [ConfigurationCollection(typeof(ProfileGroupSettings), AddItemName = "group")]
  public sealed class ProfileGroupSettingsCollection : ConfigurationElementCollection {
    static readonly ConfigurationPropertyCollection _properties = new();
    bool bModified;

    public ProfileGroupSettingsCollection() {
      AddElementName = "group";
      ClearElementName = string.Empty; // This collection does not support Clear tags
      EmitClear = false;
    }

    protected override ConfigurationPropertyCollection Properties => _properties;

    public string[] AllKeys => BaseGetAllKeys().Select(k => (string)k).ToArray();

    public new ProfileGroupSettings this[string name] => (ProfileGroupSettings)BaseGet(name);

    public ProfileGroupSettings this[int index] {
      get => (ProfileGroupSettings)BaseGet(index);
      set {
        if (BaseGet(index) != null) BaseRemoveAt(index);
        BaseAdd(index, value);
      }
    }

    internal void AddOrReplace(ProfileGroupSettings groupSettings) => BaseAdd(groupSettings, false);

    protected override ConfigurationElement CreateNewElement() => new ProfileGroupSettings();

    protected override object GetElementKey(ConfigurationElement element) => ((ProfileGroupSettings)element).Name;

    internal bool InternalIsModified() => IsModified();
    internal void InternalResetModified() => ResetModified();
    internal void InternalReset(ConfigurationElement parentElement) {
      if (parentElement != null) Reset(parentElement);
    }

    internal void InternalUnMerge(ConfigurationElement sourceElement, ConfigurationElement parentElement, ConfigurationSaveMode saveMode) {
      Unmerge(sourceElement, parentElement, saveMode); // Base merge to get locks merged
      BaseClear(); // don't use the merged data however
      var source = sourceElement as ProfileGroupSettingsCollection;
      var parent = parentElement as ProfileGroupSettingsCollection;
      foreach (ProfileGroupSettings settings in source) {
        ProfileGroupSettings settingsFromParent = parent?.Get(settings.Name);
        var deltaSettings = new ProfileGroupSettings();
        deltaSettings.InternalUnmerge(settings, settingsFromParent, saveMode);
        BaseAdd(deltaSettings);
      }
    }

    internal bool InternalSerialize(XmlWriter writer, bool serializeCollectionKey) {
      if (EmitClear) throw new ConfigurationErrorsException(ProfileSR.Clear_not_valid);
      return SerializeElement(writer, serializeCollectionKey);
    }

    public void Add(ProfileGroupSettings group) => BaseAdd(group);
    public ProfileGroupSettings Get(int index) => (ProfileGroupSettings)BaseGet(index);
    public ProfileGroupSettings Get(string name) => (ProfileGroupSettings)BaseGet(name);
    public string GetKey(int index) => (string)BaseGetKey(index);
    public void Set(ProfileGroupSettings group) => BaseAdd(group, false);
    public int IndexOf(ProfileGroupSettings group) => BaseIndexOf(group);

    public void Remove(string name) {
      ConfigurationElement elem = BaseGet(name);
      if (elem != null) {
        if (elem.ElementInformation.IsPresent) BaseRemove(name);
        else throw new ConfigurationErrorsException(ProfileSR.Config_base_cannot_remove_inherited_items);
      }
    }

    public void RemoveAt(int index) {
      ConfigurationElement elem = BaseGet(index);
      if (elem != null) {
        if (elem.ElementInformation.IsPresent) BaseRemoveAt(index);
        else throw new ConfigurationErrorsException(ProfileSR.Config_base_cannot_remove_inherited_items);
      }
    }

    public void Clear() {
      int index = Count - 1;
      bModified = true;
      for (int i = index; i >= 0; i--) {
        ConfigurationElement elem = BaseGet(i);
        if (elem != null && elem.ElementInformation.IsPresent) BaseRemoveAt(i);
      }
    }

    protected override void ResetModified() {
      bModified = false;
      base.ResetModified();
    }

    protected override bool IsModified() => bModified || base.IsModified();
  }

  // <healthMonitoring><profiles> entries (4.8's RuleSettings defaults: minInstances 1, maxLimit infinite, minInterval 0).
  public sealed class ProfileSettings : ConfigurationElement {
    static readonly ConfigurationPropertyCollection _properties;
    static readonly ConfigurationProperty _propName = new("name", typeof(string), null, null, StdValidatorsAndConverters.NonEmptyStringValidator, ConfigurationPropertyOptions.IsRequired | ConfigurationPropertyOptions.IsKey);
    static readonly ConfigurationProperty _propMinInstances = new("minInstances", typeof(int), 1, null, new IntegerValidator(1, int.MaxValue), ConfigurationPropertyOptions.None);
    static readonly ConfigurationProperty _propMaxLimit = new("maxLimit", typeof(int), int.MaxValue, new InfiniteIntConverter(), new IntegerValidator(0, int.MaxValue), ConfigurationPropertyOptions.None);
    static readonly ConfigurationProperty _propMinInterval = new("minInterval", typeof(TimeSpan), TimeSpan.Zero, new InfiniteTimeSpanConverter(), null, ConfigurationPropertyOptions.None);
    static readonly ConfigurationProperty _propCustom = new("custom", typeof(string), string.Empty, ConfigurationPropertyOptions.None);

    static ProfileSettings() {
      _properties = new ConfigurationPropertyCollection { _propName, _propMinInstances, _propMaxLimit, _propMinInterval, _propCustom };
    }

    internal ProfileSettings() { }

    public ProfileSettings(string name) : this() {
      Name = name;
    }

    public ProfileSettings(string name, int minInstances, int maxLimit, TimeSpan minInterval) : this(name) {
      MinInstances = minInstances;
      MaxLimit = maxLimit;
      MinInterval = minInterval;
    }

    public ProfileSettings(string name, int minInstances, int maxLimit, TimeSpan minInterval, string custom) : this(name) {
      MinInstances = minInstances;
      MaxLimit = maxLimit;
      MinInterval = minInterval;
      Custom = custom;
    }

    protected override ConfigurationPropertyCollection Properties => _properties;

    [ConfigurationProperty("name", IsRequired = true, IsKey = true, DefaultValue = "")]
    [StringValidator(MinLength = 1)]
    public string Name { get => (string)base[_propName]; set => base[_propName] = value; }

    [ConfigurationProperty("minInstances", DefaultValue = 1)]
    [IntegerValidator(MinValue = 1)]
    public int MinInstances { get => (int)base[_propMinInstances]; set => base[_propMinInstances] = value; }

    [ConfigurationProperty("maxLimit", DefaultValue = int.MaxValue)]
    [TypeConverter(typeof(InfiniteIntConverter))]
    [IntegerValidator(MinValue = 0)]
    public int MaxLimit { get => (int)base[_propMaxLimit]; set => base[_propMaxLimit] = value; }

    [ConfigurationProperty("minInterval", DefaultValue = "00:00:00")]
    [TypeConverter(typeof(InfiniteTimeSpanConverter))]
    public TimeSpan MinInterval { get => (TimeSpan)base[_propMinInterval]; set => base[_propMinInterval] = value; }

    [ConfigurationProperty("custom", DefaultValue = "")]
    public string Custom { get => (string)base[_propCustom]; set => base[_propCustom] = value; }
  }

  [ConfigurationCollection(typeof(ProfileSettings))]
  public sealed class ProfileSettingsCollection : ConfigurationElementCollection {
    static readonly ConfigurationPropertyCollection _properties = new();

    protected override ConfigurationPropertyCollection Properties => _properties;

    public ProfileSettingsCollection() { }

    public ProfileSettings this[int index] {
      get => (ProfileSettings)BaseGet(index);
      set {
        if (BaseGet(index) != null) BaseRemoveAt(index);
        BaseAdd(index, value);
      }
    }

    public new ProfileSettings this[string key] => (ProfileSettings)BaseGet(key);

    protected override ConfigurationElement CreateNewElement() => new ProfileSettings();

    protected override object GetElementKey(ConfigurationElement element) => ((ProfileSettings)element).Name;

    public void Add(ProfileSettings profilesSettings) => BaseAdd(profilesSettings); // add to the end of the list and dont overwrite dups!
    public void Clear() => BaseClear();
    public void RemoveAt(int index) => BaseRemoveAt(index);
    public void Insert(int index, ProfileSettings authorizationSettings) => BaseAdd(index, authorizationSettings);

    public int IndexOf(string name) {
      ConfigurationElement element = BaseGet((object)name);
      return element != null ? BaseIndexOf(element) : -1;
    }

    public void Remove(string name) => BaseRemove(name);
    public bool Contains(string name) => IndexOf(name) != -1;
  }
}
