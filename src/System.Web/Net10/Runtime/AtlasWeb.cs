// Messages from System.Web.Extensions' AtlasWeb.resx (reference source), used by JavaScriptSerializer.
namespace System.Web.Resources {
  internal static class AtlasWeb {
    internal const string JSON_ArrayTypeNotSupported = "Type '{0}' is not supported for deserialization of an array.";
    internal const string JSON_BadEscape = "Unrecognized escape sequence.";
    internal const string JSON_CannotConvertObjectToType = "Cannot convert object of type '{0}' to type '{1}'";
    internal const string JSON_CannotCreateListType = "Cannot create instance of {0}.";
    internal const string JSON_CannotSerializeMemberGeneric = "Cannot serialize member '{0}' on type '{1}'.";
    internal const string JSON_CircularReference = "A circular reference was detected while serializing an object of type '{0}'.";
    internal const string JSON_DepthLimitExceeded = "RecursionLimit exceeded.";
    internal const string JSON_DeserializerTypeMismatch = "Cannot deserialize object graph into type of '{0}'.";
    internal const string JSON_DictionaryTypeNotSupported = "Type '{0}' is not supported for serialization/deserialization of a dictionary, keys must be strings or objects.";
    internal const string JSON_ExpectedOpenBrace = "Invalid object passed in, '{' expected.";
    internal const string JSON_IllegalPrimitive = "Invalid JSON primitive: {0}.";
    internal const string JSON_InvalidArrayEnd = "Invalid array passed in, ']' expected.";
    internal const string JSON_InvalidArrayExpectComma = "Invalid array passed in, ',' expected.";
    internal const string JSON_InvalidArrayExtraComma = "Invalid array passed in, extra trailing ','.";
    internal const string JSON_InvalidArrayStart = "Invalid array passed in, '[' expected.";
    internal const string JSON_InvalidEnumType = "Enums based on System.Int64 or System.UInt64 are not JSON-serializable because JavaScript does not support the necessary precision.";
    internal const string JSON_InvalidMaxJsonLength = "Value must be a positive integer.";
    internal const string JSON_InvalidMemberName = "Invalid object passed in, member name expected.";
    internal const string JSON_InvalidObject = "Invalid object passed in, ':' or '}' expected.";
    internal const string JSON_InvalidRecursionLimit = "RecursionLimit must be a positive integer.";
    internal const string JSON_MaxJsonLengthExceeded = "Error during serialization or deserialization using the JSON JavaScriptSerializer. The length of the string exceeds the value set on the maxJsonLength property.";
    internal const string JSON_NoConstructor = "No parameterless constructor defined for type of '{0}'.";
    internal const string JSON_StringNotQuoted = "Invalid string passed in, '\\\"' expected.";
    internal const string JSON_UnterminatedString = "Unterminated string passed in.";
    internal const string JSON_ValueTypeCannotBeNull = "Cannot convert null to a value type.";
  }
}
namespace System.Web.Util {
  internal static partial class AppSettings { internal static int MaxJsonDeserializerMembers => int.TryParse(System.Web.Configuration.WebConfigurationManager.AppSettings?["aspnet:MaxJsonDeserializerMembers"], out var v) ? v : 1000; }
  internal static class Debug { [System.Diagnostics.Conditional("DEBUG")] internal static void Assert(bool c) { } [System.Diagnostics.Conditional("DEBUG")] internal static void Assert(bool c, string m) { } }
  // 4.8 replaces lone surrogates only when aspnet:AllowRelaxedUnicodeDecoding is off; .NET strings keep them, so pass through.
  internal static class Utf16StringValidator { internal static string ValidateString(string input) => input; }
}
namespace System.Web.Script.Serialization {
  internal static class SecurityUtils {
    internal static object FieldInfoGetValue(System.Reflection.FieldInfo field, object target) => field.GetValue(target);
    internal static object MethodInfoInvoke(System.Reflection.MethodInfo method, object target, object[] args) => method.Invoke(target, args);
  }
}
