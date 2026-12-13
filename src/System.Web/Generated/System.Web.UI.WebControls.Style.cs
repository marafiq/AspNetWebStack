using System.ComponentModel;
using System.Drawing;

namespace System.Web.UI.WebControls;
public class Style : Component, IStateManager
{
	public Color BackColor
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		set
{ throw new global::System.PlatformNotSupportedException(); }	}
	public Color BorderColor
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		set
{ throw new global::System.PlatformNotSupportedException(); }	}
	public Unit BorderWidth
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		set
{ throw new global::System.PlatformNotSupportedException(); }	}
	public BorderStyle BorderStyle
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		set
{ throw new global::System.PlatformNotSupportedException(); }	}
	public string CssClass
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		set
{ throw new global::System.PlatformNotSupportedException(); }	}
	public FontInfo Font
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}
	public Color ForeColor
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		set
{ throw new global::System.PlatformNotSupportedException(); }	}
	public Unit Height
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		set
{ throw new global::System.PlatformNotSupportedException(); }	}
	public virtual bool IsEmpty
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}

	protected bool IsTrackingViewState
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}
	public string RegisteredCssClass
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}
	protected internal StateBag ViewState
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}
	public Unit Width
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		set
{ throw new global::System.PlatformNotSupportedException(); }	}

	bool IStateManager.IsTrackingViewState
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}

	public Style() { }
	public Style(StateBag bag) { }
	public void AddAttributesToRender(HtmlTextWriter writer)
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual void AddAttributesToRender(HtmlTextWriter writer, WebControl owner)
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual void CopyFrom(Style s)
{ throw new global::System.PlatformNotSupportedException(); }
	protected virtual void FillStyleAttributes(CssStyleCollection attributes, IUrlResolutionService urlResolver)
{ throw new global::System.PlatformNotSupportedException(); }
	public CssStyleCollection GetStyleAttributes(IUrlResolutionService urlResolver)
{ throw new global::System.PlatformNotSupportedException(); }
	protected internal void LoadViewState(object state)
{ throw new global::System.PlatformNotSupportedException(); }
	protected internal virtual void TrackViewState()
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual void MergeWith(Style s)
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual void Reset()
{ throw new global::System.PlatformNotSupportedException(); }
	protected internal virtual object SaveViewState()
{ throw new global::System.PlatformNotSupportedException(); }
	protected internal virtual void SetBit(int bit)
{ throw new global::System.PlatformNotSupportedException(); }
	public void SetDirty()
{ throw new global::System.PlatformNotSupportedException(); }
	void IStateManager.LoadViewState(object state)
{ throw new global::System.PlatformNotSupportedException(); }
	void IStateManager.TrackViewState()
{ throw new global::System.PlatformNotSupportedException(); }
	object IStateManager.SaveViewState()
{ throw new global::System.PlatformNotSupportedException(); }}
