// 4.8's System.Web.XmlSiteMapProvider: reads a .sitemap XML file (through the registered VirtualPathProvider, else the mapped
// file) into SiteMapNodes, links in other providers (<siteMapNode provider="..."/>) and other .sitemap files
// (<siteMapNode siteMapFile="..."/>), and rebuilds when the file changes (a FileSystemWatcher in place of 4.8's FileChangesMonitor).
// 4.8's cookieless path modifier (Response.UsePathModifier) has no counterpart here, so nodes are returned as they are.
using System.Collections;
using System.Collections.Specialized;
using System.Configuration;
using System.Configuration.Provider;
using System.Globalization;
using System.IO;
using System.Resources;
using System.Xml;

namespace System.Web {
  public class XmlSiteMapProvider : StaticSiteMapProvider, IDisposable {
    string _filename;
    // 4.8 kept VirtualPath objects: the configured siteMapFile, and the same made application-absolute.
    string _virtualPath;
    string _normalizedVirtualPath;
    SiteMapNode _siteMapNode;
    XmlDocument _document;
    bool _initialized;
    FileSystemWatcher _watcher;
    StringCollection _parentSiteMapFileCollection;

    const string _providerAttribute = "provider";
    const string _siteMapFileAttribute = "siteMapFile";
    const string _siteMapNodeName = "siteMapNode";
    const string _xmlSiteMapFileExtension = ".sitemap";
    const string _resourcePrefix = "$resources:";
    const int _resourcePrefixLength = 10;
    const char _resourceKeySeparator = ',';
    static readonly char[] _seperators = { ';', ',' };

    ArrayList _childProviderList;
    Hashtable _childProviderTable;

    public XmlSiteMapProvider() { }

    ArrayList ChildProviderList {
      get {
        var returnList = _childProviderList;
        if (returnList == null) {
          lock (_lock) {
            if (_childProviderList == null) {
              returnList = ArrayList.ReadOnly(new ArrayList(ChildProviderTable.Keys));
              _childProviderList = returnList;
            }
            else {
              returnList = _childProviderList;
            }
          }
        }
        return returnList;
      }
    }

    Hashtable ChildProviderTable {
      get {
        if (_childProviderTable == null) lock (_lock) _childProviderTable ??= new Hashtable();
        return _childProviderTable;
      }
    }

    public override SiteMapNode RootNode {
      get {
        BuildSiteMap();
        return ReturnNodeIfAccessible(_siteMapNode);
      }
    }

    public override SiteMapNode CurrentNode => base.CurrentNode;

    public override SiteMapNode GetParentNode(SiteMapNode node) => base.GetParentNode(node);

    public override SiteMapNodeCollection GetChildNodes(SiteMapNode node) => base.GetChildNodes(node);

    protected internal override void AddNode(SiteMapNode node, SiteMapNode parentNode) {
      if (node == null) throw new ArgumentNullException(nameof(node));
      if (parentNode == null) throw new ArgumentNullException(nameof(parentNode));
      if (node.Provider != this) throw new ArgumentException(SiteMapSR.Format(SiteMapSR.XmlSiteMapProvider_cannot_add_node, node.ToString()), nameof(node));
      if (parentNode.Provider != this) throw new ArgumentException(SiteMapSR.Format(SiteMapSR.XmlSiteMapProvider_cannot_add_node, parentNode.ToString()), nameof(parentNode));
      lock (_lock) {
        // First remove it from its current location.
        RemoveNode(node);
        AddNodeInternal(node, parentNode, null);
      }
    }

