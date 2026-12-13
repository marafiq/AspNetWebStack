namespace System.Web;

public enum ApplicationShutdownReason
{
    None = 0,
    HostingEnvironment = 1,
    ChangeInGlobalAsax = 2,
    ConfigurationChange = 3,
    UnloadAppDomainCalled = 4,
    ChangeInSecurityPolicyFile = 5,
    BinDirChangeOrDirectoryRename = 6,
    BrowsersDirChangeOrDirectoryRename = 7,
    CodeDirChangeOrDirectoryRename = 8,
    ResourcesDirChangeOrDirectoryRename = 9,
    IdleTimeout = 10,
    PhysicalApplicationPathChanged = 11,
    HttpRuntimeClose = 12,
    InitializationError = 13,
    MaxRecompilationsReached = 14,
    BuildManagerChange = 15,
}
