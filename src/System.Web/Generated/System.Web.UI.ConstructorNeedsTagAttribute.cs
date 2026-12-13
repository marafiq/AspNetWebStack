namespace System.Web.UI;

[AttributeUsage(AttributeTargets.Class)]
public sealed class ConstructorNeedsTagAttribute : Attribute
{
	public bool NeedsTag
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}

	public ConstructorNeedsTagAttribute() { }
	public ConstructorNeedsTagAttribute(bool needsTag) { }}