    void AddNodeInternal(SiteMapNode node, SiteMapNode parentNode, XmlNode xmlNode) {
      lock (_lock) {
        var url = node.Url;
        var key = node.Key;
        var isValidUrl = false;
        // Only add the node to the url table if it's a static node.
        if (!string.IsNullOrEmpty(url)) {
          if (UrlTable[url] != null) {
            if (xmlNode != null) throw new ConfigurationErrorsException(SiteMapSR.Format(SiteMapSR.XmlSiteMapProvider_Multiple_Nodes_With_Identical_Url, url), xmlNode);
            throw new InvalidOperationException(SiteMapSR.Format(SiteMapSR.XmlSiteMapProvider_Multiple_Nodes_With_Identical_Url, url));
          }
          isValidUrl = true;
        }
        if (KeyTable.Contains(key)) {
          if (xmlNode != null) throw new ConfigurationErrorsException(SiteMapSR.Format(SiteMapSR.XmlSiteMapProvider_Multiple_Nodes_With_Identical_Key, key), xmlNode);
          throw new InvalidOperationException(SiteMapSR.Format(SiteMapSR.XmlSiteMapProvider_Multiple_Nodes_With_Identical_Key, key));
        }
        if (isValidUrl) UrlTable[url] = node;
        KeyTable[key] = node;
        // Add the new node into parentNode collection
        if (parentNode != null) {
          ParentNodeTable[node] = parentNode;
          if (ChildNodeCollectionTable[parentNode] == null) ChildNodeCollectionTable[parentNode] = new SiteMapNodeCollection();
          ((SiteMapNodeCollection)ChildNodeCollectionTable[parentNode]).Add(node);
        }
      }
    }

    protected virtual void AddProvider(string providerName, SiteMapNode parentNode) {
      if (parentNode == null) throw new ArgumentNullException(nameof(parentNode));
      if (parentNode.Provider != this) throw new ArgumentException(SiteMapSR.Format(SiteMapSR.XmlSiteMapProvider_cannot_add_node, parentNode.ToString()), nameof(parentNode));
      var node = GetNodeFromProvider(providerName);
      AddNodeInternal(node, parentNode, null);
    }

    public override SiteMapNode BuildSiteMap() {
      var tempNode = _siteMapNode;
      // If siteMap is already constructed, simply returns it. Child providers will only be updated when the parent providers need to access them.
      if (tempNode != null) return tempNode;

      var document = GetConfigDocument();
      lock (_lock) {
        if (_siteMapNode != null) return _siteMapNode;
        Clear();
        // Need to check if the sitemap file exists before opening it.
        CheckSiteMapFileExists();
        try {
          using var stream = SiteMapUrlPath.OpenFile(_normalizedVirtualPath);
          XmlReader reader = new XmlTextReader(stream);
          document.Load(reader);
        }
        catch (XmlException e) {
          var sourceFile = _virtualPath;
          var physicalDir = SiteMapUrlPath.MapPath(_normalizedVirtualPath);
          if (physicalDir != null) sourceFile = physicalDir;
          throw new ConfigurationErrorsException(SiteMapSR.Format(SiteMapSR.XmlSiteMapProvider_Error_loading_Config_file, _virtualPath, e.Message), e, sourceFile, e.LineNumber);
        }
        catch (Exception e) {
          throw new ConfigurationErrorsException(SiteMapSR.Format(SiteMapSR.XmlSiteMapProvider_Error_loading_Config_file, _virtualPath, e.Message), e);
        }

        XmlNode node = null;
        foreach (XmlNode siteMapMode in document.ChildNodes) {
          if (string.Equals(siteMapMode.Name, "siteMap", StringComparison.Ordinal)) {
            node = siteMapMode;
            break;
          }
        }
        if (node == null) throw new ConfigurationErrorsException(SiteMapSR.XmlSiteMapProvider_Top_Element_Must_Be_SiteMap, document);

        var enableLocalization = false;
        SiteMapXml.GetAndRemoveBooleanAttribute(node, "enableLocalization", ref enableLocalization);
        EnableLocalization = enableLocalization;

        XmlNode topElement = null;
        foreach (XmlNode subNode in node.ChildNodes) {
          if (subNode.NodeType == XmlNodeType.Element) {
            if (!_siteMapNodeName.Equals(subNode.Name)) throw new ConfigurationErrorsException(SiteMapSR.XmlSiteMapProvider_Only_SiteMapNode_Allowed, subNode);
            if (topElement != null) throw new ConfigurationErrorsException(SiteMapSR.XmlSiteMapProvider_Only_One_SiteMapNode_Required_At_Top, subNode);
            topElement = subNode;
          }
        }
        if (topElement == null) throw new ConfigurationErrorsException(SiteMapSR.XmlSiteMapProvider_Only_One_SiteMapNode_Required_At_Top, node);

        var queue = new Queue(50);
        // The parent of the top element does not exist.
        queue.Enqueue(null);
        queue.Enqueue(topElement);
        _siteMapNode = ConvertFromXmlNode(queue);
        return _siteMapNode;
      }
    }

