// 4.8's System.Web.Compilation expression builders (Compilation/ExpressionBuilder.cs, ExpressionBuilderContext.cs,
// ExpressionPrefixAttribute.cs, ExpressionEditorAttribute.cs, AppSettingsExpressionBuilder.cs, ConnectionStringsExpressionBuilder.cs,
// RouteUrlExpressionBuilder.cs, RouteValueExpressionBuilder.cs). The static helpers work as in 4.8; GetCodeExpression builds the same
// CodeDom as 4.8, but nothing on this runtime compiles Web Forms pages, so it is only reached by code that calls it directly.
// ExpressionBuilder.GetExpressionBuilder / BuildExpression (the page parser's entry points) are left out with the Web Forms parser.
// AppSettings and connection strings come from WebConfigurationManager (web.config of the current request's folder and its parents),
// which is what ConfigurationManager returned inside a 4.8 web application.
// Control.GetRouteUrl and Page.RouteData are Web Forms stubs here, so RouteUrlExpressionBuilder.GetRouteUrl and
// RouteValueExpressionBuilder.GetRouteValue do what those members did in 4.8, against HttpContext.Current's RequestContext.
#nullable disable
using System.CodeDom;
using System.ComponentModel;
using System.Configuration;
using System.Globalization;
using System.Web.Configuration;
using System.Web.Routing;
using System.Web.UI;

namespace System.Web.Compilation {
  public abstract class ExpressionBuilder {
    protected ExpressionBuilder() { }

    public virtual bool SupportsEvaluate => false;

    public virtual object ParseExpression(string expression, Type propertyType, ExpressionBuilderContext context) => null;

    public abstract CodeExpression GetCodeExpression(BoundPropertyEntry entry, object parsedData, ExpressionBuilderContext context);

    public virtual object EvaluateExpression(object target, BoundPropertyEntry entry, object parsedData, ExpressionBuilderContext context) => null;
  }

  public sealed class ExpressionBuilderContext {
    readonly TemplateControl _templateControl;
    readonly string _virtualPath;

    public ExpressionBuilderContext(string virtualPath) {
      // 4.8: VirtualPath.Create validates the path; an empty path is an error there too.
      if (string.IsNullOrEmpty(virtualPath)) throw new ArgumentNullException(nameof(virtualPath));
      _virtualPath = virtualPath;
    }

    public ExpressionBuilderContext(TemplateControl templateControl) {
      _templateControl = templateControl;
    }

    public TemplateControl TemplateControl => _templateControl;

    public string VirtualPath {
      get {
        if (_virtualPath == null && _templateControl != null) return _templateControl.AppRelativeVirtualPath;
        return _virtualPath;
      }
    }

    // 4.8: the VirtualPath object; null in the designer, where resources are not checked.
    internal string VirtualPathObject => VirtualPath;
  }

  [AttributeUsage(AttributeTargets.Class, AllowMultiple = false)]
  public sealed class ExpressionPrefixAttribute : Attribute {
    readonly string _expressionPrefix;

    public ExpressionPrefixAttribute(string expressionPrefix) {
      if (string.IsNullOrEmpty(expressionPrefix)) throw new ArgumentNullException(nameof(expressionPrefix));
      _expressionPrefix = expressionPrefix;
    }

    public string ExpressionPrefix => _expressionPrefix;
  }

  [AttributeUsage(AttributeTargets.Class, AllowMultiple = false)]
  public sealed class ExpressionEditorAttribute : Attribute {
    readonly string _editorTypeName;

    public ExpressionEditorAttribute(Type type) : this(type?.AssemblyQualifiedName) { }

    public ExpressionEditorAttribute(string typeName) {
      if (string.IsNullOrEmpty(typeName)) throw new ArgumentNullException(nameof(typeName));
      _editorTypeName = typeName;
    }

    public string EditorTypeName => _editorTypeName;

    public override bool Equals(object obj) {
      if (obj == this) return true;
      return obj is ExpressionEditorAttribute other && other.EditorTypeName == EditorTypeName;
    }

    public override int GetHashCode() => EditorTypeName.GetHashCode();
  }

  [ExpressionPrefix("AppSettings")]
  [ExpressionEditor("System.Web.UI.Design.AppSettingsExpressionEditor, " + CompilationSR.SystemDesign)]
  public class AppSettingsExpressionBuilder : ExpressionBuilder {
    public override bool SupportsEvaluate => true;

    public override CodeExpression GetCodeExpression(BoundPropertyEntry entry, object parsedData, ExpressionBuilderContext context) {
      if (entry.DeclaringType == null || entry.PropertyInfo == null) {
        return new CodeMethodInvokeExpression(new CodeTypeReferenceExpression(GetType()), "GetAppSetting",
          new CodePrimitiveExpression(entry.Expression.Trim()));
      }
      return new CodeMethodInvokeExpression(new CodeTypeReferenceExpression(GetType()), "GetAppSetting",
        new CodePrimitiveExpression(entry.Expression.Trim()),
        new CodeTypeOfExpression(entry.DeclaringType),
        new CodePrimitiveExpression(entry.PropertyInfo.Name));
    }

