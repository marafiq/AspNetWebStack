// 4.8's System.Web.SiteMapProvider. Security trimming checks the node's roles with HttpContext.User.IsInRole, then the
// <authorization> rules for the node's URL through UrlAuthorizationModule.CheckUrlAccessForPrincipal, as 4.8's
// Util.IsUserAllowedToPath did (4.8 also asked FileAuthorizationModule for Windows identities; that has no counterpart here).
using System.Collections;
using System.Collections.Specialized;
using System.Configuration.Provider;
using System.Security.Principal;
using System.Web.Security;
using System.Web.UI;

namespace System.Web {
  public abstract class SiteMapProvider : ProviderBase {
    bool _securityTrimmingEnabled;
    bool _enableLocalization;
    string _resourceKey;

    internal const string _securityTrimmingEnabledAttrName = "securityTrimmingEnabled";
    const string _allRoles = "*";

    SiteMapProvider _rootProvider;
    SiteMapProvider _parentProvider;
    readonly object _resolutionTicket = new();

    internal readonly object _lock = new();

    public virtual SiteMapNode CurrentNode {
      get {
        var context = HttpContext.Current;
        var result = ResolveSiteMapNode(context);
        result ??= FindSiteMapNode(context);
        return ReturnNodeIfAccessible(result);
      }
    }

    public bool EnableLocalization {
      get => _enableLocalization;
      set => _enableLocalization = value;
    }

    public virtual SiteMapProvider ParentProvider {
      get => _parentProvider;
      set => _parentProvider = value;
    }

    public string ResourceKey {
      get => _resourceKey;
      set => _resourceKey = value;
    }

    public virtual SiteMapProvider RootProvider {
      get {
        if (_rootProvider == null) {
          lock (_lock) {
            if (_rootProvider == null) {
              var providers = new Hashtable();
              var candidate = this;
              providers.Add(candidate, null);
              while (candidate.ParentProvider != null) {
                if (providers.Contains(candidate.ParentProvider)) throw new ProviderException(SiteMapSR.SiteMapProvider_Circular_Provider);
                candidate = candidate.ParentProvider;
                providers.Add(candidate, null);
              }
              _rootProvider = candidate;
            }
          }
        }
        return _rootProvider;
      }
    }

    public virtual SiteMapNode RootNode => ReturnNodeIfAccessible(GetRootNodeCore());

    public bool SecurityTrimmingEnabled => _securityTrimmingEnabled;

    public event SiteMapResolveEventHandler SiteMapResolve;

    protected virtual void AddNode(SiteMapNode node) => AddNode(node, null);

    protected internal virtual void AddNode(SiteMapNode node, SiteMapNode parentNode) => throw new NotImplementedException();

    public virtual SiteMapNode FindSiteMapNode(HttpContext context) {
      if (context == null) return null;
      var rawUrl = context.Request.RawUrl;
      var result = FindSiteMapNode(rawUrl);
      if (result == null) {
        var queryStringIndex = rawUrl.IndexOf("?", StringComparison.Ordinal);
        if (queryStringIndex != -1) result = FindSiteMapNode(rawUrl.Substring(0, queryStringIndex));
        if (result == null) {
          // Web Forms pages (none on this runtime, but kept as 4.8 has it): match the path with the page's client query string.
          if (CurrentHandler(context) is Page page) {
            var qs = page.ClientQueryString;
            if (qs.Length > 0) result = FindSiteMapNode(context.Request.Path + "?" + qs);
          }
          result ??= FindSiteMapNode(context.Request.Path);
        }
      }
      return result;
    }

    // A request that didn't come through the System.Web pipeline has no handler feature; it has no Page handler either.
    static IHttpHandler CurrentHandler(HttpContext context) {
      try { return context.CurrentHandler; }
      catch (InvalidOperationException) { return null; }
    }

    public virtual SiteMapNode FindSiteMapNodeFromKey(string key) => FindSiteMapNode(key);

    public abstract SiteMapNode FindSiteMapNode(string rawUrl);

    public abstract SiteMapNodeCollection GetChildNodes(SiteMapNode node);

    public virtual SiteMapNode GetCurrentNodeAndHintAncestorNodes(int upLevel) {
      if (upLevel < -1) throw new ArgumentOutOfRangeException(nameof(upLevel));
      return CurrentNode;
    }

    public virtual SiteMapNode GetCurrentNodeAndHintNeighborhoodNodes(int upLevel, int downLevel) {
      if (upLevel < -1) throw new ArgumentOutOfRangeException(nameof(upLevel));
      if (downLevel < -1) throw new ArgumentOutOfRangeException(nameof(downLevel));
      return CurrentNode;
    }

    public abstract SiteMapNode GetParentNode(SiteMapNode node);

