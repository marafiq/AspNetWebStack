using System.Collections;
using System.ComponentModel;
using System.Web.Compilation;
using System.Web.Util;
using System.Xml;

namespace System.Web.UI;

public abstract class TemplateControl : Control, INamingContainer, IFilterResolutionService
{
	public override bool EnableTheming
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		set
{ throw new global::System.PlatformNotSupportedException(); }	}
	protected virtual bool SupportAutoEvents
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}
	public string AppRelativeVirtualPath
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		set
{ throw new global::System.PlatformNotSupportedException(); }	}
	[Obsolete("Use of this property is not recommended because it is no longer useful. http://go.microsoft.com/fwlink/?linkid=14202")]
	protected virtual int AutoHandlers
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		set
{ throw new global::System.PlatformNotSupportedException(); }	}
	public event EventHandler CommitTransaction
	{
		add
{ throw new global::System.PlatformNotSupportedException(); }		remove
{ throw new global::System.PlatformNotSupportedException(); }	}
	public event EventHandler AbortTransaction
	{
		add
{ throw new global::System.PlatformNotSupportedException(); }		remove
{ throw new global::System.PlatformNotSupportedException(); }	}
	public event EventHandler Error
	{
		add
{ throw new global::System.PlatformNotSupportedException(); }		remove
{ throw new global::System.PlatformNotSupportedException(); }	}

	protected TemplateControl() { }
	protected virtual void Construct()
{ throw new global::System.PlatformNotSupportedException(); }
	protected virtual void OnCommitTransaction(EventArgs e)
{ throw new global::System.PlatformNotSupportedException(); }
	protected virtual void OnAbortTransaction(EventArgs e)
{ throw new global::System.PlatformNotSupportedException(); }
	protected virtual void OnError(EventArgs e)
{ throw new global::System.PlatformNotSupportedException(); }	protected virtual void FrameworkInitialize()
{  }	public static object ReadStringResource(Type t)
{ throw new global::System.PlatformNotSupportedException(); }	public object ReadStringResource()
{ throw new global::System.PlatformNotSupportedException(); }
	protected LiteralControl CreateResourceBasedLiteralControl(int offset, int size, bool fAsciiOnly)
{ throw new global::System.PlatformNotSupportedException(); }	protected void SetStringResourcePointer(object stringResourcePointer, int maxResourceOffset)
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual bool TestDeviceFilter(string filterName)
{ throw new global::System.PlatformNotSupportedException(); }	protected void WriteUTF8ResourceString(HtmlTextWriter output, int offset, int size, bool fAsciiOnly)
{ throw new global::System.PlatformNotSupportedException(); }
	public Control LoadControl(string virtualPath)
{ throw new global::System.PlatformNotSupportedException(); }
	public Control LoadControl(Type t, object[] parameters)
{ throw new global::System.PlatformNotSupportedException(); }
	public ITemplate LoadTemplate(string virtualPath)
{ throw new global::System.PlatformNotSupportedException(); }
	public Control ParseControl(string content)
{ throw new global::System.PlatformNotSupportedException(); }
	public Control ParseControl(string content, bool ignoreParserFilter)
{ throw new global::System.PlatformNotSupportedException(); }
	protected internal object Eval(string expression)
{ throw new global::System.PlatformNotSupportedException(); }
	protected internal string Eval(string expression, string format)
{ throw new global::System.PlatformNotSupportedException(); }
	protected internal object XPath(string xPathExpression)
{ throw new global::System.PlatformNotSupportedException(); }
	protected internal object XPath(string xPathExpression, IXmlNamespaceResolver resolver)
{ throw new global::System.PlatformNotSupportedException(); }
	protected internal string XPath(string xPathExpression, string format)
{ throw new global::System.PlatformNotSupportedException(); }
	protected internal string XPath(string xPathExpression, string format, IXmlNamespaceResolver resolver)
{ throw new global::System.PlatformNotSupportedException(); }
	protected internal IEnumerable XPathSelect(string xPathExpression)
{ throw new global::System.PlatformNotSupportedException(); }
	protected internal IEnumerable XPathSelect(string xPathExpression, IXmlNamespaceResolver resolver)
{ throw new global::System.PlatformNotSupportedException(); }
	protected object GetLocalResourceObject(string resourceKey)
{ throw new global::System.PlatformNotSupportedException(); }
	protected object GetLocalResourceObject(string resourceKey, Type objType, string propName)
{ throw new global::System.PlatformNotSupportedException(); }
	protected object GetGlobalResourceObject(string className, string resourceKey)
{ throw new global::System.PlatformNotSupportedException(); }
	protected object GetGlobalResourceObject(string className, string resourceKey, Type objType, string propName)
{ throw new global::System.PlatformNotSupportedException(); }
	bool IFilterResolutionService.EvaluateFilter(string filterName)
{ throw new global::System.PlatformNotSupportedException(); }
	int IFilterResolutionService.CompareFilters(string filter1, string filter2)
{ throw new global::System.PlatformNotSupportedException(); }}