    void CheckSiteMapFileExists() {
      if (!SiteMapUrlPath.FileExists(_normalizedVirtualPath))
        throw new InvalidOperationException(SiteMapSR.Format(SiteMapSR.XmlSiteMapProvider_FileName_does_not_exist, _virtualPath));
    }

    protected override void Clear() {
      lock (_lock) {
        ChildProviderTable.Clear();
        _siteMapNode = null;
        _childProviderList = null;
        base.Clear();
      }
    }

    // Create an instance of IHierarchyData from the xml data.
    SiteMapNode ConvertFromXmlNode(Queue queue) {
      SiteMapNode rootNode = null;
      while (true) {
        if (queue.Count == 0) return rootNode;
        var parentNode = (SiteMapNode)queue.Dequeue();
        var xmlNode = (XmlNode)queue.Dequeue();
        SiteMapNode node;
        if (!_siteMapNodeName.Equals(xmlNode.Name)) throw new ConfigurationErrorsException(SiteMapSR.XmlSiteMapProvider_Only_SiteMapNode_Allowed, xmlNode);

        string providerName = null;
        SiteMapXml.GetAndRemoveNonEmptyStringAttribute(xmlNode, _providerAttribute, ref providerName);
        // If the siteMapNode references another provider
        if (providerName != null) {
          node = GetNodeFromProvider(providerName);
          // No other attributes or child nodes are allowed on a provider node.
          SiteMapXml.CheckForUnrecognizedAttributes(xmlNode);
          SiteMapXml.CheckForNonCommentChildNodes(xmlNode);
        }
        else {
          string siteMapFile = null;
          SiteMapXml.GetAndRemoveNonEmptyStringAttribute(xmlNode, _siteMapFileAttribute, ref siteMapFile);
          node = siteMapFile != null ? GetNodeFromSiteMapFile(xmlNode, siteMapFile) : GetNodeFromXmlNode(xmlNode, queue);
        }
        AddNodeInternal(node, parentNode, xmlNode);
        rootNode ??= node;
      }
    }

    protected virtual void Dispose(bool disposing) {
      var watcher = _watcher;
      _watcher = null;
      watcher?.Dispose();
    }

    public void Dispose() {
      Dispose(true);
      GC.SuppressFinalize(this);
    }

    void EnsureChildSiteMapProviderUpToDate(SiteMapProvider childProvider) {
      var oldNode = (SiteMapNode)ChildProviderTable[childProvider];
      var newNode = childProvider.GetRootNodeCore();
      if (newNode == null) throw new ProviderException(SiteMapSR.Format(SiteMapSR.XmlSiteMapProvider_invalid_sitemapnode_returned, childProvider.Name));
      // child providers have been updated.
      if (!newNode.Equals(oldNode)) {
        // If the child provider table has been updated, simply return null. This will happen when the current provider's sitemap
        // file is changed or Clear() is called;
        if (oldNode == null) return;
        lock (_lock) {
          oldNode = (SiteMapNode)ChildProviderTable[childProvider];
          if (oldNode == null) return;
          newNode = childProvider.GetRootNodeCore();
          if (newNode == null) throw new ProviderException(SiteMapSR.Format(SiteMapSR.XmlSiteMapProvider_invalid_sitemapnode_returned, childProvider.Name));
          if (!oldNode.Equals(newNode)) {
            // If the current provider does not contain any nodes but one child provider, ie. _siteMapNode == oldNode
            // the oldNode needs to be removed from Url table and the new node will be added.
            if (_siteMapNode.Equals(oldNode)) {
              UrlTable.Remove(oldNode.Url);
              KeyTable.Remove(oldNode.Key);
              UrlTable.Add(newNode.Url, newNode);
              KeyTable.Add(newNode.Key, newNode);
              _siteMapNode = newNode;
            }
            // First find the parent node
            var parent = (SiteMapNode)ParentNodeTable[oldNode];
            // parent is null when the provider is the root provider.
            if (parent != null) {
              // Update the child nodes table
              var list = (SiteMapNodeCollection)ChildNodeCollectionTable[parent];
              // Add the newNode to where the oldNode is within parent node's collection.
              var index = list.IndexOf(oldNode);
              if (index != -1) {
                list.Remove(oldNode);
                list.Insert(index, newNode);
              }
              else {
                list.Add(newNode);
              }
              // Update the parent table
              ParentNodeTable[newNode] = parent;
              ParentNodeTable.Remove(oldNode);
              // Update the Url table
              UrlTable.Remove(oldNode.Url);
              KeyTable.Remove(oldNode.Key);
              UrlTable.Add(newNode.Url, newNode);
              KeyTable.Add(newNode.Key, newNode);
            }
            else {
              // Notify the parent provider to update its child provider collection.
              (ParentProvider as XmlSiteMapProvider)?.EnsureChildSiteMapProviderUpToDate(this);
            }
            // Update provider nodes;
            ChildProviderTable[childProvider] = newNode;
            _childProviderList = null;
          }
        }
      }
    }

