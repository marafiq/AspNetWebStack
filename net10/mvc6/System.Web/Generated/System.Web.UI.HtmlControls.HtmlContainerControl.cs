using System.ComponentModel;

namespace System.Web.UI.HtmlControls;

public abstract class HtmlContainerControl : HtmlControl
{
	public virtual string InnerHtml
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		set
{ throw new global::System.PlatformNotSupportedException(); }	}
	public virtual string InnerText
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		set
{ throw new global::System.PlatformNotSupportedException(); }	}

	protected HtmlContainerControl() { }
	public HtmlContainerControl(string tag) { }
	protected override ControlCollection CreateControlCollection()
{ throw new global::System.PlatformNotSupportedException(); }
	protected override void LoadViewState(object savedState)
{ throw new global::System.PlatformNotSupportedException(); }
	protected internal override void Render(HtmlTextWriter writer)
{ throw new global::System.PlatformNotSupportedException(); }
	protected override void RenderAttributes(HtmlTextWriter writer)
{ throw new global::System.PlatformNotSupportedException(); }
	protected virtual void RenderEndTag(HtmlTextWriter writer)
{ throw new global::System.PlatformNotSupportedException(); }}
