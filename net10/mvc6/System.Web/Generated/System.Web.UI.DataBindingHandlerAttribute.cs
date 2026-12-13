namespace System.Web.UI;

[AttributeUsage(AttributeTargets.Class)]
public sealed class DataBindingHandlerAttribute : Attribute
{
	public static readonly DataBindingHandlerAttribute Default;

	public string HandlerTypeName
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}

	public DataBindingHandlerAttribute() { }
	public DataBindingHandlerAttribute(Type type) { }
	public DataBindingHandlerAttribute(string typeName) { }
	public override bool Equals(object obj)
{ throw new global::System.PlatformNotSupportedException(); }
	public override int GetHashCode()
{ throw new global::System.PlatformNotSupportedException(); }}
