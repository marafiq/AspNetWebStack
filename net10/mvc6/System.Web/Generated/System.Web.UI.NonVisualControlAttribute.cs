namespace System.Web.UI;

[AttributeUsage(AttributeTargets.Class)]
public sealed class NonVisualControlAttribute : Attribute
{
	public static readonly NonVisualControlAttribute NonVisual;

	public static readonly NonVisualControlAttribute Visual;

	public static readonly NonVisualControlAttribute Default;

	public bool IsNonVisual
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}

	public NonVisualControlAttribute() { }
	public NonVisualControlAttribute(bool nonVisual) { }
	public override bool Equals(object obj)
{ throw new global::System.PlatformNotSupportedException(); }
	public override int GetHashCode()
{ throw new global::System.PlatformNotSupportedException(); }
	public override bool IsDefaultAttribute()
{ throw new global::System.PlatformNotSupportedException(); }}
