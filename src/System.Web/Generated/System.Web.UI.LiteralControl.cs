using System.ComponentModel;

namespace System.Web.UI;
public class LiteralControl : Control, ITextControl
{

	public virtual string Text
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		set
{ throw new global::System.PlatformNotSupportedException(); }	}

	public LiteralControl() { }
	public LiteralControl(string text) { }
	protected override ControlCollection CreateControlCollection()
{ throw new global::System.PlatformNotSupportedException(); }
	protected internal override void Render(HtmlTextWriter output)
{ throw new global::System.PlatformNotSupportedException(); }}
