using System.Collections;
using System.Collections.Specialized;
using System.Web.UI.WebControls;

namespace System.Web.UI.Adapters;

public abstract class PageAdapter : ControlAdapter
{
	public virtual StringCollection CacheVaryByHeaders
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}

	public virtual StringCollection CacheVaryByParams
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}

	protected string ClientState
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}

	public virtual NameValueCollection DeterminePostBackMode()
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual NameValueCollection DeterminePostBackModeUnvalidated()
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual ICollection GetRadioButtonsByGroup(string groupName)
{ throw new global::System.PlatformNotSupportedException(); }
	protected internal virtual string GetPostBackFormReference(string formId)
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual PageStatePersister GetStatePersister()
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual void RegisterRadioButton(RadioButton radioButton)
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual void RenderBeginHyperlink(HtmlTextWriter writer, string targetUrl, bool encodeUrl, string softkeyLabel)
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual void RenderBeginHyperlink(HtmlTextWriter writer, string targetUrl, bool encodeUrl, string softkeyLabel, string accessKey)
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual void RenderEndHyperlink(HtmlTextWriter writer)
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual void RenderPostBackEvent(HtmlTextWriter writer, string target, string argument, string softkeyLabel, string text)
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual void RenderPostBackEvent(HtmlTextWriter writer, string target, string argument, string softkeyLabel, string text, string postUrl, string accessKey)
{ throw new global::System.PlatformNotSupportedException(); }
	protected void RenderPostBackEvent(HtmlTextWriter writer, string target, string argument, string softkeyLabel, string text, string postUrl, string accessKey, bool encode)
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual string TransformText(string text)
{ throw new global::System.PlatformNotSupportedException(); }
	protected PageAdapter() { }}
