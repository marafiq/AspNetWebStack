using System.ComponentModel;

namespace System.Web.UI.HtmlControls;
public abstract class HtmlControl : Control, IAttributeAccessor
{
	public AttributeCollection Attributes
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}
	public CssStyleCollection Style
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}
	public virtual string TagName
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}
	public bool Disabled
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		set
{ throw new global::System.PlatformNotSupportedException(); }	}

	protected override bool ViewStateIgnoresCase
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}

	protected HtmlControl() { }
	protected HtmlControl(string tag) { }
	protected override ControlCollection CreateControlCollection()
{ throw new global::System.PlatformNotSupportedException(); }
	protected internal override void Render(HtmlTextWriter writer)
{ throw new global::System.PlatformNotSupportedException(); }
	protected virtual void RenderAttributes(HtmlTextWriter writer)
{ throw new global::System.PlatformNotSupportedException(); }
	protected virtual void RenderBeginTag(HtmlTextWriter writer)
{ throw new global::System.PlatformNotSupportedException(); }
	string IAttributeAccessor.GetAttribute(string name)
{ throw new global::System.PlatformNotSupportedException(); }
	protected virtual string GetAttribute(string name)
{ throw new global::System.PlatformNotSupportedException(); }
	void IAttributeAccessor.SetAttribute(string name, string value)
{ throw new global::System.PlatformNotSupportedException(); }
	protected virtual void SetAttribute(string name, string value)
{ throw new global::System.PlatformNotSupportedException(); }}
