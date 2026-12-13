// 4.8's System.Web.SiteMapNode. Localized values come from App_GlobalResources through HttpContext.GetGlobalResourceObject,
// as 4.8's ResourceExpressionBuilder.GetGlobalResourceObject did. The Web Forms pieces (IHierarchyData, INavigateUIData,
// GetDataSourceView, GetHierarchicalDataSourceView) are left out: those System.Web.UI types don't exist here.
using System.Collections;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Configuration.Provider;
using System.Resources;

namespace System.Web {
  public class SiteMapNode : ICloneable {
    readonly SiteMapProvider _provider;

    bool _readonly;
    bool _parentNodeSet;
    bool _childNodesSet;

    // 4.8 kept a VirtualPath object; here the application-absolute path string (or null), used by security trimming.
    string _virtualPath;
    string _title;
    string _description;
    string _url;
    readonly string _key;
    string _resourceKey;

    IList _roles;
    NameValueCollection _attributes;
    readonly NameValueCollection _resourceKeys;

    SiteMapNode _parentNode;
    SiteMapNodeCollection _childNodes;

    public SiteMapNode(SiteMapProvider provider, string key) : this(provider, key, null, null, null, null, null, null, null) { }

    public SiteMapNode(SiteMapProvider provider, string key, string url) : this(provider, key, url, null, null, null, null, null, null) { }

    public SiteMapNode(SiteMapProvider provider, string key, string url, string title) : this(provider, key, url, title, null, null, null, null, null) { }

    public SiteMapNode(SiteMapProvider provider, string key, string url, string title, string description) : this(provider, key, url, title, description, null, null, null, null) { }

    public SiteMapNode(SiteMapProvider provider, string key, string url, string title, string description,
        IList roles, NameValueCollection attributes, NameValueCollection explicitResourceKeys, string implicitResourceKey) {
      _provider = provider;
      _title = title;
      _description = description;
      _roles = roles;
      _attributes = attributes;
      _key = key;
      _resourceKeys = explicitResourceKeys;
      _resourceKey = implicitResourceKey;
      if (url != null) _url = url.Trim();
      _virtualPath = CreateVirtualPathFromUrl(_url);
      if (_key == null) throw new ArgumentNullException(nameof(key));
      if (_provider == null) throw new ArgumentNullException(nameof(provider));
    }

    protected NameValueCollection Attributes {
      get => _attributes;
      set {
        if (_readonly) throw new InvalidOperationException(SiteMapSR.Format(SiteMapSR.SiteMapNode_readonly, "Attributes"));
        _attributes = value;
      }
    }

    public virtual string this[string key] {
      get {
        string text = null;
        if (_attributes != null) text = _attributes[key];
        if (_provider.EnableLocalization) {
          var localizedText = GetImplicitResourceString(key);
          if (localizedText != null) return localizedText;
          localizedText = GetExplicitResourceString(key, text, true);
          if (localizedText != null) return localizedText;
        }
        return text;
      }
      set {
        if (_readonly) throw new InvalidOperationException(SiteMapSR.Format(SiteMapSR.SiteMapNode_readonly, "Item"));
        _attributes ??= new NameValueCollection();
        _attributes[key] = value;
      }
    }

    public virtual SiteMapNodeCollection ChildNodes {
      get => _childNodesSet ? _childNodes : _provider.GetChildNodes(this);
      set {
        if (_readonly) throw new InvalidOperationException(SiteMapSR.Format(SiteMapSR.SiteMapNode_readonly, "ChildNodes"));
        _childNodes = value;
        _childNodesSet = true;
      }
    }

    [Localizable(true)]
    public virtual string Description {
      get {
        if (_provider.EnableLocalization) {
          var localizedText = GetImplicitResourceString("description");
          if (localizedText != null) return localizedText;
          localizedText = GetExplicitResourceString("description", _description, true);
          if (localizedText != null) return localizedText;
        }
        return _description ?? string.Empty;
      }
      set {
        if (_readonly) throw new InvalidOperationException(SiteMapSR.Format(SiteMapSR.SiteMapNode_readonly, "Description"));
        _description = value;
      }
    }

    public string Key => _key;

    public virtual bool HasChildNodes {
      get {
        IList children = ChildNodes;
        return children != null && children.Count > 0;
      }
    }

    public virtual SiteMapNode NextSibling {
      get {
        IList siblings = SiblingNodes;
        if (siblings == null) return null;
        var index = siblings.IndexOf(this);
        return index >= 0 && index < siblings.Count - 1 ? (SiteMapNode)siblings[index + 1] : null;
      }
    }

    public virtual SiteMapNode ParentNode {
      get => _parentNodeSet ? _parentNode : _provider.GetParentNode(this);
      set {
        if (_readonly) throw new InvalidOperationException(SiteMapSR.Format(SiteMapSR.SiteMapNode_readonly, "ParentNode"));
        _parentNode = value;
        _parentNodeSet = true;
      }
    }

    public virtual SiteMapNode PreviousSibling {
      get {
        IList siblings = SiblingNodes;
        if (siblings == null) return null;
        var index = siblings.IndexOf(this);
        return index > 0 && index <= siblings.Count - 1 ? (SiteMapNode)siblings[index - 1] : null;
      }
    }

    public SiteMapProvider Provider => _provider;

    public bool ReadOnly {
      get => _readonly;
      set => _readonly = value;
    }

    public string ResourceKey {
      get => _resourceKey;
      set {
        if (_readonly) throw new InvalidOperationException(SiteMapSR.Format(SiteMapSR.SiteMapNode_readonly, "ResourceKey"));
        _resourceKey = value;
      }
    }

