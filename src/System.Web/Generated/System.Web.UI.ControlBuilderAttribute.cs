namespace System.Web.UI;

[AttributeUsage(AttributeTargets.Class)]
public sealed class ControlBuilderAttribute : Attribute
{
	public static readonly ControlBuilderAttribute Default;

	public Type BuilderType
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}

	public ControlBuilderAttribute(Type builderType) { }
	public override int GetHashCode()
{ throw new global::System.PlatformNotSupportedException(); }
	public override bool Equals(object obj)
{ throw new global::System.PlatformNotSupportedException(); }
	public override bool IsDefaultAttribute()
{ throw new global::System.PlatformNotSupportedException(); }internal ControlBuilderAttribute() { throw new global::System.PlatformNotSupportedException(); }}
