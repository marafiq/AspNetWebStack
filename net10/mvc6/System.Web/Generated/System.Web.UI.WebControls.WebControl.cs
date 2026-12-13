using System.ComponentModel;
using System.Drawing;

namespace System.Web.UI.WebControls;
public class WebControl : Control, IAttributeAccessor
{
	public virtual string AccessKey
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		set
{ throw new global::System.PlatformNotSupportedException(); }	}
	public AttributeCollection Attributes
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}
	public virtual Color BackColor
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		set
{ throw new global::System.PlatformNotSupportedException(); }	}
	public virtual Color BorderColor
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		set
{ throw new global::System.PlatformNotSupportedException(); }	}
	public virtual Unit BorderWidth
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		set
{ throw new global::System.PlatformNotSupportedException(); }	}
	public virtual BorderStyle BorderStyle
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		set
{ throw new global::System.PlatformNotSupportedException(); }	}
	public Style ControlStyle
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}
	public bool ControlStyleCreated
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}
	public virtual string CssClass
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		set
{ throw new global::System.PlatformNotSupportedException(); }	}

	public static string DisabledCssClass
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		set
{ throw new global::System.PlatformNotSupportedException(); }	}
	public CssStyleCollection Style
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}
	public virtual bool Enabled
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		set
{ throw new global::System.PlatformNotSupportedException(); }	}
	public override bool EnableTheming
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		set
{ throw new global::System.PlatformNotSupportedException(); }	}
	public virtual FontInfo Font
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}
	public virtual Color ForeColor
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		set
{ throw new global::System.PlatformNotSupportedException(); }	}
	public bool HasAttributes
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}
	public virtual Unit Height
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		set
{ throw new global::System.PlatformNotSupportedException(); }	}

	protected internal bool IsEnabled
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}
	public virtual bool SupportsDisabledAttribute
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}
	public override string SkinID
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		set
{ throw new global::System.PlatformNotSupportedException(); }	}
	public virtual short TabIndex
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		set
{ throw new global::System.PlatformNotSupportedException(); }	}
	protected virtual HtmlTextWriterTag TagKey
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}
	protected virtual string TagName
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}
	public virtual string ToolTip
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		set
{ throw new global::System.PlatformNotSupportedException(); }	}
	public virtual Unit Width
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		set
{ throw new global::System.PlatformNotSupportedException(); }	}

	protected WebControl() { }
	public WebControl(HtmlTextWriterTag tag) { }
	protected WebControl(string tag) { }
	protected virtual void AddAttributesToRender(HtmlTextWriter writer)
{ throw new global::System.PlatformNotSupportedException(); }
	public void ApplyStyle(Style s)
{ throw new global::System.PlatformNotSupportedException(); }
	public void CopyBaseAttributes(WebControl controlSrc)
{ throw new global::System.PlatformNotSupportedException(); }
	protected virtual Style CreateControlStyle()
{ throw new global::System.PlatformNotSupportedException(); }
	protected override void LoadViewState(object savedState)
{ throw new global::System.PlatformNotSupportedException(); }
	protected override void TrackViewState()
{ throw new global::System.PlatformNotSupportedException(); }
	public void MergeStyle(Style s)
{ throw new global::System.PlatformNotSupportedException(); }
	protected internal override void Render(HtmlTextWriter writer)
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual void RenderBeginTag(HtmlTextWriter writer)
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual void RenderEndTag(HtmlTextWriter writer)
{ throw new global::System.PlatformNotSupportedException(); }
	protected internal virtual void RenderContents(HtmlTextWriter writer)
{ throw new global::System.PlatformNotSupportedException(); }
	protected override object SaveViewState()
{ throw new global::System.PlatformNotSupportedException(); }
	string IAttributeAccessor.GetAttribute(string name)
{ throw new global::System.PlatformNotSupportedException(); }
	void IAttributeAccessor.SetAttribute(string name, string value)
{ throw new global::System.PlatformNotSupportedException(); }}
