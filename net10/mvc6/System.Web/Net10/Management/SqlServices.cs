// The API of 4.8's SqlServices, SqlFeatures, SessionStateType and SqlExecutionException (Management/SqlServices.cs). 4.8
// installed the aspnet_* schema by running the InstallCommon.sql/Install*.sql scripts from the .NET Framework directory
// through System.Data.SqlClient. Neither the scripts nor a SQL Server data provider are part of .NET 10, so every SqlServices
// method throws PlatformNotSupportedException; use aspnet_regsql.exe of a .NET Framework installation to create the schema.
// SqlExecutionException keeps its API except the members typed System.Data.SqlClient.SqlException (the 6-argument constructor
// and the Exception property), which cannot be declared without that assembly.
#nullable disable

namespace System.Web.Management {
    using System.Runtime.Serialization;

    [Flags]
    public enum SqlFeatures : int {
        None =                      0x00000000,
        Membership =                0x00000001,
        Profile =                   0x00000002,
        RoleManager =               0x00000004,
        Personalization =           0x00000008,
        SqlWebEventProvider=        0x00000010,

        // We need to add 0x40000000 to All in order to differentiate between All, and
        // an combination of all other flags.  Because if the user pass in All, we have
        // to remove the common tables too.
        All =               Membership|Profile|RoleManager|
                            Personalization|SqlWebEventProvider|(int)0x40000000,
    }

    public enum SessionStateType {
        Temporary,
        Persisted,
        Custom,
    }

    [Serializable()]
    public sealed class SqlExecutionException : SystemException {
        string          _server;
        string          _database;
        string          _sqlFile;
        string          _commands;

        public SqlExecutionException(String message)
            : base(message) {
        }

        public SqlExecutionException(string message, Exception innerException)
            : base(message, innerException) {
        }

        public SqlExecutionException() {
        }

        private SqlExecutionException(SerializationInfo info, StreamingContext context)
            :base(info, context) {
           _server = info.GetString("_server");
           _database = info.GetString("_database");
           _sqlFile = info.GetString("_sqlFile");
           _commands = info.GetString("_commands");
        }

        [Obsolete("This API supports obsolete formatter-based serialization. It should not be called or extended by application code.", DiagnosticId = "SYSLIB0051")]
        public override void GetObjectData(SerializationInfo info, StreamingContext context)
        {
            base.GetObjectData(info, context);
            info.AddValue("_server", _server);
            info.AddValue("_database", _database);
            info.AddValue("_sqlFile", _sqlFile);
            info.AddValue("_commands", _commands);
        }

        public string Server {
            get { return _server; }
        }

        public string Database {
            get { return _database; }
        }

        public string SqlFile {
            get { return _sqlFile; }
        }

        public string Commands {
            get { return _commands; }
        }
    }

    public static class SqlServices {
        internal const string NotSupportedMessage =
            "SqlServices is not supported on .NET: installing the ASP.NET SQL Server schema needs the .NET Framework's InstallCommon.sql/Install*.sql scripts and a SQL Server data provider, which System.Web on .NET 10 does not include. Run aspnet_regsql.exe from a .NET Framework installation instead.";

        static Exception NotSupported() {
            return new PlatformNotSupportedException(NotSupportedMessage);
        }

        public static void Install(string server, string user, string password, string database, SqlFeatures features) {
            throw NotSupported();
        }

        public static void Install(string server, string database, SqlFeatures features) {
            throw NotSupported();
        }

        public static void Install(string database, SqlFeatures features, string connectionString) {
            throw NotSupported();
        }

        public static void Uninstall(string server, string user, string password, string database, SqlFeatures features) {
            throw NotSupported();
        }

        public static void Uninstall(string server, string database, SqlFeatures features) {
            throw NotSupported();
        }

        public static void Uninstall(string database, SqlFeatures features, string connectionString) {
            throw NotSupported();
        }

        public static void InstallSessionState(string server, string user, string password, string customDatabase, SessionStateType type) {
            throw NotSupported();
        }

        public static void InstallSessionState(string server, string customDatabase, SessionStateType type) {
            throw NotSupported();
        }

        public static void InstallSessionState(string customDatabase, SessionStateType type, string connectionString) {
            throw NotSupported();
        }

        public static void UninstallSessionState(string server, string user, string password, string customDatabase, SessionStateType type) {
            throw NotSupported();
        }

        public static void UninstallSessionState(string server, string customDatabase, SessionStateType type) {
            throw NotSupported();
        }

        public static void UninstallSessionState(string customDatabase, SessionStateType type, string connectionString) {
            throw NotSupported();
        }

        public static string GenerateApplicationServicesScripts(bool install, SqlFeatures features, string database) {
            throw NotSupported();
        }

        public static string GenerateSessionStateScripts(bool install, SessionStateType type, string customDatabase) {
            throw NotSupported();
        }
    }
}
