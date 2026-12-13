using System.Web.Caching;

namespace System.Web.UI;

public sealed class ControlCachePolicy
{
	public bool SupportsCaching
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}

	public bool Cached
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		set
{ throw new global::System.PlatformNotSupportedException(); }	}

	public TimeSpan Duration
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		set
{ throw new global::System.PlatformNotSupportedException(); }	}

	public HttpCacheVaryByParams VaryByParams
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}

	public string VaryByControl
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		set
{ throw new global::System.PlatformNotSupportedException(); }	}

	public CacheDependency Dependency
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		set
{ throw new global::System.PlatformNotSupportedException(); }	}

	public string ProviderName
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		set
{ throw new global::System.PlatformNotSupportedException(); }	}

	public void SetVaryByCustom(string varyByCustom)
{ throw new global::System.PlatformNotSupportedException(); }
	public void SetSlidingExpiration(bool useSlidingExpiration)
{ throw new global::System.PlatformNotSupportedException(); }
	public void SetExpires(DateTime expirationTime)
{ throw new global::System.PlatformNotSupportedException(); }internal ControlCachePolicy() { throw new global::System.PlatformNotSupportedException(); }}
