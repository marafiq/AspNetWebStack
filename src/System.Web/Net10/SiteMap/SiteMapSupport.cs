// Internal pieces 4.8's SiteMap code took from elsewhere in System.Web: its messages (System.Web.txt), UrlPath's path arithmetic,
// VirtualPath's checks, HandlerBase's XmlNode attribute readers, ProviderUtil's provider-attribute readers, and the
// MapPath-based file access that 4.8 did through VirtualPath.OpenFile / VirtualFileExists.
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Configuration;
using System.Globalization;
using System.IO;
using System.Text;
using System.Web.Hosting;
using System.Xml;

namespace System.Web {
  internal static class SiteMapSR {
    internal const string Auth_rule_names_cant_contain_char = "Authorization rule names cannot contain the '{0}' character.";
    internal const string Collection_readonly = "Collection is read-only.";
    internal const string Config_provider_must_exist = "The provider '{0}' specified for the defaultProvider does not exist in the providers collection.";
    internal const string Property_Had_Malformed_Url = "The '{0}' property had a malformed URL: {1}.";
    internal const string Provider_Not_Found = "Provider '{0}' was not found.";
    internal const string Provider_must_implement_the_interface = "The provider class '{0}' must implement the class '{1}'.";
    internal const string Provider_no_type_name = "Type name must be specified for this provider.";
    internal const string Provider_must_implement_type = "Provider must implement the class '{0}'.";
    internal const string Res_not_found_with_class_and_key = "The resource object with classname '{0}' and key '{1}' was not found.";
    internal const string SiteMapNodeCollection_Invalid_Type = "Invalid value of type {0} passed in, value must be of type SiteMapNode.";
    internal const string SiteMapNode_readonly = "SiteMapNode is readonly, property {0} cannot be modified.";
    internal const string SiteMapProvider_Circular_Provider = "Circular Providers not allowed.";
    internal const string SiteMapProvider_Invalid_RootNode = "Root node defined in provider {0} is null, root node cannot be null.";
    internal const string SiteMapProvider_Multiple_Providers_With_Identical_Name = "Multiple providers with the same name '{0}' were found. SiteMap requires providers have unique names.";
    internal const string SiteMapProvider_cannot_remove_root_node = "Root node cannot be removed from the providers, use RemoveProvider(string providerName) instead.";
    internal const string SiteMap_feature_disabled = "This feature is currently disabled, please enable section {0} in the configuration file.";
    internal const string XmlSiteMapProvider_Cannot_Be_Inited_Twice = "XmlSiteMapProvider cannot be initialized twice.";
    internal const string XmlSiteMapProvider_Description = "SiteMap provider which reads in .sitemap XML files.";
    internal const string XmlSiteMapProvider_Error_loading_Config_file = "The XML sitemap config file {0} could not be loaded.  {1}";
    internal const string XmlSiteMapProvider_FileName_already_in_use = "The sitemap config file {0} is already used by other nodes or providers.";
    internal const string XmlSiteMapProvider_FileName_does_not_exist = "The file {0} required by XmlSiteMapProvider does not exist.";
    internal const string XmlSiteMapProvider_Invalid_Extension = "The file {0} has an invalid extension, only .sitemap files are allowed in XmlSiteMapProvider.";
    internal const string XmlSiteMapProvider_Multiple_Nodes_With_Identical_Key = "Multiple nodes with the same key '{0}' were found. XmlSiteMapProvider requires that sitemap nodes have unique keys.";
    internal const string XmlSiteMapProvider_Multiple_Nodes_With_Identical_Url = "Multiple nodes with the same URL '{0}' were found. XmlSiteMapProvider requires that sitemap nodes have unique URLs.";
    internal const string XmlSiteMapProvider_Not_Initialized = "XmlSiteMapProvider is not initialized. Call Initialize() method first.";
    internal const string XmlSiteMapProvider_Only_One_SiteMapNode_Required_At_Top = "Exactly one <siteMapNode> element is required directly inside the <siteMap> element.";
    internal const string XmlSiteMapProvider_Only_SiteMapNode_Allowed = "Only <siteMapNode> elements are allowed at this location.";
    internal const string XmlSiteMapProvider_Top_Element_Must_Be_SiteMap = "Top element must be siteMap.";
    internal const string XmlSiteMapProvider_cannot_add_node = "SiteMapNode {0} cannot be found in current provider, only nodes in the same provider can be added.";
    internal const string XmlSiteMapProvider_cannot_find_provider = "Provider {0} cannot be found inside XmlSiteMapProvider {1}.";
    internal const string XmlSiteMapProvider_cannot_remove_node = "SiteMapNode {0} does not exist in provider {1}, it must be removed from provider {2}.";
    internal const string XmlSiteMapProvider_invalid_GetRootNodeCore = "GetRootNode is returning null from Provider {0}, this method must return a non-empty sitemap node.";
    internal const string XmlSiteMapProvider_invalid_resource_key = "Resource key {0} is not valid, it must contain a valid class name and key pair. For example, $resources:'className','key'";
    internal const string XmlSiteMapProvider_invalid_sitemapnode_returned = "Provider {0} must return a valid sitemap node.";
    internal const string XmlSiteMapProvider_missing_siteMapFile = "The {0} attribute must be specified on the XmlSiteMapProvider.";
    internal const string XmlSiteMapProvider_multiple_resource_definition = "Cannot have more than one resource binding on attribute '{0}'. Ensure that this attribute is not bound through an implicit expression, for example, {0}=\"$resources:key\".";
    internal const string XmlSiteMapProvider_resourceKey_cannot_be_empty = "Resource key cannot be empty.";
    internal const string Cross_app_not_allowed = "The virtual path '{0}' maps to another application, which is not allowed.";
    internal const string Cannot_exit_up_top_directory = "Cannot use a leading .. to exit above the top directory.";
    internal const string Invalid_vpath = "'{0}' is not a valid virtual path.";
    internal const string Physical_path_not_allowed = "'{0}' is a physical path, but a virtual path was expected.";
    internal const string Missing_required_attribute = "The '{0}' attribute must be specified on the '{1}' tag.";
    internal const string Empty_attribute = "The '{0}' attribute cannot be an empty string.";
    internal const string Invalid_boolean_attribute = "The '{0}' attribute must be set to 'true' or 'false'.";
    internal const string Config_base_unrecognized_attribute = "Unrecognized attribute '{0}'. Note that attribute names are case-sensitive.";
    internal const string Config_base_no_child_nodes = "Child nodes are not allowed.";
    internal const string Invalid_provider_attribute = "The value '{2}' specified for the attribute '{0}' is invalid in the configuration of the '{1}' provider.";
    internal const string Unexpected_provider_attribute = "The attribute '{0}' is unexpected in the configuration of the '{1}' provider.";

