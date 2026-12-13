using System.Collections;
using System.Runtime.CompilerServices;
using System.Security.Permissions;
using System.Web.Configuration;

namespace System.Web.UI;


public abstract class PageParserFilter
{
	protected string VirtualPath
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}

	protected int Line
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}

	protected bool CalledFromParseControl
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		private set
{ throw new global::System.PlatformNotSupportedException(); }	}

	public virtual bool AllowCode
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}

	public virtual int NumberOfControlsAllowed
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}

	public virtual int TotalNumberOfDependenciesAllowed
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}

	public virtual int NumberOfDirectDependenciesAllowed
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}

	protected virtual void Initialize()
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual void ParseComplete(ControlBuilder rootBuilder)
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual CompilationMode GetCompilationMode(CompilationMode current)
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual bool AllowControl(Type controlType, ControlBuilder builder)
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual bool AllowBaseType(Type baseType)
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual bool AllowVirtualReference(string referenceVirtualPath, VirtualReferenceType referenceType)
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual bool AllowServerSideInclude(string includeVirtualPath)
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual void PreprocessDirective(string directiveName, IDictionary attributes)
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual bool ProcessCodeConstruct(CodeConstructType codeType, string code)
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual bool ProcessDataBindingAttribute(string controlId, string name, string value)
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual bool ProcessEventHookup(string controlId, string eventName, string handlerName)
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual Type GetNoCompileUserControlType()
{ throw new global::System.PlatformNotSupportedException(); }
	protected void AddControl(Type type, IDictionary attributes)
{ throw new global::System.PlatformNotSupportedException(); }
	protected void SetPageProperty(string filter, string name, string value)
{ throw new global::System.PlatformNotSupportedException(); }
	protected PageParserFilter() { }}