    public override object EvaluateExpression(object target, BoundPropertyEntry entry, object parsedData, ExpressionBuilderContext context) =>
      GetAppSetting(entry.Expression, target.GetType(), entry.PropertyInfo.Name);

    public static object GetAppSetting(string key) {
      string value = WebConfigurationManager.AppSettings[key];
      if (value == null) throw new InvalidOperationException(CompilationSR.Format(CompilationSR.AppSetting_not_found, key));
      return value;
    }

    public static object GetAppSetting(string key, Type targetType, string propertyName) {
      string value = WebConfigurationManager.AppSettings[key];

      if (targetType != null) {
        PropertyDescriptor propDesc = TypeDescriptor.GetProperties(targetType)[propertyName];
        if (propDesc != null && propDesc.PropertyType != typeof(string)) {
          TypeConverter converter = propDesc.Converter;
          if (converter.CanConvertFrom(typeof(string))) return converter.ConvertFrom(value);
          throw new InvalidOperationException(CompilationSR.Format(CompilationSR.AppSetting_not_convertible, value, propDesc.PropertyType.Name, propDesc.Name));
        }
      }

      if (value == null) throw new InvalidOperationException(CompilationSR.Format(CompilationSR.AppSetting_not_found, key));
      return value;
    }
  }

  [ExpressionPrefix("ConnectionStrings")]
  [ExpressionEditor("System.Web.UI.Design.ConnectionStringsExpressionEditor, " + CompilationSR.SystemDesign)]
  public class ConnectionStringsExpressionBuilder : ExpressionBuilder {
    public override bool SupportsEvaluate => true;

    public override object ParseExpression(string expression, Type propertyType, ExpressionBuilderContext context) {
      const string connectionStringSuffix = ".connectionstring";
      const string providerNameSuffix = ".providername";
      string name = string.Empty;
      bool connectionString = true;
      if (expression != null) {
        if (expression.EndsWith(connectionStringSuffix, StringComparison.OrdinalIgnoreCase)) {
          name = expression.Substring(0, expression.Length - connectionStringSuffix.Length);
        }
        else if (expression.EndsWith(providerNameSuffix, StringComparison.OrdinalIgnoreCase)) {
          connectionString = false;
          name = expression.Substring(0, expression.Length - providerNameSuffix.Length);
        }
        else {
          name = expression;
        }
      }
      return new Pair(name, connectionString);
    }

    public override CodeExpression GetCodeExpression(BoundPropertyEntry entry, object parsedData, ExpressionBuilderContext context) {
      Pair p = (Pair)parsedData;
      string name = (string)p.First;
      bool connectionString = (bool)p.Second;
      return new CodeMethodInvokeExpression(new CodeTypeReferenceExpression(GetType()),
        connectionString ? "GetConnectionString" : "GetConnectionStringProviderName", new CodePrimitiveExpression(name));
    }

    public override object EvaluateExpression(object target, BoundPropertyEntry entry, object parsedData, ExpressionBuilderContext context) {
      Pair p = (Pair)parsedData;
      string name = (string)p.First;
      return (bool)p.Second ? GetConnectionString(name) : GetConnectionStringProviderName(name);
    }

    public static string GetConnectionStringProviderName(string connectionStringName) {
      ConnectionStringSettings setting = WebConfigurationManager.ConnectionStrings[connectionStringName];
      if (setting == null) throw new InvalidOperationException(CompilationSR.Format(CompilationSR.Connection_string_not_found, connectionStringName));
      return setting.ProviderName;
    }

    public static string GetConnectionString(string connectionStringName) {
      ConnectionStringSettings setting = WebConfigurationManager.ConnectionStrings[connectionStringName];
      if (setting == null) throw new InvalidOperationException(CompilationSR.Format(CompilationSR.Connection_string_not_found, connectionStringName));
      return setting.ConnectionString;
    }
  }

  [ExpressionPrefix("Routes")]
  [ExpressionEditor("System.Web.UI.Design.RouteUrlExpressionEditor, " + CompilationSR.SystemDesign)]
  public class RouteUrlExpressionBuilder : ExpressionBuilder {
    public override bool SupportsEvaluate => true;

    public override CodeExpression GetCodeExpression(BoundPropertyEntry entry, object parsedData, ExpressionBuilderContext context) =>
      new CodeMethodInvokeExpression(new CodeTypeReferenceExpression(GetType()), "GetRouteUrl",
        new CodeThisReferenceExpression(), new CodePrimitiveExpression(entry.Expression.Trim()));

