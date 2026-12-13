namespace System.Web.UI;

[AttributeUsage(AttributeTargets.Class)]
public sealed class ParseChildrenAttribute : Attribute
{
	public static readonly ParseChildrenAttribute ParseAsChildren;

	public static readonly ParseChildrenAttribute ParseAsProperties;

	public static readonly ParseChildrenAttribute Default;

	public Type ChildControlType
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}

	public bool ChildrenAsProperties
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		set
{ throw new global::System.PlatformNotSupportedException(); }	}

	public string DefaultProperty
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		set
{ throw new global::System.PlatformNotSupportedException(); }	}

	public ParseChildrenAttribute() { }
	public ParseChildrenAttribute(bool childrenAsProperties) { }
	public ParseChildrenAttribute(Type childControlType) { }
	public ParseChildrenAttribute(bool childrenAsProperties, string defaultProperty) { }
	public override int GetHashCode()
{ throw new global::System.PlatformNotSupportedException(); }
	public override bool Equals(object obj)
{ throw new global::System.PlatformNotSupportedException(); }
	public override bool IsDefaultAttribute()
{ throw new global::System.PlatformNotSupportedException(); }}
