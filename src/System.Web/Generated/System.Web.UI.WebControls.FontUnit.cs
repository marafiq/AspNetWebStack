using System.ComponentModel;
using System.Globalization;

namespace System.Web.UI.WebControls;

[Serializable]
public struct FontUnit
{
	public static readonly FontUnit Empty;

	public static readonly FontUnit Smaller;

	public static readonly FontUnit Larger;

	public static readonly FontUnit XXSmall;

	public static readonly FontUnit XSmall;

	public static readonly FontUnit Small;

	public static readonly FontUnit Medium;

	public static readonly FontUnit Large;

	public static readonly FontUnit XLarge;

	public static readonly FontUnit XXLarge;

	public bool IsEmpty
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}

	public FontSize Type
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}

	public Unit Unit
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}

	public FontUnit(FontSize type)
{ throw new global::System.PlatformNotSupportedException(); }
	public FontUnit(Unit value)
{ throw new global::System.PlatformNotSupportedException(); }
	public FontUnit(int value)
{ throw new global::System.PlatformNotSupportedException(); }
	public FontUnit(double value)
{ throw new global::System.PlatformNotSupportedException(); }
	public FontUnit(double value, UnitType type)
{ throw new global::System.PlatformNotSupportedException(); }
	public FontUnit(string value)
{ throw new global::System.PlatformNotSupportedException(); }
	public FontUnit(string value, CultureInfo culture)
{ throw new global::System.PlatformNotSupportedException(); }
	public override int GetHashCode()
{ throw new global::System.PlatformNotSupportedException(); }
	public override bool Equals(object obj)
{ throw new global::System.PlatformNotSupportedException(); }
	public static bool operator ==(FontUnit left, FontUnit right)
{ throw new global::System.PlatformNotSupportedException(); }
	public static bool operator !=(FontUnit left, FontUnit right)
{ throw new global::System.PlatformNotSupportedException(); }
	public static FontUnit Parse(string s)
{ throw new global::System.PlatformNotSupportedException(); }
	public static FontUnit Parse(string s, CultureInfo culture)
{ throw new global::System.PlatformNotSupportedException(); }
	public static FontUnit Point(int n)
{ throw new global::System.PlatformNotSupportedException(); }
	public override string ToString()
{ throw new global::System.PlatformNotSupportedException(); }
	public string ToString(CultureInfo culture)
{ throw new global::System.PlatformNotSupportedException(); }
	public string ToString(IFormatProvider formatProvider)
{ throw new global::System.PlatformNotSupportedException(); }
	public static implicit operator FontUnit(int n)
{ throw new global::System.PlatformNotSupportedException(); }}
