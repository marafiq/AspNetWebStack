// Cache members from System.Web 4.8 that the adapters did not have, found by the member-level contract diff.
#nullable disable
using System.Collections;

namespace System.Web.Caching;

public sealed partial class Cache
{
    // 4.8 returns a snapshot enumerator over key and value.
    public IDictionaryEnumerator GetEnumerator()
    {
        var snapshot = new Hashtable();
        foreach (var pair in _cache)
        {
            snapshot[pair.Key] = pair.Value;
        }

        return snapshot.GetEnumerator();
    }

    public long EffectivePercentagePhysicalMemoryLimit => 100;

    public long EffectivePrivateBytesLimit => GC.GetGCMemoryInfo().TotalAvailableMemoryBytes;
}
