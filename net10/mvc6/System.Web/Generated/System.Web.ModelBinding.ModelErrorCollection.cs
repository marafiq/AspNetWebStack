using System.Collections.ObjectModel;

namespace System.Web.ModelBinding;

[Serializable]
public class ModelErrorCollection : Collection<ModelError>
{
	public void Add(Exception exception)
{ throw new global::System.PlatformNotSupportedException(); }
	public void Add(string errorMessage)
{ throw new global::System.PlatformNotSupportedException(); }
	public ModelErrorCollection() { }}