    internal static string Format(string format, params object[] args) => string.Format(CultureInfo.CurrentCulture, format, args);
  }

  // 4.8's UrlPath (the static parts SiteMap uses), with the application path read from HttpRuntime.
  internal static class SiteMapUrlPath {
    const char AppRelativeCharacter = '~';

    // 4.8's HttpRuntime.AppDomainAppVirtualPathString: the application path with a trailing slash, or null outside a host.
    internal static string AppPathString {
      get {
        var p = HttpRuntime.AppDomainAppVirtualPath;
        if (p == null) return null;
        return p.EndsWith('/') ? p : p + "/";
      }
    }

    internal static bool IsRooted(string basepath) => string.IsNullOrEmpty(basepath) || basepath[0] == '/' || basepath[0] == '\\';

    static bool HasScheme(string virtualPath) {
      var colon = virtualPath.IndexOf(':');
      if (colon == -1) return false;
      var slash = virtualPath.IndexOf('/');
      return slash == -1 || colon < slash;
    }

    internal static bool IsRelativeUrl(string virtualPath) => !HasScheme(virtualPath) && !IsRooted(virtualPath);

    internal static bool IsAppRelativePath(string path) {
      if (string.IsNullOrEmpty(path) || path[0] != AppRelativeCharacter) return false;
      return path.Length == 1 || path[1] == '\\' || path[1] == '/';
    }

