using System.Collections;
using System.Collections.Generic;

namespace System.Web.ModelBinding;

[Serializable]
public class ModelStateDictionary : IDictionary<string, ModelState>, ICollection<KeyValuePair<string, ModelState>>, IEnumerable<KeyValuePair<string, ModelState>>, IEnumerable
{
	public int Count
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}

	public bool IsReadOnly
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}

	public bool IsValid
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}

	public ICollection<string> Keys
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}

	public ModelState this[string key]
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		set
{ throw new global::System.PlatformNotSupportedException(); }	}

	public ICollection<ModelState> Values
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}

	public ModelStateDictionary() { }
	public ModelStateDictionary(ModelStateDictionary dictionary) { }
	public void Add(KeyValuePair<string, ModelState> item)
{ throw new global::System.PlatformNotSupportedException(); }
	public void Add(string key, ModelState value)
{ throw new global::System.PlatformNotSupportedException(); }
	public void AddModelError(string key, Exception exception)
{ throw new global::System.PlatformNotSupportedException(); }
	public void AddModelError(string key, string errorMessage)
{ throw new global::System.PlatformNotSupportedException(); }
	public void Clear()
{ throw new global::System.PlatformNotSupportedException(); }
	public bool Contains(KeyValuePair<string, ModelState> item)
{ throw new global::System.PlatformNotSupportedException(); }
	public bool ContainsKey(string key)
{ throw new global::System.PlatformNotSupportedException(); }
	public void CopyTo(KeyValuePair<string, ModelState>[] array, int arrayIndex)
{ throw new global::System.PlatformNotSupportedException(); }
	public IEnumerator<KeyValuePair<string, ModelState>> GetEnumerator()
{ throw new global::System.PlatformNotSupportedException(); }
	public bool IsValidField(string key)
{ throw new global::System.PlatformNotSupportedException(); }
	public void Merge(ModelStateDictionary dictionary)
{ throw new global::System.PlatformNotSupportedException(); }
	public bool Remove(KeyValuePair<string, ModelState> item)
{ throw new global::System.PlatformNotSupportedException(); }
	public bool Remove(string key)
{ throw new global::System.PlatformNotSupportedException(); }
	public void SetModelValue(string key, ValueProviderResult value)
{ throw new global::System.PlatformNotSupportedException(); }
	public bool TryGetValue(string key, out ModelState value)
{ throw new global::System.PlatformNotSupportedException(); }
	IEnumerator IEnumerable.GetEnumerator()
{ throw new global::System.PlatformNotSupportedException(); }}
