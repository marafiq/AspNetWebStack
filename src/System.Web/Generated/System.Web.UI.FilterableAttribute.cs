using System.ComponentModel;

namespace System.Web.UI;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Property)]
public sealed class FilterableAttribute : Attribute
{
	public static readonly FilterableAttribute Yes;

	public static readonly FilterableAttribute No;

	public static readonly FilterableAttribute Default;

	public bool Filterable
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}

	public FilterableAttribute(bool filterable) { }
	public override bool Equals(object obj)
{ throw new global::System.PlatformNotSupportedException(); }
	public override int GetHashCode()
{ throw new global::System.PlatformNotSupportedException(); }
	public override bool IsDefaultAttribute()
{ throw new global::System.PlatformNotSupportedException(); }
	public static bool IsObjectFilterable(object instance)
{ throw new global::System.PlatformNotSupportedException(); }
	public static bool IsPropertyFilterable(PropertyDescriptor propertyDescriptor)
{ throw new global::System.PlatformNotSupportedException(); }
	public static bool IsTypeFilterable(Type type)
{ throw new global::System.PlatformNotSupportedException(); }internal FilterableAttribute() { throw new global::System.PlatformNotSupportedException(); }}
