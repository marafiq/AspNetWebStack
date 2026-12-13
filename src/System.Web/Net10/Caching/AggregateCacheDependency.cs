// 4.8's AggregateCacheDependency (System.Web/Cache/CacheDependency.cs) over the adapters' CacheDependency: it changes when any
// of the dependencies added to it changes, and Cache.Insert/Add watch it through the base class's change notification.
#nullable disable
using System.Collections;
using System.Text;

namespace System.Web.Caching {
  public sealed class AggregateCacheDependency : CacheDependency {
    ArrayList _dependencies;
    bool _disposed;

    public AggregateCacheDependency() {
      // The base constructor runs FinishInit, as 4.8's constructor did.
    }

    public void Add(params CacheDependency[] dependencies) {
      DateTime utcLastModified = DateTime.MinValue;
      ArgumentNullException.ThrowIfNull(dependencies);

      // copy array argument contents so they can't be changed beneath us
      dependencies = (CacheDependency[])dependencies.Clone();

      // validate contents
      foreach (CacheDependency d in dependencies) {
        if (d == null) throw new ArgumentNullException(nameof(dependencies));
        if (!d.TakeOwnership()) throw new InvalidOperationException(CachingSR.Cache_dependency_used_more_that_once);
      }

      // add dependencies, and check if any have changed
      bool hasChanged = false;
      lock (this) {
        if (!_disposed) {
          _dependencies ??= new ArrayList();
          _dependencies.AddRange(dependencies);
          foreach (CacheDependency d in dependencies) {
            d.SetCacheDependencyChanged((sender, args) => DependencyChanged(sender, args));
            if (d.UtcLastModified > utcLastModified) utcLastModified = d.UtcLastModified;
            if (d.HasChanged) {
              hasChanged = true;
              break;
            }
          }
        }
      }

      SetUtcLastModified(utcLastModified);

      // if a dependency has changed, notify others that we have changed.
      if (hasChanged) NotifyDependencyChanged(this, EventArgs.Empty);
    }

    // Dispose our dependencies. Note that the call to this function is thread safe.
    protected override void DependencyDispose() {
      CacheDependency[] dependencies = null;
      lock (this) {
        _disposed = true;
        if (_dependencies != null) {
          dependencies = (CacheDependency[])_dependencies.ToArray(typeof(CacheDependency));
          _dependencies = null;
        }
      }
      if (dependencies != null) foreach (CacheDependency d in dependencies) d.Dispose();
    }

    // Forward call from the aggregate to the CacheEntry
    void DependencyChanged(object sender, EventArgs e) => NotifyDependencyChanged(sender, e);

    public override string GetUniqueID() {
      StringBuilder sb = null;
      CacheDependency[] dependencies = GetDependencyArray();
      if (dependencies == null) return null;
      foreach (CacheDependency dependency in dependencies) {
        string id = dependency.GetUniqueID();
        if (id == null) {
          // When AggregateCacheDependency contains a dependency for which GetUniqueID() returns null, it should return null.
          return null;
        }
        (sb ??= new StringBuilder()).Append(id);
      }
      return sb?.ToString();
    }

    internal CacheDependency[] GetDependencyArray() {
      lock (this) {
        return (CacheDependency[])_dependencies?.ToArray(typeof(CacheDependency));
      }
    }

    // True when every dependency is a plain file dependency (what custom output cache providers support).
    internal bool IsFileDependency() {
      var dependencies = GetDependencyArray();
      if (dependencies == null) return false;
      foreach (CacheDependency d in dependencies) {
        if (!OutputCache.IsFileDependency(d)) return false;
      }
      return true;
    }

    public override string[] GetFileDependencies() {
      ArrayList fileNames = null;
      var dependencies = GetDependencyArray();
      if (dependencies == null) return null;
      foreach (CacheDependency d in dependencies) {
        // Check if the type is CacheDependency or an Aggregate of CacheDependency
        if (d.GetType() == typeof(CacheDependency) || d.GetType() == typeof(AggregateCacheDependency)) {
          string[] tmpFileNames = d.GetFileDependencies();
          if (tmpFileNames != null) (fileNames ??= new ArrayList()).AddRange(tmpFileNames);
        }
      }
      return (string[])fileNames?.ToArray(typeof(string));
    }
  }
}