    public virtual SiteMapNode GetParentNodeRelativeToCurrentNodeAndHintDownFromParent(int walkupLevels, int relativeDepthFromWalkup) {
      if (walkupLevels < 0) throw new ArgumentOutOfRangeException(nameof(walkupLevels));
      if (relativeDepthFromWalkup < 0) throw new ArgumentOutOfRangeException(nameof(relativeDepthFromWalkup));
      var currentNode = GetCurrentNodeAndHintAncestorNodes(walkupLevels);
      if (currentNode == null) return null;
      var targetNode = GetParentNodesInternal(currentNode, walkupLevels);
      if (targetNode == null) return null;
      HintNeighborhoodNodes(targetNode, 0, relativeDepthFromWalkup);
      return targetNode;
    }

    public virtual SiteMapNode GetParentNodeRelativeToNodeAndHintDownFromParent(SiteMapNode node, int walkupLevels, int relativeDepthFromWalkup) {
      if (walkupLevels < 0) throw new ArgumentOutOfRangeException(nameof(walkupLevels));
      if (relativeDepthFromWalkup < 0) throw new ArgumentOutOfRangeException(nameof(relativeDepthFromWalkup));
      if (node == null) throw new ArgumentNullException(nameof(node));
      HintAncestorNodes(node, walkupLevels);
      var ancestorNode = GetParentNodesInternal(node, walkupLevels);
      if (ancestorNode == null) return null;
      HintNeighborhoodNodes(ancestorNode, 0, relativeDepthFromWalkup);
      return ancestorNode;
    }

    static SiteMapNode GetParentNodesInternal(SiteMapNode node, int walkupLevels) {
      if (walkupLevels <= 0) return node;
      do {
        node = node.ParentNode;
        walkupLevels--;
      } while (node != null && walkupLevels != 0);
      return node;
    }

    // The provider's own root node, which the parent provider uses to link this provider's tree into its own.
    protected internal abstract SiteMapNode GetRootNodeCore();

    protected static SiteMapNode GetRootNodeCoreFromProvider(SiteMapProvider provider) => provider.GetRootNodeCore();

    public virtual void HintAncestorNodes(SiteMapNode node, int upLevel) {
      if (node == null) throw new ArgumentNullException(nameof(node));
      if (upLevel < -1) throw new ArgumentOutOfRangeException(nameof(upLevel));
    }

    public virtual void HintNeighborhoodNodes(SiteMapNode node, int upLevel, int downLevel) {
      if (node == null) throw new ArgumentNullException(nameof(node));
      if (upLevel < -1) throw new ArgumentOutOfRangeException(nameof(upLevel));
      if (downLevel < -1) throw new ArgumentOutOfRangeException(nameof(downLevel));
    }

    public override void Initialize(string name, NameValueCollection attributes) {
      if (attributes != null) {
        if (string.IsNullOrEmpty(attributes["description"])) {
          attributes.Remove("description");
          attributes.Add("description", GetType().Name);
        }
        SiteMapProviderUtil.GetAndRemoveBooleanAttribute(attributes, _securityTrimmingEnabledAttrName, Name, ref _securityTrimmingEnabled);
      }
      base.Initialize(name, attributes);
    }

    public virtual bool IsAccessibleToUser(HttpContext context, SiteMapNode node) {
      if (node == null) throw new ArgumentNullException(nameof(node));
      if (context == null) throw new ArgumentNullException(nameof(context));
      if (!SecurityTrimmingEnabled) return true;
      if (node.Roles != null) {
        foreach (string role in node.Roles) {
          if (role == _allRoles || context.User != null && context.User.IsInRole(role)) return true;
        }
      }
      var virtualPath = node.VirtualPath;
      if (virtualPath == null || !SiteMapUrlPath.IsWithinAppRoot(virtualPath)) return false;
      return IsUserAllowedToPath(context, virtualPath);
    }

    // 4.8 UrlAuthorizationModule.IsUserAllowedToPath: the <authorization> rules that apply to the path, for the current user and verb.
    static bool IsUserAllowedToPath(HttpContext context, string virtualPath) {
      IPrincipal user = context.User ?? new GenericPrincipal(new GenericIdentity(string.Empty), Array.Empty<string>());
      var verb = context.Request?.RequestType ?? "GET";
      return UrlAuthorizationModule.CheckUrlAccessForPrincipal(virtualPath, user, verb);
    }

    protected internal virtual void RemoveNode(SiteMapNode node) => throw new NotImplementedException();

    protected SiteMapNode ResolveSiteMapNode(HttpContext context) {
      var eventHandler = SiteMapResolve;
      if (eventHandler == null) return null;
      if (!context.Items.Contains(_resolutionTicket)) {
        context.Items.Add(_resolutionTicket, true);
        try {
          foreach (var d in eventHandler.GetInvocationList()) {
            var ret = ((SiteMapResolveEventHandler)d)(this, new SiteMapResolveEventArgs(context, this));
            if (ret != null) return ret;
          }
        }
        finally {
          context.Items.Remove(_resolutionTicket);
        }
      }
      return null;
    }

    internal SiteMapNode ReturnNodeIfAccessible(SiteMapNode node) =>
      node != null && node.IsAccessibleToUser(HttpContext.Current) ? node : null;
  }
}
