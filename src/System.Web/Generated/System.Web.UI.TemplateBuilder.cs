using System.Collections;
using System.ComponentModel.Design;

namespace System.Web.UI;

public class TemplateBuilder : ControlBuilder, ITemplate
{

	public virtual string Text
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		set
{ throw new global::System.PlatformNotSupportedException(); }	}

	public TemplateBuilder() { }
	public override void Init(TemplateParser parser, ControlBuilder parentBuilder, Type type, string tagName, string ID, IDictionary attribs)
{ throw new global::System.PlatformNotSupportedException(); }
	public override void CloseControl()
{ throw new global::System.PlatformNotSupportedException(); }
	public override object BuildObject()
{ throw new global::System.PlatformNotSupportedException(); }
	public override bool NeedsTagInnerText()
{ throw new global::System.PlatformNotSupportedException(); }
	public override void SetTagInnerText(string text)
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual void InstantiateIn(Control container)
{ throw new global::System.PlatformNotSupportedException(); }}