    public override object EvaluateExpression(object target, BoundPropertyEntry entry, object parsedData, ExpressionBuilderContext context) =>
      GetRouteUrl(context.TemplateControl, entry.Expression.Trim());

    public static bool TryParseRouteExpression(string expression, RouteValueDictionary routeValues, out string routeName) {
      routeName = null;
      if (string.IsNullOrEmpty(expression)) return false;

      foreach (string piece in expression.Split(',')) {
        string[] subs = piece.Split('=');
        if (subs.Length != 2) return false;

        string key = subs[0].Trim();
        string value = subs[1].Trim();
        if (string.IsNullOrEmpty(key)) return false;

        if (key.Equals("RouteName", StringComparison.OrdinalIgnoreCase)) routeName = value;
        else routeValues[key] = value;
      }
      return true;
    }

    public static string GetRouteUrl(Control control, string expression) {
      if (control == null) throw new ArgumentNullException(nameof(control));

      RouteValueDictionary routeParams = new RouteValueDictionary();
      if (!TryParseRouteExpression(expression, routeParams, out string routeName))
        throw new InvalidOperationException(CompilationSR.RouteUrlExpression_InvalidExpression);

      // 4.8's Control.GetRouteUrl(routeName, routeParameters).
      HttpContext context = HttpContext.Current;
      if (context == null) return null;
      VirtualPathData data = RouteTable.Routes.GetVirtualPath(context.Request.RequestContext, routeName, routeParams);
      return data?.VirtualPath;
    }
  }

  [ExpressionPrefix("Routes")]
  [ExpressionEditor("System.Web.UI.Design.RouteValueExpressionEditor, " + CompilationSR.SystemDesign)]
  public class RouteValueExpressionBuilder : ExpressionBuilder {
    public override bool SupportsEvaluate => true;

    public override CodeExpression GetCodeExpression(BoundPropertyEntry entry, object parsedData, ExpressionBuilderContext context) =>
      new CodeMethodInvokeExpression(new CodeTypeReferenceExpression(GetType()), "GetRouteValue",
        new CodePropertyReferenceExpression(new CodeThisReferenceExpression(), "Page"),
        new CodePrimitiveExpression(entry.Expression.Trim()),
        new CodeTypeOfExpression(new CodeTypeReference(entry.ControlType)),
        new CodePrimitiveExpression(entry.Name));

    public override object EvaluateExpression(object target, BoundPropertyEntry entry, object parsedData, ExpressionBuilderContext context) {
      if (target is not Control) return null;
      return GetRouteValue(context.TemplateControl.Page, entry.Expression.Trim(), entry.ControlType, entry.Name);
    }

    internal static object ConvertRouteValue(object value, Type controlType, string propertyName) {
      if (controlType != null && !string.IsNullOrEmpty(propertyName)) {
        PropertyDescriptor propDesc = TypeDescriptor.GetProperties(controlType)[propertyName];
        if (propDesc != null && propDesc.PropertyType != typeof(string)) {
          TypeConverter converter = propDesc.Converter;
          if (converter.CanConvertFrom(typeof(string))) return converter.ConvertFrom(value);
        }
      }
      return value;
    }

    public static object GetRouteValue(Page page, string key, Type controlType, string propertyName) {
      // 4.8's Page.RouteData is Context.Request.RequestContext.RouteData.
      RouteData routeData = page == null ? null : HttpContext.Current?.Request.RequestContext?.RouteData;
      if (page == null || string.IsNullOrEmpty(key) || routeData == null) return null;
      return ConvertRouteValue(routeData.Values[key], controlType, propertyName);
    }
  }

  // Messages from the .NET Framework System.Web resources (reference source System.Web.txt) used by the compilation types.
  internal static class CompilationSR {
    internal static string Format(string format, params object[] args) => string.Format(CultureInfo.CurrentCulture, format, args);

    internal const string SystemDesign = "System.Design, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b03f5f7f11d50a3a";
    internal const string AppSetting_not_found = "The application setting '{0}' was not found in the applications configuration.";
    internal const string AppSetting_not_convertible = "Could not convert the AppSetting '{0}' to the type '{1}' on property '{2}'.";
    internal const string Connection_string_not_found = "The connection name '{0}' was not found in the applications configuration or the connection string is empty.";
    internal const string RouteUrlExpression_InvalidExpression = "Invalid expression, RouteUrlExpressionBuilder expects a string with format: RouteName=route,Key1=Value1,Key2=Value2.";
    internal const string Invalid_res_expr = "'{0}' is not a valid expression string. It needs to use the following syntax: [className,] resourceKey.";
    internal const string Res_not_found = "The resource object with key '{0}' was not found.";
    internal const string ResourceExpresionBuilder_PageResourceNotFound = "The resource class for this page was not found.  Please check if the resource file exists and try again.";
    internal const string Type_doesnt_inherit_from_type = "Type '{0}' does not inherit from '{1}'.";
  }
}
