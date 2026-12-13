// 4.8's System.Web.SiteMapNodeCollection. The Web Forms data-source members (GetDataSourceView, GetHierarchicalDataSourceView,
// GetHierarchyData) and IHierarchicalEnumerable are left out: SiteMapDataSource and System.Web.UI.IHierarchyData don't exist here.
using System.Collections;

namespace System.Web {
  public class SiteMapNodeCollection : IList {
    internal static SiteMapNodeCollection Empty = new ReadOnlySiteMapNodeCollection(new SiteMapNodeCollection());
    readonly int _initialSize = 10;
    ArrayList _innerList;

    public SiteMapNodeCollection() { }

    public SiteMapNodeCollection(int capacity) {
      _initialSize = capacity;
    }

    public SiteMapNodeCollection(SiteMapNode value) {
      if (value == null) throw new ArgumentNullException(nameof(value));
      _initialSize = 1;
      List.Add(value);
    }

    public SiteMapNodeCollection(SiteMapNode[] value) {
      if (value == null) throw new ArgumentNullException(nameof(value));
      _initialSize = value.Length;
      AddRangeInternal(value);
    }

    public SiteMapNodeCollection(SiteMapNodeCollection value) {
      if (value == null) throw new ArgumentNullException(nameof(value));
      _initialSize = value.Count;
      AddRangeInternal(value);
    }

    public virtual int Count => List.Count;

    public virtual bool IsSynchronized => List.IsSynchronized;

    public virtual object SyncRoot => List.SyncRoot;

    ArrayList List => _innerList ??= new ArrayList(_initialSize);

    public virtual bool IsFixedSize => false;

    public virtual bool IsReadOnly => false;

    public virtual SiteMapNode this[int index] {
      get => (SiteMapNode)List[index];
      set {
        if (value == null) throw new ArgumentNullException(nameof(value));
        List[index] = value;
      }
    }

    public virtual int Add(SiteMapNode value) {
      if (value == null) throw new ArgumentNullException(nameof(value));
      return List.Add(value);
    }

    public virtual void AddRange(SiteMapNode[] value) => AddRangeInternal(value);

    public virtual void AddRange(SiteMapNodeCollection value) => AddRangeInternal(value);

    void AddRangeInternal(IList value) {
      if (value == null) throw new ArgumentNullException(nameof(value));
      List.AddRange(value);
    }

    public virtual void Clear() => List.Clear();

    public virtual bool Contains(SiteMapNode value) => List.Contains(value);

    public virtual void CopyTo(SiteMapNode[] array, int index) => CopyToInternal(array, index);

    internal virtual void CopyToInternal(Array array, int index) => List.CopyTo(array, index);

    public virtual IEnumerator GetEnumerator() => List.GetEnumerator();

    public virtual int IndexOf(SiteMapNode value) => List.IndexOf(value);

    public virtual void Insert(int index, SiteMapNode value) {
      if (value == null) throw new ArgumentNullException(nameof(value));
      List.Insert(index, value);
    }

    protected virtual void OnValidate(object value) {
      if (value == null) throw new ArgumentNullException(nameof(value));
      if (value is not SiteMapNode) throw new ArgumentException(SiteMapSR.Format(SiteMapSR.SiteMapNodeCollection_Invalid_Type, value.GetType().ToString()));
    }

    public static SiteMapNodeCollection ReadOnly(SiteMapNodeCollection collection) {
      if (collection == null) throw new ArgumentNullException(nameof(collection));
      return new ReadOnlySiteMapNodeCollection(collection);
    }

    public virtual void Remove(SiteMapNode value) {
      if (value == null) throw new ArgumentNullException(nameof(value));
      List.Remove(value);
    }

    public virtual void RemoveAt(int index) => List.RemoveAt(index);

    int ICollection.Count => Count;
    bool ICollection.IsSynchronized => IsSynchronized;
    object ICollection.SyncRoot => SyncRoot;
    void ICollection.CopyTo(Array array, int index) => CopyToInternal(array, index);

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    bool IList.IsFixedSize => IsFixedSize;
    bool IList.IsReadOnly => IsReadOnly;

    object IList.this[int index] {
      get => this[index];
      set {
        OnValidate(value);
        this[index] = (SiteMapNode)value;
      }
    }

    int IList.Add(object value) { OnValidate(value); return Add((SiteMapNode)value); }
    void IList.Clear() => Clear();
    bool IList.Contains(object value) { OnValidate(value); return Contains((SiteMapNode)value); }
    int IList.IndexOf(object value) { OnValidate(value); return IndexOf((SiteMapNode)value); }
    void IList.Insert(int index, object value) { OnValidate(value); Insert(index, (SiteMapNode)value); }
    void IList.Remove(object value) { OnValidate(value); Remove((SiteMapNode)value); }
    void IList.RemoveAt(int index) => RemoveAt(index);

    sealed class ReadOnlySiteMapNodeCollection : SiteMapNodeCollection {
      readonly SiteMapNodeCollection _internalCollection;

      internal ReadOnlySiteMapNodeCollection(SiteMapNodeCollection collection) {
        _internalCollection = collection ?? throw new ArgumentNullException(nameof(collection));
      }

      public override int Count => _internalCollection.Count;
      public override bool IsFixedSize => true;
      public override bool IsReadOnly => true;
      public override bool IsSynchronized => _internalCollection.IsSynchronized;
      public override object SyncRoot => _internalCollection.SyncRoot;

      public override int Add(SiteMapNode value) => throw new NotSupportedException(SiteMapSR.Collection_readonly);
      public override void AddRange(SiteMapNode[] value) => throw new NotSupportedException(SiteMapSR.Collection_readonly);
      public override void AddRange(SiteMapNodeCollection value) => throw new NotSupportedException(SiteMapSR.Collection_readonly);
      public override void Clear() => throw new NotSupportedException(SiteMapSR.Collection_readonly);
      public override bool Contains(SiteMapNode node) => _internalCollection.Contains(node);
      internal override void CopyToInternal(Array array, int index) => _internalCollection.List.CopyTo(array, index);

      public override SiteMapNode this[int index] {
        get => _internalCollection[index];
        set => throw new NotSupportedException(SiteMapSR.Collection_readonly);
      }

      public override IEnumerator GetEnumerator() => _internalCollection.GetEnumerator();
      public override int IndexOf(SiteMapNode value) => _internalCollection.IndexOf(value);
      public override void Insert(int index, SiteMapNode value) => throw new NotSupportedException(SiteMapSR.Collection_readonly);
      public override void Remove(SiteMapNode value) => throw new NotSupportedException(SiteMapSR.Collection_readonly);
      public override void RemoveAt(int index) => throw new NotSupportedException(SiteMapSR.Collection_readonly);
    }
  }
}