    public IList Roles {
      get => _roles;
      set {
        if (_readonly) throw new InvalidOperationException(SiteMapSR.Format(SiteMapSR.SiteMapNode_readonly, "Roles"));
        _roles = value;
      }
    }

    public virtual SiteMapNode RootNode {
      get {
        var root = _provider.RootProvider.RootNode;
        if (root == null) throw new InvalidOperationException(SiteMapSR.Format(SiteMapSR.SiteMapProvider_Invalid_RootNode, ((ProviderBase)_provider.RootProvider).Name));
        return root;
      }
    }

    SiteMapNodeCollection SiblingNodes => ParentNode?.ChildNodes;

    [Localizable(true)]
    public virtual string Title {
      get {
        if (_provider.EnableLocalization) {
          var localizedText = GetImplicitResourceString("title");
          if (localizedText != null) return localizedText;
          localizedText = GetExplicitResourceString("title", _title, true);
          if (localizedText != null) return localizedText;
        }
        return _title ?? string.Empty;
      }
      set {
        if (_readonly) throw new InvalidOperationException(SiteMapSR.Format(SiteMapSR.SiteMapNode_readonly, "Title"));
        _title = value;
      }
    }

    public virtual string Url {
      get => _url ?? string.Empty;
      set {
        if (_readonly) throw new InvalidOperationException(SiteMapSR.Format(SiteMapSR.SiteMapNode_readonly, "Url"));
        if (value != null) _url = value.Trim();
        _virtualPath = CreateVirtualPathFromUrl(_url);
      }
    }

    internal string VirtualPath => _virtualPath;

    static string CreateVirtualPathFromUrl(string url) {
      if (string.IsNullOrEmpty(url)) return null;
      // Only a virtual path without a protocol (no http://...) can be checked against the authorization rules.
      if (!SiteMapUrlPath.IsValidVirtualPathWithoutProtocol(url)) return null;
      if (SiteMapUrlPath.IsAbsolutePhysicalPath(url)) return null;
      if (HttpRuntime.AppDomainAppVirtualPath == null) return null;
      if (SiteMapUrlPath.IsRelativeUrl(url) && !SiteMapUrlPath.IsAppRelativePath(url)) url = SiteMapUrlPath.Combine(SiteMapUrlPath.AppPathString, url);
      var queryStringIndex = url.IndexOf('?');
      if (queryStringIndex != -1) url = url.Substring(0, queryStringIndex);
      return SiteMapUrlPath.CreateAppAbsolute(url);
    }

    public virtual SiteMapNode Clone() {
      var newRoles = _roles != null ? new ArrayList(_roles) : null;
      var newAttributes = _attributes != null ? new NameValueCollection(_attributes) : null;
      var newResourceKeys = _resourceKeys != null ? new NameValueCollection(_resourceKeys) : null;
      return new SiteMapNode(_provider, Key, Url, Title, Description, newRoles, newAttributes, newResourceKeys, _resourceKey);
    }

    public virtual SiteMapNode Clone(bool cloneParentNodes) {
      var current = Clone();
      if (cloneParentNodes) {
        var node = current;
        var parent = ParentNode;
        while (parent != null) {
          var cloneParent = parent.Clone();
          node.ParentNode = cloneParent;
          cloneParent.ChildNodes = new SiteMapNodeCollection(node);
          parent = parent.ParentNode;
          node = cloneParent;
        }
      }
      return current;
    }

    public override bool Equals(object obj) =>
      obj is SiteMapNode node && _key == node.Key && string.Equals(_url, node._url, StringComparison.OrdinalIgnoreCase);

    public SiteMapNodeCollection GetAllNodes() {
      var collection = new SiteMapNodeCollection();
      GetAllNodesRecursive(collection);
      return SiteMapNodeCollection.ReadOnly(collection);
    }

    void GetAllNodesRecursive(SiteMapNodeCollection collection) {
      var childNodes = ChildNodes;
      if (childNodes != null && childNodes.Count > 0) {
        collection.AddRange(childNodes);
        foreach (SiteMapNode node in childNodes) node.GetAllNodesRecursive(collection);
      }
    }

    protected string GetExplicitResourceString(string attributeName, string defaultValue, bool throwIfNotFound) {
      if (attributeName == null) throw new ArgumentNullException(nameof(attributeName));
      string text = null;
      if (_resourceKeys != null) {
        var keys = _resourceKeys.GetValues(attributeName);
        if (keys != null && keys.Length > 1) {
          try {
            text = HttpContext.GetGlobalResourceObject(keys[0], keys[1]) as string;
          }
          catch (MissingManifestResourceException) {
            if (defaultValue != null) return defaultValue;
          }
          if (text == null && throwIfNotFound)
            throw new InvalidOperationException(SiteMapSR.Format(SiteMapSR.Res_not_found_with_class_and_key, keys[0], keys[1]));
        }
      }
      return text;
    }

    public override int GetHashCode() => _key.GetHashCode();

    protected string GetImplicitResourceString(string attributeName) {
      if (attributeName == null) throw new ArgumentNullException(nameof(attributeName));
      string text = null;
      if (!string.IsNullOrEmpty(_resourceKey)) {
        try {
          text = HttpContext.GetGlobalResourceObject(Provider.ResourceKey, ResourceKey + "." + attributeName) as string;
        }
        catch { }
      }
      return text;
    }

    public virtual bool IsAccessibleToUser(HttpContext context) => _provider.IsAccessibleToUser(context, this);

    public virtual bool IsDescendantOf(SiteMapNode node) {
      var parent = ParentNode;
      while (parent != null) {
        if (parent.Equals(node)) return true;
        parent = parent.ParentNode;
      }
      return false;
    }

    public override string ToString() => Title;

    object ICloneable.Clone() => Clone();
  }
}
