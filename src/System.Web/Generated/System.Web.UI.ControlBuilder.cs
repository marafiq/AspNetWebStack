using System.CodeDom;
using System.Collections;
using System.Text.RegularExpressions;

namespace System.Web.UI;

public class ControlBuilder
{

	public static readonly string DesignerFilter;

	public virtual Type BindingContainerType
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}

	public virtual ControlBuilder BindingContainerBuilder
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}

	public virtual string ItemType
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}

	public ICollection ComplexPropertyEntries
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}

	public ICollection TemplatePropertyEntries
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}

	public Type ControlType
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}

	public IFilterResolutionService CurrentFilterResolutionService
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}

	public virtual Type DeclareType
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}

	public IThemeResolutionService ThemeResolutionService
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}

	protected bool FChildrenAsProperties
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}

	protected bool FIsNonParserAccessor
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}

	public virtual bool HasAspCode
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}

	public string ID
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		set
{ throw new global::System.PlatformNotSupportedException(); }	}

	protected bool InDesigner
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}

	protected bool InPageTheme
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}

	public bool Localize
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}

	public Type NamingContainerType
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}

	protected internal TemplateParser Parser
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}

	public ArrayList SubBuilders
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}

	public IServiceProvider ServiceProvider
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}

	public string TagName
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}

	public string PageVirtualPath
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}

	public virtual bool AllowWhitespaceLiterals()
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual void AppendLiteralString(string s)
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual void AppendSubBuilder(ControlBuilder subBuilder)
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual object BuildObject()
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual void CloseControl()
{ throw new global::System.PlatformNotSupportedException(); }
	public static ControlBuilder CreateBuilderFromType(TemplateParser parser, ControlBuilder parentBuilder, Type type, string tagName, string id, IDictionary attribs, int line, string sourceFileName)
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual Type GetChildControlType(string tagName, IDictionary attribs)
{ throw new global::System.PlatformNotSupportedException(); }
	public ObjectPersistData GetObjectPersistData()
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual bool HasBody()
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual bool HtmlDecodeLiterals()
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual void Init(TemplateParser parser, ControlBuilder parentBuilder, Type type, string tagName, string id, IDictionary attribs)
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual bool NeedsTagInnerText()
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual void OnAppendToParentBuilder(ControlBuilder parentBuilder)
{ throw new global::System.PlatformNotSupportedException(); }
	public void SetServiceProvider(IServiceProvider serviceProvider)
{ throw new global::System.PlatformNotSupportedException(); }
	public string GetResourceKey()
{ throw new global::System.PlatformNotSupportedException(); }
	public void SetResourceKey(string resourceKey)
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual void SetTagInnerText(string text)
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual void ProcessGeneratedCode(CodeCompileUnit codeCompileUnit, CodeTypeDeclaration baseType, CodeTypeDeclaration derivedType, CodeMemberMethod buildMethod, CodeMemberMethod dataBindingMethod)
{ throw new global::System.PlatformNotSupportedException(); }
	public ControlBuilder() { }}
