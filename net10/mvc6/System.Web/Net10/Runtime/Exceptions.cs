// Compile and parse errors, as 4.8 reports them (the YSOD text is built from the same fields).
using System.CodeDom.Compiler;
using System.Collections;
using System.Linq;
using System.Runtime.Serialization;

namespace System.Web {
  public sealed class HttpCompileException : HttpException {
    public HttpCompileException() { }
    public HttpCompileException(string message) : base(message) { }
    public HttpCompileException(string message, Exception innerException) : base(message, innerException) { }
    public HttpCompileException(CompilerResults results, string sourceCode) : base(500, Describe(results)) { Results = results; SourceCode = sourceCode; }
    public CompilerResults Results { get; }
    public string SourceCode { get; }
    public override string Message => base.Message;
    [Obsolete] public override void GetObjectData(SerializationInfo info, StreamingContext context) => base.GetObjectData(info, context);
    static string Describe(CompilerResults r) => r == null ? "Compilation failed." :
      "Compilation failed:\n" + string.Join("\n", r.Errors.Cast<CompilerError>().Where(e => !e.IsWarning).Take(20).Select(e => $"{e.FileName}({e.Line},{e.Column}): {e.ErrorNumber}: {e.ErrorText}"));
  }

  public sealed class HttpParseException : HttpException {
    public HttpParseException() { }
    public HttpParseException(string message) : base(message) { }
    public HttpParseException(string message, Exception innerException) : base(message, innerException) { }
    public HttpParseException(string message, Exception innerException, string virtualPath, string sourceCode, int line) : base(500, message, innerException) {
      VirtualPath = virtualPath; Line = line; FileName = virtualPath;
      ParserErrors = new ParserErrorCollection { new ParserError(message, virtualPath, line) };
    }
    public string FileName { get; }
    public string VirtualPath { get; }
    public int Line { get; }
    public ParserErrorCollection ParserErrors { get; } = new();
    [Obsolete] public override void GetObjectData(SerializationInfo info, StreamingContext context) => base.GetObjectData(info, context);
  }

  public sealed class ParserError {
    public ParserError() { }
    public ParserError(string errorText, string virtualPath, int line) { ErrorText = errorText; VirtualPath = virtualPath; Line = line; }
    public string VirtualPath { get; set; }
    public string ErrorText { get; set; }
    public int Line { get; set; }
  }

  public sealed class ParserErrorCollection : CollectionBase {
    public ParserErrorCollection() { }
    public ParserErrorCollection(ParserError[] value) => AddRange(value);
    public ParserError this[int index] { get => (ParserError)List[index]; set => List[index] = value; }
    public int Add(ParserError value) => List.Add(value);
    public void AddRange(ParserError[] value) { foreach (var v in value) Add(v); }
    public void AddRange(ParserErrorCollection value) { foreach (ParserError v in value) Add(v); }
    public bool Contains(ParserError value) => List.Contains(value);
    public void CopyTo(ParserError[] array, int index) => List.CopyTo(array, index);
    public int IndexOf(ParserError value) => List.IndexOf(value);
    public void Insert(int index, ParserError value) => List.Insert(index, value);
    public void Remove(ParserError value) => List.Remove(value);
  }
}
