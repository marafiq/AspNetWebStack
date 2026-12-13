namespace System.Web.UI;

[AttributeUsage(AttributeTargets.Class)]
public sealed class PersistChildrenAttribute : Attribute
{
	public static readonly PersistChildrenAttribute Yes;

	public static readonly PersistChildrenAttribute No;

	public static readonly PersistChildrenAttribute Default;

	public bool Persist
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}

	public bool UsesCustomPersistence
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}

	public PersistChildrenAttribute(bool persist) { }
	public PersistChildrenAttribute(bool persist, bool usesCustomPersistence) { }
	public override int GetHashCode()
{ throw new global::System.PlatformNotSupportedException(); }
	public override bool Equals(object obj)
{ throw new global::System.PlatformNotSupportedException(); }
	public override bool IsDefaultAttribute()
{ throw new global::System.PlatformNotSupportedException(); }internal PersistChildrenAttribute() { throw new global::System.PlatformNotSupportedException(); }}
