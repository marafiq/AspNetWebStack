namespace System.Web.UI;

[AttributeUsage(AttributeTargets.Class)]
public sealed class ControlValuePropertyAttribute : Attribute
{
	public string Name
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}

	public object DefaultValue
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}

	public ControlValuePropertyAttribute(string name) { }
	public ControlValuePropertyAttribute(string name, object defaultValue) { }
	public ControlValuePropertyAttribute(string name, Type type, string defaultValue) { }
	public override bool Equals(object obj)
{ throw new global::System.PlatformNotSupportedException(); }
	public override int GetHashCode()
{ throw new global::System.PlatformNotSupportedException(); }internal ControlValuePropertyAttribute() { throw new global::System.PlatformNotSupportedException(); }}
