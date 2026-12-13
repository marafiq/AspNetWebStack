namespace System.Web.Compilation;

[AttributeUsage(AttributeTargets.Class, AllowMultiple = false)]
public sealed class BuildProviderAppliesToAttribute : Attribute
{
	public BuildProviderAppliesTo AppliesTo
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}

	public BuildProviderAppliesToAttribute(BuildProviderAppliesTo appliesTo) { }internal BuildProviderAppliesToAttribute() { throw new global::System.PlatformNotSupportedException(); }}
