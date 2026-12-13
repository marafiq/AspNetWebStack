using System.ComponentModel;
using System.Globalization;

namespace System.Web.UI.WebControls;

[Serializable]
public struct Unit
{
	public static readonly Unit Empty;

	public bool IsEmpty
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}

	public UnitType Type
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}

	public double Value
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}

	public Unit(int value)
{ throw new global::System.PlatformNotSupportedException(); }
	public Unit(double value)
{ throw new global::System.PlatformNotSupportedException(); }
	public Unit(double value, UnitType type)
{ throw new global::System.PlatformNotSupportedException(); }
	public Unit(string value)
{ throw new global::System.PlatformNotSupportedException(); }
	public Unit(string value, CultureInfo culture)
{ throw new global::System.PlatformNotSupportedException(); }
	public override int GetHashCode()
{ throw new global::System.PlatformNotSupportedException(); }
	public override bool Equals(object obj)
{ throw new global::System.PlatformNotSupportedException(); }
	public static bool operator ==(Unit left, Unit right)
{ throw new global::System.PlatformNotSupportedException(); }
	public static bool operator !=(Unit left, Unit right)
{ throw new global::System.PlatformNotSupportedException(); }
	public static Unit Parse(string s)
{ throw new global::System.PlatformNotSupportedException(); }
	public static Unit Parse(string s, CultureInfo culture)
{ throw new global::System.PlatformNotSupportedException(); }
	public static Unit Percentage(double n)
{ throw new global::System.PlatformNotSupportedException(); }
	public static Unit Pixel(int n)
{ throw new global::System.PlatformNotSupportedException(); }
	public static Unit Point(int n)
{ throw new global::System.PlatformNotSupportedException(); }
	public override string ToString()
{ throw new global::System.PlatformNotSupportedException(); }
	public string ToString(CultureInfo culture)
{ throw new global::System.PlatformNotSupportedException(); }
	public string ToString(IFormatProvider formatProvider)
{ throw new global::System.PlatformNotSupportedException(); }
	public static implicit operator Unit(int n)
{ throw new global::System.PlatformNotSupportedException(); }}