    // Returns sitemap node; Search recursively in child providers if not found.
    public override SiteMapNode FindSiteMapNode(string rawUrl) {
      var node = base.FindSiteMapNode(rawUrl);
      if (node == null) {
        foreach (SiteMapProvider provider in ChildProviderList) {
          // First make sure the child provider is up-to-date.
          EnsureChildSiteMapProviderUpToDate(provider);
          node = provider.FindSiteMapNode(rawUrl);
          if (node != null) return node;
        }
      }
      return node;
    }

    // Returns sitemap node; Search recursively in child providers if not found.
    public override SiteMapNode FindSiteMapNodeFromKey(string key) {
      var node = base.FindSiteMapNodeFromKey(key);
      if (node == null) {
        foreach (SiteMapProvider provider in ChildProviderList) {
          EnsureChildSiteMapProviderUpToDate(provider);
          node = provider.FindSiteMapNodeFromKey(key);
          if (node != null) return node;
        }
      }
      return node;
    }

    XmlDocument GetConfigDocument() {
      if (_document != null) return _document;
      if (!_initialized) throw new InvalidOperationException(SiteMapSR.XmlSiteMapProvider_Not_Initialized);
      // Do the error checking here
      if (_virtualPath == null) throw new ArgumentException(SiteMapSR.Format(SiteMapSR.XmlSiteMapProvider_missing_siteMapFile, _siteMapFileAttribute));
      if (!SiteMapUrlPath.GetExtension(_virtualPath).Equals(_xmlSiteMapFileExtension, StringComparison.OrdinalIgnoreCase))
        throw new InvalidOperationException(SiteMapSR.Format(SiteMapSR.XmlSiteMapProvider_Invalid_Extension, _virtualPath));

      // 4.8 VirtualPath.CombineWithAppRoot + FailIfNotWithinAppRoot.
      var appPath = SiteMapUrlPath.AppPathString ?? "/";
      _normalizedVirtualPath = SiteMapUrlPath.IsRooted(_virtualPath)
        ? SiteMapUrlPath.CreateAppAbsolute(_virtualPath)
        : SiteMapUrlPath.Combine(appPath, appPath, _virtualPath);
      if (!SiteMapUrlPath.StartsWithVirtualPath(_normalizedVirtualPath, HttpRuntime.AppDomainAppVirtualPath ?? "/"))
        throw new ArgumentException(SiteMapSR.Format(SiteMapSR.Cross_app_not_allowed, _normalizedVirtualPath));

      // Make sure the file exists
      CheckSiteMapFileExists();

      _parentSiteMapFileCollection = new StringCollection();
      if (ParentProvider is XmlSiteMapProvider xmlParentProvider && xmlParentProvider._parentSiteMapFileCollection != null) {
        if (xmlParentProvider._parentSiteMapFileCollection.Contains(_normalizedVirtualPath))
          throw new InvalidOperationException(SiteMapSR.Format(SiteMapSR.XmlSiteMapProvider_FileName_already_in_use, _virtualPath));
        // Copy the sitemapfiles in used from parent provider to current provider.
        foreach (var filename in xmlParentProvider._parentSiteMapFileCollection) _parentSiteMapFileCollection.Add(filename);
      }
      // Add current sitemap file to the collection
      _parentSiteMapFileCollection.Add(_normalizedVirtualPath);

      _filename = SiteMapUrlPath.MapPath(_normalizedVirtualPath);
      if (!string.IsNullOrEmpty(_filename)) {
        StartMonitoringFile(_filename);
        ResourceKey = new FileInfo(_filename).Name;
      }

      // Create the document; ConfigXmlDocument keeps line information for the configuration errors.
      _document = new ConfigXmlDocument();
      return _document;
    }

