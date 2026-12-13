using System.Collections;

namespace System.Web.UI;

public class ControlCollection : ICollection, IEnumerable
{
	public virtual int Count
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}

	protected Control Owner
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}

	public object SyncRoot
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}

	public bool IsReadOnly
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}

	public bool IsSynchronized
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}

	public virtual Control this[int index]
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}

	public ControlCollection(Control owner) { }
	public virtual void Add(Control child)
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual void AddAt(int index, Control child)
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual void Clear()
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual bool Contains(Control c)
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual int IndexOf(Control value)
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual IEnumerator GetEnumerator()
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual void CopyTo(Array array, int index)
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual void RemoveAt(int index)
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual void Remove(Control value)
{ throw new global::System.PlatformNotSupportedException(); }internal ControlCollection() { throw new global::System.PlatformNotSupportedException(); }}