    internal static bool IsValidVirtualPathWithoutProtocol(string path) => path != null && !HasScheme(path);

    static bool IsSeparator(char ch) => ch == '\\' || ch == '/';

    internal static bool IsUncSharePath(string path) => path.Length > 2 && IsSeparator(path[0]) && IsSeparator(path[1]);

    internal static bool IsAbsolutePhysicalPath(string path) {
      if (path == null || path.Length < 3) return false;
      if (path[1] == ':' && IsSeparator(path[2])) return true;
      return IsUncSharePath(path);
    }

    static void CheckValidVirtualPath(string path) {
      if (IsAbsolutePhysicalPath(path)) throw new HttpException(SiteMapSR.Format(SiteMapSR.Physical_path_not_allowed, path));
      var iqs = path.IndexOf('?');
      if (iqs >= 0) path = path.Substring(0, iqs);
      if (HasScheme(path)) throw new HttpException(SiteMapSR.Format(SiteMapSR.Invalid_vpath, path));
    }

    // 4.8 UrlPath.Combine(basepath, relative), against the application path.
    internal static string Combine(string basepath, string relative) => Combine(AppPathString, basepath, relative);

    internal static string Combine(string appPath, string basepath, string relative) {
      if (string.IsNullOrEmpty(relative)) throw new ArgumentNullException(nameof(relative));
      if (string.IsNullOrEmpty(basepath)) throw new ArgumentNullException(nameof(basepath));
      if (basepath[0] == AppRelativeCharacter && basepath.Length == 1) {
        basepath = "~/";
      }
      else {
        var lastSlash = basepath.LastIndexOf('/');
        if (lastSlash >= 0 && lastSlash < basepath.Length - 1) basepath = basepath.Substring(0, lastSlash + 1);
      }
      CheckValidVirtualPath(relative);
      string path;
      if (IsRooted(relative)) {
        path = relative;
      }
      else {
        if (relative.Length == 1 && relative[0] == AppRelativeCharacter) return appPath;
        if (IsAppRelativePath(relative)) path = appPath.Length > 1 ? appPath + "/" + relative.Substring(2) : "/" + relative.Substring(2);
        else path = basepath.EndsWith('/') ? basepath + relative : basepath + "/" + relative;
      }
      return Reduce(path);
    }

    internal static string Reduce(string path) {
      string queryString = null;
      if (path != null) {
        var iqs = path.IndexOf('?');
        if (iqs >= 0) { queryString = path.Substring(iqs); path = path.Substring(0, iqs); }
      }
      path = FixVirtualPathSlashes(path);
      path = ReduceVirtualPath(path);
      return queryString != null ? path + queryString : path;
    }

    internal static string FixVirtualPathSlashes(string virtualPath) {
      virtualPath = virtualPath.Replace('\\', '/');
      for (;;) {
        var newPath = virtualPath.Replace("//", "/");
        if ((object)newPath == (object)virtualPath) break;
        virtualPath = newPath;
      }
      return virtualPath;
    }

    // 4.8 UrlPath.ReduceVirtualPath: removes "." and ".." segments.
    internal static string ReduceVirtualPath(string path) {
      var length = path.Length;
      int examine;
      for (examine = 0; ; examine++) {
        examine = path.IndexOf('.', examine);
        if (examine < 0) return path;
        if ((examine == 0 || path[examine - 1] == '/')
            && (examine + 1 == length || path[examine + 1] == '/' || (path[examine + 1] == '.' && (examine + 2 == length || path[examine + 2] == '/'))))
          break;
      }
      var list = new List<int>();
      var sb = new StringBuilder();
      examine = 0;
      for (;;) {
        var start = examine;
        examine = path.IndexOf('/', start + 1);
        if (examine < 0) examine = length;
        if (examine - start <= 3 && (examine < 1 || path[examine - 1] == '.') && (start + 1 >= length || path[start + 1] == '.')) {
          if (examine - start == 3) {
            if (list.Count == 0) throw new HttpException(SiteMapSR.Cannot_exit_up_top_directory);
            if (list.Count == 1 && IsAppRelativePath(path)) return ReduceVirtualPath(MakeVirtualPathAppAbsolute(path));
            sb.Length = list[list.Count - 1];
            list.RemoveAt(list.Count - 1);
          }
        }
        else {
          list.Add(sb.Length);
          sb.Append(path, start, examine - start);
        }
        if (examine == length) break;
      }
      var result = sb.ToString();
      if (result.Length == 0) result = length > 0 && path[0] == '/' ? "/" : ".";
      return result;
    }

