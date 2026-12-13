// From the .NET Framework reference source: the pieces DataBinder needs.
namespace System.Web.UI {
    using System;

    // System.Web.UI.IDataItemContainer (4.8 public interface).
    public interface IDataItemContainer : INamingContainer {
        object DataItem { get; }
        int DataItemIndex { get; }
        int DisplayIndex { get; }
    }

    // System.Web.UI.WebControls.DataBoundControlHelper.IsBindableType (BindableTypeAttribute is a Web Forms
    // data-control attribute, so only its default answer, enums are bindable, applies here).
    internal static class DataBoundControlHelper {
        internal static bool IsBindableType(Type type, bool enableEnums) {
            if (type == null) {
                return false;
            }
            Type underlyingType = Nullable.GetUnderlyingType(type);
            if (underlyingType != null) {
                type = underlyingType;
            }
            return type.IsPrimitive || type == typeof(string) || type == typeof(DateTime) || type == typeof(Decimal)
                || type == typeof(Guid) || type == typeof(DateTimeOffset) || type == typeof(TimeSpan)
                || (enableEnums && type.IsEnum);
        }
    }
}