    void StartMonitoringFile(string filename) {
      var dir = Path.GetDirectoryName(filename);
      if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir)) return;
      try {
        var watcher = new FileSystemWatcher(dir, Path.GetFileName(filename)) {
          NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.FileName | NotifyFilters.Size | NotifyFilters.CreationTime,
        };
        FileSystemEventHandler changed = (s, e) => OnConfigFileChange(s, e);
        watcher.Changed += changed;
        watcher.Created += changed;
        watcher.Deleted += changed;
        watcher.Renamed += (s, e) => OnConfigFileChange(s, e);
        watcher.EnableRaisingEvents = true;
        _watcher = watcher;
      }
      catch (Exception e) when (e is IOException or ArgumentException or PlatformNotSupportedException or UnauthorizedAccessException) {
        // No change notifications on this file system; the sitemap is then read once.
      }
    }

    SiteMapNode GetNodeFromProvider(string providerName) {
      var provider = GetProviderFromName(providerName);
      SiteMapNode node;
      // Check infinite recursive sitemap files
      if (provider is XmlSiteMapProvider xmlProvider) {
        var parentSiteMapFileCollection = new StringCollection();
        if (_parentSiteMapFileCollection != null) foreach (var filename in _parentSiteMapFileCollection) parentSiteMapFileCollection.Add(filename);
        // Make sure the provider is initialized before adding to the collection.
        xmlProvider.BuildSiteMap();
        parentSiteMapFileCollection.Add(_normalizedVirtualPath);
        if (parentSiteMapFileCollection.Contains(xmlProvider._normalizedVirtualPath))
          throw new InvalidOperationException(SiteMapSR.Format(SiteMapSR.XmlSiteMapProvider_FileName_already_in_use, xmlProvider._virtualPath));
        xmlProvider._parentSiteMapFileCollection = parentSiteMapFileCollection;
      }
      node = provider.GetRootNodeCore();
      if (node == null) throw new InvalidOperationException(SiteMapSR.Format(SiteMapSR.XmlSiteMapProvider_invalid_GetRootNodeCore, provider.Name));
      ChildProviderTable.Add(provider, node);
      _childProviderList = null;
      provider.ParentProvider = this;
      return node;
    }

    SiteMapNode GetNodeFromSiteMapFile(XmlNode xmlNode, string siteMapFile) {
      // For external sitemap files, its secuity setting is inherited from parent provider
      var secuityTrimmingEnabled = SecurityTrimmingEnabled;
      SiteMapXml.GetAndRemoveBooleanAttribute(xmlNode, _securityTrimmingEnabledAttrName, ref secuityTrimmingEnabled);
      // No other attributes or non-comment nodes are allowed on a siteMapFile node
      SiteMapXml.CheckForUnrecognizedAttributes(xmlNode);
      SiteMapXml.CheckForNonCommentChildNodes(xmlNode);

      var childProvider = new XmlSiteMapProvider();
      // siteMapFile was relative to the sitemap file where the node is defined, make it application path relative.
      var combined = SiteMapUrlPath.Combine(SiteMapUrlPath.AppPathString ?? "/", SiteMapUrlPath.GetDirectory(_normalizedVirtualPath), siteMapFile);
      childProvider.ParentProvider = this;
      childProvider.Initialize(combined, secuityTrimmingEnabled);
      childProvider.BuildSiteMap();
      var node = childProvider._siteMapNode;
      ChildProviderTable.Add(childProvider, node);
      _childProviderList = null;
      return node;
    }

    void HandleResourceAttribute(XmlNode xmlNode, ref NameValueCollection collection, string attrName, ref string text, bool allowImplicitResource) {
      if (string.IsNullOrEmpty(text)) return;
      var temp = text.TrimStart(' ');
      if (temp != null && temp.Length > _resourcePrefixLength) {
        if (temp.ToLower(CultureInfo.InvariantCulture).StartsWith(_resourcePrefix, StringComparison.Ordinal)) {
          if (!allowImplicitResource) throw new ConfigurationErrorsException(SiteMapSR.Format(SiteMapSR.XmlSiteMapProvider_multiple_resource_definition, attrName), xmlNode);
          var resourceKey = temp.Substring(_resourcePrefixLength + 1);
          if (resourceKey.Length == 0) throw new ConfigurationErrorsException(SiteMapSR.XmlSiteMapProvider_resourceKey_cannot_be_empty, xmlNode);
          // Retrieve className from attribute
          var index = resourceKey.IndexOf(_resourceKeySeparator);
          if (index == -1) throw new ConfigurationErrorsException(SiteMapSR.Format(SiteMapSR.XmlSiteMapProvider_invalid_resource_key, resourceKey), xmlNode);
          var className = resourceKey.Substring(0, index);
          var key = resourceKey.Substring(index + 1);
          // Retrieve resource key and default value from attribute
          var defaultIndex = key.IndexOf(_resourceKeySeparator);
          if (defaultIndex != -1) {
            text = key.Substring(defaultIndex + 1);
            key = key.Substring(0, defaultIndex);
          }
          else {
            text = null;
          }
          collection ??= new NameValueCollection();
          collection.Add(attrName, className.Trim());
          collection.Add(attrName, key.Trim());
        }
      }
    }

    SiteMapNode GetNodeFromXmlNode(XmlNode xmlNode, Queue queue) {
      string title = null, url = null, description = null, roles = null, resourceKey = null;
      // Url attribute is NOT required for a xml node.
      SiteMapXml.GetAndRemoveStringAttribute(xmlNode, "url", ref url);
      SiteMapXml.GetAndRemoveStringAttribute(xmlNode, "title", ref title);
      SiteMapXml.GetAndRemoveStringAttribute(xmlNode, "description", ref description);
      SiteMapXml.GetAndRemoveStringAttribute(xmlNode, "roles", ref roles);
      SiteMapXml.GetAndRemoveStringAttribute(xmlNode, "resourceKey", ref resourceKey);

      // Do not add the resourceKey if the resource is not valid.
      if (!string.IsNullOrEmpty(resourceKey) && !ValidateResource(ResourceKey, resourceKey + ".title")) resourceKey = null;

      SiteMapXml.CheckForbiddenAttribute(xmlNode, _securityTrimmingEnabledAttrName);

      NameValueCollection resourceKeyCollection = null;
      var allowImplicitResourceAttribute = string.IsNullOrEmpty(resourceKey);
      HandleResourceAttribute(xmlNode, ref resourceKeyCollection, "title", ref title, allowImplicitResourceAttribute);
      HandleResourceAttribute(xmlNode, ref resourceKeyCollection, "description", ref description, allowImplicitResourceAttribute);

      var roleList = new ArrayList();
      if (roles != null) {
        var foundIndex = roles.IndexOf('?');
        if (foundIndex != -1)
          throw new ConfigurationErrorsException(SiteMapSR.Format(SiteMapSR.Auth_rule_names_cant_contain_char, roles[foundIndex].ToString(CultureInfo.InvariantCulture)), xmlNode);
        foreach (var role in roles.Split(_seperators)) {
          var trimmedRole = role.Trim();
          if (trimmedRole.Length > 0) roleList.Add(trimmedRole);
        }
      }
      roleList = ArrayList.ReadOnly(roleList);

      string key;
      // Make urls absolute.
      if (!string.IsNullOrEmpty(url)) {
        // URL needs to be trimmed.
        url = url.Trim();
        if (!SiteMapUrlPath.IsAbsolutePhysicalPath(url) && SiteMapUrlPath.IsRelativeUrl(url)) url = SiteMapUrlPath.Combine(SiteMapUrlPath.AppPathString, url);
        // Reject any suspicious or mal-formed Urls.
        var decodedUrl = HttpUtility.UrlDecode(url);
        if (!string.Equals(url, decodedUrl, StringComparison.Ordinal))
          throw new ConfigurationErrorsException(SiteMapSR.Format(SiteMapSR.Property_Had_Malformed_Url, "url", url), xmlNode);
        key = url.ToLowerInvariant();
      }
      else {
        key = Guid.NewGuid().ToString();
      }

      // attribute collection does not contain pre-defined properties like title, url, etc.
      var attributeCollection = new ReadOnlyNameValueCollection();
      attributeCollection.SetReadOnly(false);
      foreach (XmlAttribute attribute in xmlNode.Attributes) {
        var value = attribute.Value;
        HandleResourceAttribute(xmlNode, ref resourceKeyCollection, attribute.Name, ref value, allowImplicitResourceAttribute);
        attributeCollection[attribute.Name] = value;
      }
      attributeCollection.SetReadOnly(true);

      var node = new SiteMapNode(this, key, url, title, description, roleList, attributeCollection, resourceKeyCollection, resourceKey) { ReadOnly = true };

      foreach (XmlNode subNode in xmlNode.ChildNodes) {
        if (subNode.NodeType != XmlNodeType.Element) continue;
        queue.Enqueue(node);
        queue.Enqueue(subNode);
      }
      return node;
    }

    static SiteMapProvider GetProviderFromName(string providerName) {
      var provider = SiteMap.Providers[providerName];
      if (provider == null) throw new ProviderException(SiteMapSR.Format(SiteMapSR.Provider_Not_Found, providerName));
      return provider;
    }

    protected internal override SiteMapNode GetRootNodeCore() {
      BuildSiteMap();
      return _siteMapNode;
    }

    public override void Initialize(string name, NameValueCollection attributes) {
      if (_initialized) throw new InvalidOperationException(SiteMapSR.XmlSiteMapProvider_Cannot_Be_Inited_Twice);
      if (attributes != null) {
        if (string.IsNullOrEmpty(attributes["description"])) {
          attributes.Remove("description");
          attributes.Add("description", SiteMapSR.XmlSiteMapProvider_Description);
        }
        string siteMapFile = null;
        SiteMapProviderUtil.GetAndRemoveStringAttribute(attributes, _siteMapFileAttribute, name, ref siteMapFile);
        _virtualPath = string.IsNullOrEmpty(siteMapFile) ? null : siteMapFile.Trim();
      }
      base.Initialize(name, attributes);
      if (attributes != null) SiteMapProviderUtil.CheckUnrecognizedAttributes(attributes, name);
      _initialized = true;
    }

    void Initialize(string virtualPath, bool secuityTrimmingEnabled) {
      var coll = new NameValueCollection {
        { _siteMapFileAttribute, virtualPath },
        { _securityTrimmingEnabledAttrName, secuityTrimmingEnabled ? "true" : "false" },
      };
      Initialize(virtualPath, coll);
    }

    void OnConfigFileChange(object sender, EventArgs e) {
      // Notifiy the parent for the change.
      (ParentProvider as XmlSiteMapProvider)?.OnConfigFileChange(sender, e);
      Clear();
    }

    protected internal override void RemoveNode(SiteMapNode node) {
      if (node == null) throw new ArgumentNullException(nameof(node));
      var ownerProvider = node.Provider;
      if (ownerProvider != this) {
        // Only nodes defined in this provider tree can be removed.
        var parentProvider = ownerProvider.ParentProvider;
        while (parentProvider != this) {
          if (parentProvider == null)
            throw new InvalidOperationException(SiteMapSR.Format(SiteMapSR.XmlSiteMapProvider_cannot_remove_node, node.ToString(), Name, ownerProvider.Name));
          parentProvider = parentProvider.ParentProvider;
        }
      }
      if (node.Equals(ownerProvider.GetRootNodeCore())) throw new InvalidOperationException(SiteMapSR.SiteMapProvider_cannot_remove_root_node);
      if (ownerProvider != this) {
        // Remove node from the owner provider.
        ownerProvider.RemoveNode(node);
      }
      base.RemoveNode(node);
    }

    protected virtual void RemoveProvider(string providerName) {
      if (providerName == null) throw new ArgumentNullException(nameof(providerName));
      lock (_lock) {
        var provider = GetProviderFromName(providerName);
        var rootNode = (SiteMapNode)ChildProviderTable[provider];
        if (rootNode == null) throw new InvalidOperationException(SiteMapSR.Format(SiteMapSR.XmlSiteMapProvider_cannot_find_provider, provider.Name, Name));
        provider.ParentProvider = null;
        ChildProviderTable.Remove(provider);
        _childProviderList = null;
        base.RemoveNode(rootNode);
      }
    }

    // Returns false if the resource class cannot be found (App_GlobalResources has no such .resx).
    static bool ValidateResource(string classKey, string resourceKey) {
      try {
        HttpContext.GetGlobalResourceObject(classKey, resourceKey);
      }
      catch (MissingManifestResourceException) {
        return false;
      }
      return true;
    }

    sealed class ReadOnlyNameValueCollection : NameValueCollection {
      public ReadOnlyNameValueCollection() {
        IsReadOnly = true;
      }

      internal void SetReadOnly(bool isReadonly) => IsReadOnly = isReadonly;
    }
  }
}