    internal static string MakeVirtualPathAppAbsolute(string virtualPath) => MakeVirtualPathAppAbsolute(virtualPath, AppPathString ?? "/");

    internal static string MakeVirtualPathAppAbsolute(string virtualPath, string applicationPath) {
      if (virtualPath.Length == 1 && virtualPath[0] == AppRelativeCharacter) return applicationPath;
      if (virtualPath.Length >= 2 && virtualPath[0] == AppRelativeCharacter && (virtualPath[1] == '/' || virtualPath[1] == '\\'))
        return applicationPath.Length > 1 ? applicationPath + virtualPath.Substring(2) : "/" + virtualPath.Substring(2);
      if (!IsRooted(virtualPath)) throw new ArgumentOutOfRangeException(nameof(virtualPath));
      return virtualPath;
    }

    // 4.8 VirtualPath.Create(path, AllowAbsolutePath | AllowAppRelativePath), kept as the application-absolute string.
    internal static string CreateAppAbsolute(string virtualPath) {
      if (string.IsNullOrEmpty(virtualPath)) throw new ArgumentNullException(nameof(virtualPath));
      if (virtualPath.IndexOf('\0') >= 0) throw new HttpException(SiteMapSR.Format(SiteMapSR.Invalid_vpath, virtualPath));
      if (IsAbsolutePhysicalPath(virtualPath)) throw new HttpException(SiteMapSR.Format(SiteMapSR.Physical_path_not_allowed, virtualPath));
      var path = FixVirtualPathSlashes(virtualPath);
      if (!IsRooted(path) && !IsAppRelativePath(path)) throw new ArgumentException(SiteMapSR.Format(SiteMapSR.Invalid_vpath, virtualPath));
      path = ReduceVirtualPath(path);
      return IsAppRelativePath(path) ? MakeVirtualPathAppAbsolute(path) : path;
    }

    // 4.8 VirtualPath.IsWithinAppRoot for an application-absolute path.
    internal static bool IsWithinAppRoot(string appAbsolutePath) {
      var app = HttpRuntime.AppDomainAppVirtualPath;
      if (app == null) return false;
      return StartsWithVirtualPath(appAbsolutePath, app);
    }

    internal static bool StartsWithVirtualPath(string path, string prefix) {
      if (!path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) return false;
      if (path.Length == prefix.Length || prefix.EndsWith('/')) return true;
      return path[prefix.Length] == '/';
    }

    internal static string GetExtension(string virtualPath) {
      var slash = virtualPath.LastIndexOf('/');
      var dot = virtualPath.LastIndexOf('.');
      return dot > slash ? virtualPath.Substring(dot) : string.Empty;
    }

    internal static string GetDirectory(string appAbsolutePath) {
      var slash = appAbsolutePath.LastIndexOf('/');
      return slash < 0 ? "/" : appAbsolutePath.Substring(0, slash + 1);
    }

    // HostingEnvironment.MapPath, resolved to the file's actual name on a case-sensitive file system.
    internal static string MapPath(string appAbsolutePath) {
      string physical;
      try { physical = HostingEnvironment.MapPath(appAbsolutePath); }
      catch (Exception e) when (e is ArgumentException or HttpException or InvalidOperationException) { return null; }
      return physical == null ? null : Microsoft.AspNetCore.SystemWebAdapters.CaseInsensitivePath.Resolve(physical);
    }

    // 4.8 Util.VirtualFileExistsWithAssert: the registered VirtualPathProvider answers, else the mapped file.
    internal static bool FileExists(string appAbsolutePath) {
      var vpp = HostingEnvironment.VirtualPathProvider;
      if (vpp != null) return vpp.FileExists(appAbsolutePath);
      var physical = MapPath(appAbsolutePath);
      return physical != null && File.Exists(physical);
    }

