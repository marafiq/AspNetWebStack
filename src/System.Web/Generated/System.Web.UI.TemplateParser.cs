using System.CodeDom.Compiler;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel.Design;
using System.Reflection;
using System.Text;
using System.Web.Compilation;
using System.Web.Configuration;
using System.Web.Util;

namespace System.Web.UI;

public abstract class TemplateParser : BaseParser
{

	public string Text
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		internal set
{ throw new global::System.PlatformNotSupportedException(); }	}

	protected void ProcessError(string message)
{ throw new global::System.PlatformNotSupportedException(); }
	protected void ProcessException(Exception ex)
{ throw new global::System.PlatformNotSupportedException(); }
	public static ITemplate ParseTemplate(string content, string virtualPath, bool ignoreFilter)
{ throw new global::System.PlatformNotSupportedException(); }
	protected void ParseFile(string physicalPath, string virtualPath)
{ throw new global::System.PlatformNotSupportedException(); }internal TemplateParser() { throw new global::System.PlatformNotSupportedException(); }}
