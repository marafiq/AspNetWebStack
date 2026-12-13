using System.Collections.Specialized;
using System.ComponentModel;

namespace System.Web.UI.WebControls;
public class RadioButton : CheckBox, IPostBackDataHandler
{
	public virtual string GroupName
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		set
{ throw new global::System.PlatformNotSupportedException(); }	}

	public RadioButton() { }
	bool IPostBackDataHandler.LoadPostData(string postDataKey, NameValueCollection postCollection)
{ throw new global::System.PlatformNotSupportedException(); }
	protected override bool LoadPostData(string postDataKey, NameValueCollection postCollection)
{ throw new global::System.PlatformNotSupportedException(); }
	void IPostBackDataHandler.RaisePostDataChangedEvent()
{ throw new global::System.PlatformNotSupportedException(); }
	protected override void RaisePostDataChangedEvent()
{ throw new global::System.PlatformNotSupportedException(); }
	protected internal override void OnPreRender(EventArgs e)
{ throw new global::System.PlatformNotSupportedException(); }}