    // 4.8 VirtualPath.OpenFile.
    internal static Stream OpenFile(string appAbsolutePath) {
      var vpp = HostingEnvironment.VirtualPathProvider;
      if (vpp != null) return vpp.GetFile(appAbsolutePath).Open();
      var physical = MapPath(appAbsolutePath) ?? throw new FileNotFoundException(appAbsolutePath);
      return File.OpenRead(physical);
    }
  }

  // 4.8's HandlerBase helpers for reading (and consuming) attributes of a .sitemap XmlNode.
  internal static class SiteMapXml {
    static XmlNode GetAndRemoveAttribute(XmlNode node, string attrib, bool required) {
      var a = node.Attributes.RemoveNamedItem(attrib);
      if (required && a == null) throw new ConfigurationErrorsException(SiteMapSR.Format(SiteMapSR.Missing_required_attribute, attrib, node.Name), node);
      return a;
    }

    internal static XmlNode GetAndRemoveStringAttribute(XmlNode node, string attrib, ref string val) {
      var a = GetAndRemoveAttribute(node, attrib, false);
      if (a != null) val = a.Value;
      return a;
    }

    internal static XmlNode GetAndRemoveNonEmptyStringAttribute(XmlNode node, string attrib, ref string val) {
      var a = GetAndRemoveStringAttribute(node, attrib, ref val);
      if (a != null && val.Length == 0) throw new ConfigurationErrorsException(SiteMapSR.Format(SiteMapSR.Empty_attribute, attrib), a);
      return a;
    }

    internal static XmlNode GetAndRemoveBooleanAttribute(XmlNode node, string attrib, ref bool val) {
      var a = GetAndRemoveAttribute(node, attrib, false);
      if (a != null) {
        if (a.Value == "true") val = true;
        else if (a.Value == "false") val = false;
        else throw new ConfigurationErrorsException(SiteMapSR.Format(SiteMapSR.Invalid_boolean_attribute, a.Name), a);
      }
      return a;
    }

    internal static void CheckForbiddenAttribute(XmlNode node, string attrib) {
      var attr = node.Attributes[attrib];
      if (attr != null) throw new ConfigurationErrorsException(SiteMapSR.Format(SiteMapSR.Config_base_unrecognized_attribute, attrib), attr);
    }

    internal static void CheckForUnrecognizedAttributes(XmlNode node) {
      if (node.Attributes.Count != 0)
        throw new ConfigurationErrorsException(SiteMapSR.Format(SiteMapSR.Config_base_unrecognized_attribute, node.Attributes[0].Name), node.Attributes[0]);
    }

    internal static void CheckForNonCommentChildNodes(XmlNode node) {
      foreach (XmlNode child in node.ChildNodes)
        if (child.NodeType != XmlNodeType.Comment) throw new ConfigurationErrorsException(SiteMapSR.Config_base_no_child_nodes, child);
    }
  }

  // 4.8's ProviderUtil helpers for provider configuration attributes.
  internal static class SiteMapProviderUtil {
    internal static void GetAndRemoveStringAttribute(NameValueCollection config, string attrib, string providerName, ref string val) {
      val = config.Get(attrib);
      config.Remove(attrib);
    }

    internal static void GetAndRemoveBooleanAttribute(NameValueCollection config, string attrib, string providerName, ref bool val) {
      var s = config.Get(attrib);
      if (s != null) {
        if (s == "true") val = true;
        else if (s == "false") val = false;
        else throw new ConfigurationErrorsException(SiteMapSR.Format(SiteMapSR.Invalid_provider_attribute, attrib, providerName, s));
      }
      config.Remove(attrib);
    }

    internal static void CheckUnrecognizedAttributes(NameValueCollection config, string providerName) {
      if (config.Count > 0) {
        var attrib = config.GetKey(0);
        if (!string.IsNullOrEmpty(attrib)) throw new ConfigurationErrorsException(SiteMapSR.Format(SiteMapSR.Unexpected_provider_attribute, attrib, providerName));
      }
    }
  }
}
