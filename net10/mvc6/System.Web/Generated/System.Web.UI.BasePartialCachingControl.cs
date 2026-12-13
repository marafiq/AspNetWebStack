using System.ComponentModel;
using System.Web.Caching;
using System.Web.UI.HtmlControls;

namespace System.Web.UI;

[ToolboxItem(false)]
public abstract class BasePartialCachingControl : Control
{

	public CacheDependency Dependency
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		set
{ throw new global::System.PlatformNotSupportedException(); }	}

	public ControlCachePolicy CachePolicy
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}

	public override void Dispose()
{ throw new global::System.PlatformNotSupportedException(); }
	protected internal override void Render(HtmlTextWriter output)
{ throw new global::System.PlatformNotSupportedException(); }
	protected BasePartialCachingControl() { }}
