using System.Globalization;
using System.Runtime.CompilerServices;

namespace System.Web.ModelBinding;

[Serializable]
public class ValueProviderResult
{
	public string AttemptedValue
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		protected set
{ throw new global::System.PlatformNotSupportedException(); }	}

	public CultureInfo Culture
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		protected set
{ throw new global::System.PlatformNotSupportedException(); }	}

	public object RawValue
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		protected set
{ throw new global::System.PlatformNotSupportedException(); }	}

	protected ValueProviderResult() { }
	public ValueProviderResult(object rawValue, string attemptedValue, CultureInfo culture) { }
	public object ConvertTo(Type type)
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual object ConvertTo(Type type, CultureInfo culture)
{ throw new global::System.PlatformNotSupportedException(); }}
