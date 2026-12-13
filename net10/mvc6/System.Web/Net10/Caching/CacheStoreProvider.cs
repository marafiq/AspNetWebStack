// 4.8.x's pluggable object cache store (<caching><cache defaultProvider>). The types are here for API compatibility so that a
// custom store compiles and loads; HttpRuntime.Cache on .NET 10 is the adapters' MemoryCache-backed Cache and does not use one.
#nullable disable
using System.Collections;
using System.Collections.Specialized;
using System.Configuration.Provider;

namespace System.Web.Caching {
  public class CacheInsertOptions {
    public CacheDependency Dependencies { get; set; }
    public DateTime AbsoluteExpiration { get; set; } = Cache.NoAbsoluteExpiration;
    public TimeSpan SlidingExpiration { get; set; } = Cache.NoSlidingExpiration;
    public CacheItemPriority Priority { get; set; } = CacheItemPriority.Default;
    public CacheItemRemovedCallback OnRemovedCallback { get; set; }
  }

  public abstract class CacheStoreProvider : ProviderBase, IDisposable {
    public abstract long ItemCount { get; }
    public abstract long SizeInBytes { get; }

    public new abstract void Initialize(string name, NameValueCollection config);
    public abstract object Add(string key, object item, CacheInsertOptions options);
    public abstract object Get(string key);
    public abstract void Insert(string key, object item, CacheInsertOptions options);
    public abstract object Remove(string key);
    public abstract object Remove(string key, CacheItemRemovedReason reason);
    public abstract long Trim(int percent);
    public abstract bool AddDependent(string key, CacheDependency dependency, out DateTime utcLastUpdated);
    public abstract void RemoveDependent(string key, CacheDependency dependency);
    public abstract IDictionaryEnumerator GetEnumerator();
    public abstract void Dispose();
  }
}
