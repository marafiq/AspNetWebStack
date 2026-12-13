// 4.7.2's System.Web.Globalization (IStringLocalizerProvider.cs, ResourceFileStringLocalizerProvider.cs, StringLocalizerProviders.cs).
// ResourceFileStringLocalizerProvider reads ~/App_LocalResources/DataAnnotation.Localization[.culture].resx, the resources 4.8
// compiled into the application root's local resources assembly, through System.Web.Net10.AppResources.
// In 4.8 the only consumer is Web Forms model binding (System.Web.ModelBinding.DataAnnotationsModelValidator and
// DisplayAttributeAdapter); MVC 5's own DataAnnotationsModelValidator never calls it, so MVC validation messages are unchanged.
#nullable disable
using System.Collections.Concurrent;
using System.Globalization;
using System.Web.Net10;

namespace System.Web.Globalization {
  public interface IStringLocalizerProvider {
    // The localized string with the given name, formatted with the arguments.
    string GetLocalizedString(CultureInfo culture, string name, params object[] arguments);
  }

  public sealed class ResourceFileStringLocalizerProvider : IStringLocalizerProvider {
    readonly ConcurrentDictionary<string, object> _missingManifestCache = new ConcurrentDictionary<string, object>();
    public const string ResourceFileName = "DataAnnotation.Localization";

    public ResourceFileStringLocalizerProvider() { }

    public string GetLocalizedString(CultureInfo culture, string name, params object[] arguments) {
      if (culture == null) throw new ArgumentNullException(nameof(culture));
      if (string.IsNullOrEmpty(name)) return name;

      // No localized string gives null; callers fall back to the attribute's ErrorMessage.
      var format = GetStringSafely(name, culture);
      return format != null ? string.Format(format, arguments) : format;
    }

    string GetStringSafely(string name, CultureInfo culture) {
      if (culture == null) throw new ArgumentNullException(nameof(culture));

      var cacheKey = string.Format("n={0}&c={1}", name, culture.Name);
      if (_missingManifestCache.ContainsKey(cacheKey)) return null;

      string localizedString = null;
      try {
        // 4.8: ResourceManager over the root local resources assembly; no resources for the name means null.
        localizedString = (string)AppResources.GetAppLocal(ResourceFileName, name, culture, out bool found);
        if (!found) _missingManifestCache.TryAdd(cacheKey, null);
      }
      catch (Exception) {
        _missingManifestCache.TryAdd(cacheKey, null);
      }
      return localizedString;
    }
  }

  public static class StringLocalizerProviders {
    static IStringLocalizerProvider _dataAnnotationStringLocalizerProvider;
    static bool _setStringLocalizerProvider = false;

    // The provider used by the DataAnnotations validators. Setting null opts out of this localization.
    public static IStringLocalizerProvider DataAnnotationStringLocalizerProvider {
      get {
        if (_dataAnnotationStringLocalizerProvider == null && !_setStringLocalizerProvider)
          _dataAnnotationStringLocalizerProvider = new ResourceFileStringLocalizerProvider();
        return _dataAnnotationStringLocalizerProvider;
      }
      set {
        _dataAnnotationStringLocalizerProvider = value;
        _setStringLocalizerProvider = true;
      }
    }
  }
}
