namespace System.Web.UI;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Property)]
public sealed class ThemeableAttribute : Attribute
{
	public static readonly ThemeableAttribute Yes;

	public static readonly ThemeableAttribute No;

	public static readonly ThemeableAttribute Default;

	public bool Themeable
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}

	public ThemeableAttribute(bool themeable) { }
	public override bool Equals(object obj)
{ throw new global::System.PlatformNotSupportedException(); }
	public override int GetHashCode()
{ throw new global::System.PlatformNotSupportedException(); }
	public override bool IsDefaultAttribute()
{ throw new global::System.PlatformNotSupportedException(); }
	public static bool IsObjectThemeable(object instance)
{ throw new global::System.PlatformNotSupportedException(); }
	public static bool IsTypeThemeable(Type type)
{ throw new global::System.PlatformNotSupportedException(); }internal ThemeableAttribute() { throw new global::System.PlatformNotSupportedException(); }}
