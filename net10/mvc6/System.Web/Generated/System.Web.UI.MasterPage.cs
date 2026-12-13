using System.Collections;
using System.ComponentModel;
using System.ComponentModel.Design;

namespace System.Web.UI;
public class MasterPage : UserControl
{
	protected internal IDictionary ContentTemplates
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}
	protected internal IList ContentPlaceHolders
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}
	public MasterPage Master
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}
	public string MasterPageFile
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		set
{ throw new global::System.PlatformNotSupportedException(); }	}

	public MasterPage() { }	protected internal void AddContentTemplate(string templateName, ITemplate template)
{ throw new global::System.PlatformNotSupportedException(); }
	public void InstantiateInContentPlaceHolder(Control contentPlaceHolder, ITemplate template)
{ throw new global::System.PlatformNotSupportedException(); }}
