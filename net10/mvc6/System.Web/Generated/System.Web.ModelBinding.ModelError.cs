using System.Runtime.CompilerServices;

namespace System.Web.ModelBinding;

[Serializable]
public class ModelError
{
	public Exception Exception
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		private set
{ throw new global::System.PlatformNotSupportedException(); }	}

	public string ErrorMessage
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		private set
{ throw new global::System.PlatformNotSupportedException(); }	}

	public ModelError(Exception exception) { }
	public ModelError(Exception exception, string errorMessage) { }
	public ModelError(string errorMessage) { }internal ModelError() { throw new global::System.PlatformNotSupportedException(); }}
