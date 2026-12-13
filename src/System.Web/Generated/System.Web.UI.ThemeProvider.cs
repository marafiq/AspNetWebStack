using System.Collections;
using System.ComponentModel.Design;

namespace System.Web.UI;

public sealed class ThemeProvider
{
	public int ContentHashCode
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}

	public ICollection CssFiles
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}

	public IDesignerHost DesignerHost
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}

	public string ThemeName
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}

	public ThemeProvider(IDesignerHost host, string name, string themeDefinition, string[] cssFiles, string themePath) { }
	public ICollection GetSkinsForControl(Type type)
{ throw new global::System.PlatformNotSupportedException(); }
	public SkinBuilder GetSkinBuilder(Control control)
{ throw new global::System.PlatformNotSupportedException(); }
	public IDictionary GetSkinControlBuildersForControlType(Type type)
{ throw new global::System.PlatformNotSupportedException(); }internal ThemeProvider() { throw new global::System.PlatformNotSupportedException(); }}
