using System.Collections.Specialized;
using System.ComponentModel;

namespace System.Web.UI.WebControls;
public class CheckBox : WebControl, IPostBackDataHandler, ICheckBoxControl
{
	public virtual bool AutoPostBack
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		set
{ throw new global::System.PlatformNotSupportedException(); }	}
	public virtual bool CausesValidation
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		set
{ throw new global::System.PlatformNotSupportedException(); }	}
	public virtual bool Checked
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		set
{ throw new global::System.PlatformNotSupportedException(); }	}
	public AttributeCollection InputAttributes
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}
	public AttributeCollection LabelAttributes
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}
	public virtual string Text
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		set
{ throw new global::System.PlatformNotSupportedException(); }	}
	public virtual TextAlign TextAlign
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		set
{ throw new global::System.PlatformNotSupportedException(); }	}
	public virtual string ValidationGroup
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		set
{ throw new global::System.PlatformNotSupportedException(); }	}
	public event EventHandler CheckedChanged
	{
		add
{ throw new global::System.PlatformNotSupportedException(); }		remove
{ throw new global::System.PlatformNotSupportedException(); }	}

	public CheckBox() { }
	protected override void AddAttributesToRender(HtmlTextWriter writer)
{ throw new global::System.PlatformNotSupportedException(); }
	protected override void LoadViewState(object savedState)
{ throw new global::System.PlatformNotSupportedException(); }
	protected virtual void OnCheckedChanged(EventArgs e)
{ throw new global::System.PlatformNotSupportedException(); }
	protected internal override void OnPreRender(EventArgs e)
{ throw new global::System.PlatformNotSupportedException(); }
	protected override object SaveViewState()
{ throw new global::System.PlatformNotSupportedException(); }
	protected override void TrackViewState()
{ throw new global::System.PlatformNotSupportedException(); }
	protected internal override void Render(HtmlTextWriter writer)
{ throw new global::System.PlatformNotSupportedException(); }
	bool IPostBackDataHandler.LoadPostData(string postDataKey, NameValueCollection postCollection)
{ throw new global::System.PlatformNotSupportedException(); }
	protected virtual bool LoadPostData(string postDataKey, NameValueCollection postCollection)
{ throw new global::System.PlatformNotSupportedException(); }
	void IPostBackDataHandler.RaisePostDataChangedEvent()
{ throw new global::System.PlatformNotSupportedException(); }
	protected virtual void RaisePostDataChangedEvent()
{ throw new global::System.PlatformNotSupportedException(); }}
