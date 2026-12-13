using System.Collections;
using System.Security.Permissions;

namespace System.Web.UI;

public sealed class PageParser : TemplateControlParser
{

	public static Type DefaultPageBaseType
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		set
{ throw new global::System.PlatformNotSupportedException(); }	}

	public static Type DefaultUserControlBaseType
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		set
{ throw new global::System.PlatformNotSupportedException(); }	}

	public static Type DefaultApplicationBaseType
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		set
{ throw new global::System.PlatformNotSupportedException(); }	}

	public static Type DefaultPageParserFilterType
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		set
{ throw new global::System.PlatformNotSupportedException(); }	}

	public static bool EnableLongStringsAsResources { get; set; }

	public PageParser() { }
	public static IHttpHandler GetCompiledPageInstance(string virtualPath, string inputFile, HttpContext context)
{ throw new global::System.PlatformNotSupportedException(); }}
