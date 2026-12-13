namespace System.Web.UI;

[AttributeUsage(AttributeTargets.Class)]
public sealed class FileLevelControlBuilderAttribute : Attribute
{
	public static readonly FileLevelControlBuilderAttribute Default;

	public Type BuilderType
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}

	public FileLevelControlBuilderAttribute(Type builderType) { }
	public override int GetHashCode()
{ throw new global::System.PlatformNotSupportedException(); }
	public override bool Equals(object obj)
{ throw new global::System.PlatformNotSupportedException(); }
	public override bool IsDefaultAttribute()
{ throw new global::System.PlatformNotSupportedException(); }internal FileLevelControlBuilderAttribute() { throw new global::System.PlatformNotSupportedException(); }}
