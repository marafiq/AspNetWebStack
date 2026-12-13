// 4.8's SQL cache dependency types, kept for API compatibility. They need SQL Server polling or query notifications through
// System.Data.SqlClient, which .NET 10 doesn't ship and this port doesn't take a package for, so every member that would talk
// to SQL Server throws PlatformNotSupportedException. The SqlCacheDependency(SqlCommand) constructor is left out: its parameter
// type doesn't exist here.
#nullable disable
using System.Runtime.Serialization;

namespace System.Web.Caching {
  public sealed class SqlCacheDependency : CacheDependency {
    internal const string NotSupportedMessage =
      "SQL Server cache dependencies (SqlCacheDependency, SqlCacheDependencyAdmin and the 'CommandNotification'/'database:table' output cache SqlDependency setting) are not supported on .NET: they need System.Data.SqlClient, which is not available. Use another cache dependency, or remove the item from the cache when the data changes.";

    public SqlCacheDependency(string databaseEntryName, string tableName) {
      ArgumentNullException.ThrowIfNull(databaseEntryName);
      ArgumentNullException.ThrowIfNull(tableName);
      throw new PlatformNotSupportedException(NotSupportedMessage);
    }

    protected override void DependencyDispose() { }

    public override string GetUniqueID() => null;

    public static CacheDependency CreateOutputCacheDependency(string dependency) {
      ArgumentNullException.ThrowIfNull(dependency);
      throw new PlatformNotSupportedException(NotSupportedMessage);
    }
  }

  public static class SqlCacheDependencyAdmin {
    static Exception NotSupported() => new PlatformNotSupportedException(SqlCacheDependency.NotSupportedMessage);

    public static void EnableNotifications(string connectionString) => throw NotSupported();
    public static void DisableNotifications(string connectionString) => throw NotSupported();
    public static void EnableTableForNotifications(string connectionString, string table) => throw NotSupported();
    public static void EnableTableForNotifications(string connectionString, string[] tables) => throw NotSupported();
    public static void DisableTableForNotifications(string connectionString, string table) => throw NotSupported();
    public static void DisableTableForNotifications(string connectionString, string[] tables) => throw NotSupported();
    public static string[] GetTablesEnabledForNotifications(string connectionString) => throw NotSupported();
  }

  [Serializable]
  public sealed class DatabaseNotEnabledForNotificationException : SystemException {
    public DatabaseNotEnabledForNotificationException() { }
    public DatabaseNotEnabledForNotificationException(string message) : base(message) { }
    public DatabaseNotEnabledForNotificationException(string message, Exception innerException) : base(message, innerException) { }
#pragma warning disable SYSLIB0051
    internal DatabaseNotEnabledForNotificationException(SerializationInfo info, StreamingContext context) : base(info, context) { }
#pragma warning restore SYSLIB0051
  }

  [Serializable]
  public sealed class TableNotEnabledForNotificationException : SystemException {
    public TableNotEnabledForNotificationException() { }
    public TableNotEnabledForNotificationException(string message) : base(message) { }
    public TableNotEnabledForNotificationException(string message, Exception innerException) : base(message, innerException) { }
#pragma warning disable SYSLIB0051
    internal TableNotEnabledForNotificationException(SerializationInfo info, StreamingContext context) : base(info, context) { }
#pragma warning restore SYSLIB0051
  }
}
