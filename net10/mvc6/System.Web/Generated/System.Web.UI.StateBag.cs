using System.Collections;

namespace System.Web.UI;

public sealed class StateBag : IStateManager, IDictionary, ICollection, IEnumerable
{
	public int Count
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}

	public ICollection Keys
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}

	public ICollection Values
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}

	public object this[string key]
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		set
{ throw new global::System.PlatformNotSupportedException(); }	}

	object IDictionary.this[object key]
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		set
{ throw new global::System.PlatformNotSupportedException(); }	}

	bool IDictionary.IsFixedSize
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}

	bool IDictionary.IsReadOnly
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}

	bool ICollection.IsSynchronized
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}

	object ICollection.SyncRoot
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}

	bool IStateManager.IsTrackingViewState
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}

	public StateBag() { }
	public StateBag(bool ignoreCase) { }
	public StateItem Add(string key, object value)
{ throw new global::System.PlatformNotSupportedException(); }
	void IDictionary.Add(object key, object value)
{ throw new global::System.PlatformNotSupportedException(); }
	public void Clear()
{ throw new global::System.PlatformNotSupportedException(); }
	public IDictionaryEnumerator GetEnumerator()
{ throw new global::System.PlatformNotSupportedException(); }
	public bool IsItemDirty(string key)
{ throw new global::System.PlatformNotSupportedException(); }
	public void Remove(string key)
{ throw new global::System.PlatformNotSupportedException(); }
	void IDictionary.Remove(object key)
{ throw new global::System.PlatformNotSupportedException(); }
	public void SetDirty(bool dirty)
{ throw new global::System.PlatformNotSupportedException(); }
	public void SetItemDirty(string key, bool dirty)
{ throw new global::System.PlatformNotSupportedException(); }
	bool IDictionary.Contains(object key)
{ throw new global::System.PlatformNotSupportedException(); }
	IEnumerator IEnumerable.GetEnumerator()
{ throw new global::System.PlatformNotSupportedException(); }
	void ICollection.CopyTo(Array array, int index)
{ throw new global::System.PlatformNotSupportedException(); }
	void IStateManager.LoadViewState(object state)
{ throw new global::System.PlatformNotSupportedException(); }
	void IStateManager.TrackViewState()
{ throw new global::System.PlatformNotSupportedException(); }
	object IStateManager.SaveViewState()
{ throw new global::System.PlatformNotSupportedException(); }}
