using System.Collections;

namespace System.Web.UI;

public class RootBuilder : TemplateBuilder
{
	public IDictionary BuiltObjects
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}

	public RootBuilder() { }
	public RootBuilder(TemplateParser parser) { }
	protected internal virtual void OnCodeGenerationComplete()
{ throw new global::System.PlatformNotSupportedException(); }
	public override Type GetChildControlType(string tagName, IDictionary attribs)
{ throw new global::System.PlatformNotSupportedException(); }}
