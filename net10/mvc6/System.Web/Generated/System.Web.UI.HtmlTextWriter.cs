using System.IO;
using System.Text;
using System.Web.UI.WebControls;

namespace System.Web.UI;

public class HtmlTextWriter : TextWriter
{

	public const char TagLeftChar = '<';

	public const char TagRightChar = '>';

	public const string SelfClosingChars = " /";

	public const string SelfClosingTagEnd = " />";

	public const string EndTagLeftChars = "</";

	public const char DoubleQuoteChar = '"';

	public const char SingleQuoteChar = '\'';

	public const char SpaceChar = ' ';

	public const char EqualsChar = '=';

	public const char SlashChar = '/';

	public const string EqualsDoubleQuoteString = "=\"";

	public const char SemicolonChar = ';';

	public const char StyleEqualsChar = ':';

	public const string DefaultTabString = "\t";

	public override Encoding Encoding
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}

	public override string NewLine
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		set
{ throw new global::System.PlatformNotSupportedException(); }	}

	public int Indent
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		set
{ throw new global::System.PlatformNotSupportedException(); }	}

	public TextWriter InnerWriter
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		set
{ throw new global::System.PlatformNotSupportedException(); }	}

	protected HtmlTextWriterTag TagKey
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		set
{ throw new global::System.PlatformNotSupportedException(); }	}

	protected string TagName
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		set
{ throw new global::System.PlatformNotSupportedException(); }	}

	public virtual void EnterStyle(Style style, HtmlTextWriterTag tag)
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual void ExitStyle(Style style, HtmlTextWriterTag tag)
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual bool IsValidFormAttribute(string attribute)
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual void BeginRender()
{ throw new global::System.PlatformNotSupportedException(); }
	public override void Close()
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual void EndRender()
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual void EnterStyle(Style style)
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual void ExitStyle(Style style)
{ throw new global::System.PlatformNotSupportedException(); }
	public override void Flush()
{ throw new global::System.PlatformNotSupportedException(); }
	protected virtual void OutputTabs()
{ throw new global::System.PlatformNotSupportedException(); }
	public override void Write(string s)
{ throw new global::System.PlatformNotSupportedException(); }
	public override void Write(bool value)
{ throw new global::System.PlatformNotSupportedException(); }
	public override void Write(char value)
{ throw new global::System.PlatformNotSupportedException(); }
	public override void Write(char[] buffer)
{ throw new global::System.PlatformNotSupportedException(); }
	public override void Write(char[] buffer, int index, int count)
{ throw new global::System.PlatformNotSupportedException(); }
	public override void Write(double value)
{ throw new global::System.PlatformNotSupportedException(); }
	public override void Write(float value)
{ throw new global::System.PlatformNotSupportedException(); }
	public override void Write(int value)
{ throw new global::System.PlatformNotSupportedException(); }
	public override void Write(long value)
{ throw new global::System.PlatformNotSupportedException(); }
	public override void Write(object value)
{ throw new global::System.PlatformNotSupportedException(); }
	public override void Write(string format, object arg0)
{ throw new global::System.PlatformNotSupportedException(); }
	public override void Write(string format, object arg0, object arg1)
{ throw new global::System.PlatformNotSupportedException(); }
	public override void Write(string format, params object[] arg)
{ throw new global::System.PlatformNotSupportedException(); }
	public void WriteLineNoTabs(string s)
{ throw new global::System.PlatformNotSupportedException(); }
	public override void WriteLine(string s)
{ throw new global::System.PlatformNotSupportedException(); }
	public override void WriteLine()
{ throw new global::System.PlatformNotSupportedException(); }
	public override void WriteLine(bool value)
{ throw new global::System.PlatformNotSupportedException(); }
	public override void WriteLine(char value)
{ throw new global::System.PlatformNotSupportedException(); }
	public override void WriteLine(char[] buffer)
{ throw new global::System.PlatformNotSupportedException(); }
	public override void WriteLine(char[] buffer, int index, int count)
{ throw new global::System.PlatformNotSupportedException(); }
	public override void WriteLine(double value)
{ throw new global::System.PlatformNotSupportedException(); }
	public override void WriteLine(float value)
{ throw new global::System.PlatformNotSupportedException(); }
	public override void WriteLine(int value)
{ throw new global::System.PlatformNotSupportedException(); }
	public override void WriteLine(long value)
{ throw new global::System.PlatformNotSupportedException(); }
	public override void WriteLine(object value)
{ throw new global::System.PlatformNotSupportedException(); }
	public override void WriteLine(string format, object arg0)
{ throw new global::System.PlatformNotSupportedException(); }
	public override void WriteLine(string format, object arg0, object arg1)
{ throw new global::System.PlatformNotSupportedException(); }
	public override void WriteLine(string format, params object[] arg)
{ throw new global::System.PlatformNotSupportedException(); }	public override void WriteLine(uint value)
{ throw new global::System.PlatformNotSupportedException(); }
	protected static void RegisterTag(string name, HtmlTextWriterTag key)
{ throw new global::System.PlatformNotSupportedException(); }
	protected static void RegisterAttribute(string name, HtmlTextWriterAttribute key)
{ throw new global::System.PlatformNotSupportedException(); }
	protected static void RegisterStyle(string name, HtmlTextWriterStyle key)
{ throw new global::System.PlatformNotSupportedException(); }
	public HtmlTextWriter(TextWriter writer) { }
	public HtmlTextWriter(TextWriter writer, string tabString) { }
	public virtual void AddAttribute(string name, string value)
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual void AddAttribute(string name, string value, bool fEndode)
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual void AddAttribute(HtmlTextWriterAttribute key, string value)
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual void AddAttribute(HtmlTextWriterAttribute key, string value, bool fEncode)
{ throw new global::System.PlatformNotSupportedException(); }
	protected virtual void AddAttribute(string name, string value, HtmlTextWriterAttribute key)
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual void AddStyleAttribute(string name, string value)
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual void AddStyleAttribute(HtmlTextWriterStyle key, string value)
{ throw new global::System.PlatformNotSupportedException(); }
	protected virtual void AddStyleAttribute(string name, string value, HtmlTextWriterStyle key)
{ throw new global::System.PlatformNotSupportedException(); }
	protected string EncodeAttributeValue(string value, bool fEncode)
{ throw new global::System.PlatformNotSupportedException(); }
	protected virtual string EncodeAttributeValue(HtmlTextWriterAttribute attrKey, string value)
{ throw new global::System.PlatformNotSupportedException(); }
	protected string EncodeUrl(string url)
{ throw new global::System.PlatformNotSupportedException(); }
	protected HtmlTextWriterAttribute GetAttributeKey(string attrName)
{ throw new global::System.PlatformNotSupportedException(); }
	protected string GetAttributeName(HtmlTextWriterAttribute attrKey)
{ throw new global::System.PlatformNotSupportedException(); }
	protected HtmlTextWriterStyle GetStyleKey(string styleName)
{ throw new global::System.PlatformNotSupportedException(); }
	protected string GetStyleName(HtmlTextWriterStyle styleKey)
{ throw new global::System.PlatformNotSupportedException(); }
	protected virtual HtmlTextWriterTag GetTagKey(string tagName)
{ throw new global::System.PlatformNotSupportedException(); }
	protected virtual string GetTagName(HtmlTextWriterTag tagKey)
{ throw new global::System.PlatformNotSupportedException(); }
	protected bool IsAttributeDefined(HtmlTextWriterAttribute key)
{ throw new global::System.PlatformNotSupportedException(); }
	protected bool IsAttributeDefined(HtmlTextWriterAttribute key, out string value)
{ throw new global::System.PlatformNotSupportedException(); }
	protected bool IsStyleAttributeDefined(HtmlTextWriterStyle key)
{ throw new global::System.PlatformNotSupportedException(); }
	protected bool IsStyleAttributeDefined(HtmlTextWriterStyle key, out string value)
{ throw new global::System.PlatformNotSupportedException(); }
	protected virtual bool OnAttributeRender(string name, string value, HtmlTextWriterAttribute key)
{ throw new global::System.PlatformNotSupportedException(); }
	protected virtual bool OnStyleAttributeRender(string name, string value, HtmlTextWriterStyle key)
{ throw new global::System.PlatformNotSupportedException(); }
	protected virtual bool OnTagRender(string name, HtmlTextWriterTag key)
{ throw new global::System.PlatformNotSupportedException(); }
	protected string PopEndTag()
{ throw new global::System.PlatformNotSupportedException(); }
	protected void PushEndTag(string endTag)
{ throw new global::System.PlatformNotSupportedException(); }
	protected virtual void FilterAttributes()
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual void RenderBeginTag(string tagName)
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual void RenderBeginTag(HtmlTextWriterTag tagKey)
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual void RenderEndTag()
{ throw new global::System.PlatformNotSupportedException(); }
	protected virtual string RenderBeforeTag()
{ throw new global::System.PlatformNotSupportedException(); }
	protected virtual string RenderBeforeContent()
{ throw new global::System.PlatformNotSupportedException(); }
	protected virtual string RenderAfterContent()
{ throw new global::System.PlatformNotSupportedException(); }
	protected virtual string RenderAfterTag()
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual void WriteAttribute(string name, string value)
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual void WriteAttribute(string name, string value, bool fEncode)
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual void WriteBeginTag(string tagName)
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual void WriteBreak()
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual void WriteFullBeginTag(string tagName)
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual void WriteEndTag(string tagName)
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual void WriteStyleAttribute(string name, string value)
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual void WriteStyleAttribute(string name, string value, bool fEncode)
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual void WriteEncodedUrl(string url)
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual void WriteEncodedUrlParameter(string urlText)
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual void WriteEncodedText(string text)
{ throw new global::System.PlatformNotSupportedException(); }
	protected void WriteUrlEncodedString(string text, bool argument)
{ throw new global::System.PlatformNotSupportedException(); }internal HtmlTextWriter() { throw new global::System.PlatformNotSupportedException(); }}
