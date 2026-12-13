using System.ComponentModel;

namespace System.Web.UI.Adapters;

public abstract class ControlAdapter
{
	protected Control Control
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}
	protected Page Page
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}
	protected PageAdapter PageAdapter
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}

	protected HttpBrowserCapabilities Browser
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}

	protected internal virtual void OnInit(EventArgs e)
{ throw new global::System.PlatformNotSupportedException(); }
	protected internal virtual void OnLoad(EventArgs e)
{ throw new global::System.PlatformNotSupportedException(); }
	protected internal virtual void OnPreRender(EventArgs e)
{ throw new global::System.PlatformNotSupportedException(); }
	protected internal virtual void Render(HtmlTextWriter writer)
{ throw new global::System.PlatformNotSupportedException(); }
	protected virtual void RenderChildren(HtmlTextWriter writer)
{ throw new global::System.PlatformNotSupportedException(); }
	protected internal virtual void OnUnload(EventArgs e)
{ throw new global::System.PlatformNotSupportedException(); }
	protected internal virtual void BeginRender(HtmlTextWriter writer)
{ throw new global::System.PlatformNotSupportedException(); }
	protected internal virtual void CreateChildControls()
{ throw new global::System.PlatformNotSupportedException(); }
	protected internal virtual void EndRender(HtmlTextWriter writer)
{ throw new global::System.PlatformNotSupportedException(); }
	protected internal virtual void LoadAdapterControlState(object state)
{ throw new global::System.PlatformNotSupportedException(); }
	protected internal virtual void LoadAdapterViewState(object state)
{ throw new global::System.PlatformNotSupportedException(); }
	protected internal virtual object SaveAdapterControlState()
{ throw new global::System.PlatformNotSupportedException(); }
	protected internal virtual object SaveAdapterViewState()
{ throw new global::System.PlatformNotSupportedException(); }
	protected ControlAdapter() { }}
