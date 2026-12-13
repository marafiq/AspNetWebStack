// 4.8's System.Web.StaticSiteMapProvider: a provider whose whole tree is built once (BuildSiteMap) and kept in lookup tables
// by key, by URL (case-insensitive), by parent and by child collection.
using System.Collections;

namespace System.Web {
  public abstract class StaticSiteMapProvider : SiteMapProvider {
    Hashtable _childNodeCollectionTable;
    Hashtable _keyTable;
    Hashtable _parentNodeTable;
    Hashtable _urlTable;

    internal IDictionary ChildNodeCollectionTable {
      get {
        if (_childNodeCollectionTable == null) lock (_lock) _childNodeCollectionTable ??= new Hashtable();
        return _childNodeCollectionTable;
      }
    }

    internal IDictionary KeyTable {
      get {
        if (_keyTable == null) lock (_lock) _keyTable ??= new Hashtable();
        return _keyTable;
      }
    }

    internal IDictionary ParentNodeTable {
      get {
        if (_parentNodeTable == null) lock (_lock) _parentNodeTable ??= new Hashtable();
        return _parentNodeTable;
      }
    }

    internal IDictionary UrlTable {
      get {
        if (_urlTable == null) lock (_lock) _urlTable ??= new Hashtable(StringComparer.OrdinalIgnoreCase);
        return _urlTable;
      }
    }

    protected internal override void AddNode(SiteMapNode node, SiteMapNode parentNode) {
      if (node == null) throw new ArgumentNullException(nameof(node));
      lock (_lock) {
        var validUrl = false;
        var url = node.Url;
        if (!string.IsNullOrEmpty(url)) {
          if (HttpRuntime.AppDomainAppVirtualPath != null) {
            if (!SiteMapUrlPath.IsAbsolutePhysicalPath(url)) {
              url = SiteMapUrlPath.Combine(SiteMapUrlPath.AppPathString, url);
              // Normalize the url so it's app-absolute.
              url = SiteMapUrlPath.MakeVirtualPathAppAbsolute(url);
            }
            if (UrlTable[url] != null)
              throw new InvalidOperationException(SiteMapSR.Format(SiteMapSR.XmlSiteMapProvider_Multiple_Nodes_With_Identical_Url, url));
          }
          validUrl = true;
        }
        var key = node.Key;
        if (KeyTable.Contains(key)) throw new InvalidOperationException(SiteMapSR.Format(SiteMapSR.XmlSiteMapProvider_Multiple_Nodes_With_Identical_Key, key));
        KeyTable[key] = node;
        if (validUrl) UrlTable[url] = node;
        if (parentNode != null) {
          ParentNodeTable[node] = parentNode;
          if (ChildNodeCollectionTable[parentNode] == null) ChildNodeCollectionTable[parentNode] = new SiteMapNodeCollection();
          ((SiteMapNodeCollection)ChildNodeCollectionTable[parentNode]).Add(node);
        }
      }
    }

    public abstract SiteMapNode BuildSiteMap();

    protected virtual void Clear() {
      lock (_lock) {
        _childNodeCollectionTable?.Clear();
        _urlTable?.Clear();
        _parentNodeTable?.Clear();
        _keyTable?.Clear();
      }
    }

    public override SiteMapNode FindSiteMapNodeFromKey(string key) {
      var result = base.FindSiteMapNodeFromKey(key);
      result ??= (SiteMapNode)KeyTable[key];
      return ReturnNodeIfAccessible(result);
    }

    public override SiteMapNode FindSiteMapNode(string rawUrl) {
      if (rawUrl == null) throw new ArgumentNullException(nameof(rawUrl));
      rawUrl = rawUrl.Trim();
      if (rawUrl.Length == 0) return null;
      // Make sure it is an app absolute url
      if (SiteMapUrlPath.IsAppRelativePath(rawUrl)) rawUrl = SiteMapUrlPath.MakeVirtualPathAppAbsolute(rawUrl);
      BuildSiteMap();
      return ReturnNodeIfAccessible((SiteMapNode)UrlTable[rawUrl]);
    }

    public override SiteMapNodeCollection GetChildNodes(SiteMapNode node) {
      if (node == null) throw new ArgumentNullException(nameof(node));
      BuildSiteMap();
      var collection = (SiteMapNodeCollection)ChildNodeCollectionTable[node];
      if (collection == null) {
        var childNodeFromKey = (SiteMapNode)KeyTable[node.Key];
        if (childNodeFromKey != null) collection = (SiteMapNodeCollection)ChildNodeCollectionTable[childNodeFromKey];
      }
      if (collection != null) {
        if (!SecurityTrimmingEnabled) return SiteMapNodeCollection.ReadOnly(collection);
        var context = HttpContext.Current;
        var trimmedCollection = new SiteMapNodeCollection(collection.Count);
        foreach (SiteMapNode subNode in collection) if (subNode.IsAccessibleToUser(context)) trimmedCollection.Add(subNode);
        return SiteMapNodeCollection.ReadOnly(trimmedCollection);
      }
      return SiteMapNodeCollection.Empty;
    }

    public override SiteMapNode GetParentNode(SiteMapNode node) {
      if (node == null) throw new ArgumentNullException(nameof(node));
      BuildSiteMap();
      var parent = (SiteMapNode)ParentNodeTable[node];
      if (parent == null) {
        // Try to find the original node in the table using the key
        var fallbackNode = (SiteMapNode)KeyTable[node.Key];
        if (fallbackNode != null) parent = (SiteMapNode)ParentNodeTable[fallbackNode];
      }
      // Try the parent providers.
      if (parent == null && ParentProvider != null) parent = ParentProvider.GetParentNode(node);
      return ReturnNodeIfAccessible(parent);
    }

    protected internal override void RemoveNode(SiteMapNode node) {
      if (node == null) throw new ArgumentNullException(nameof(node));
      lock (_lock) {
        var oldParent = (SiteMapNode)ParentNodeTable[node];
        if (ParentNodeTable.Contains(node)) ParentNodeTable.Remove(node);
        if (oldParent != null) {
          var collection = (SiteMapNodeCollection)ChildNodeCollectionTable[oldParent];
          if (collection != null && collection.Contains(node)) collection.Remove(node);
        }
        var url = node.Url;
        if (url != null && url.Length > 0 && UrlTable.Contains(url)) UrlTable.Remove(url);
        var key = node.Key;
        if (KeyTable.Contains(key)) KeyTable.Remove(key);
      }
    }
  }
}
