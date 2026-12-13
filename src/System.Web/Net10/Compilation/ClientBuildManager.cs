// Ported from the .NET Framework 4.8 reference source (System.Web/Compilation: ClientBuildManager.cs, ClientBuildManagerCallback.cs).
// ClientBuildManager was the design-time and aspnet_compiler entry point: it created the application in a separate AppDomain
// (BuildManagerHost) and compiled or precompiled its pages there. .NET 10 has no application domains and this runtime compiles
// views on demand only, so every member that needs that host throws PlatformNotSupportedException. Construction (argument
// handling as in 4.8), IsHostCreated (always false), Unload (false: no host), Dispose, the events and the parameter, callback,
// event-args and line-pragma types work as in 4.8.
// Dropped: the code access security attributes, multi-targeting (the TypeDescriptionProvider bridge is ignored) and the
// IIS Express version prefix handling.
#nullable disable

namespace System.Web.Compilation {
    using System;
    using System.CodeDom;
    using System.CodeDom.Compiler;
    using System.Collections;
    using System.Collections.Generic;
    using System.ComponentModel;
    using System.Web.Hosting;

    // Flags that drive the behavior of precompilation
    [Flags]
    public enum PrecompilationFlags {

        Default = 0x00000000,

        // determines whether the deployed app will be updatable
        Updatable = 0x00000001,

        // determines whether the target directory can be overwritten
        OverwriteTarget = 0x00000002,

        // determines whether the compiler will emit debug information
        ForceDebug = 0x00000004,

        // determines whether the application is built clean
        Clean = 0x00000008,

        // determines whether the /define:CodeAnalysis flag needs to be added as compilation symbol
        CodeAnalysis = 0x00000010,

        // determines whether to generate APTCA attribute.
        AllowPartiallyTrustedCallers = 0x00000020,

        // determines whether to delaySign the generate assemblies.
        DelaySign = 0x00000040,

        // determines whether to use fixed assembly names
        FixedNames = 0x00000080,

        // determines whether to skip BadImageFormatException
        IgnoreBadImageFormatException = 0x00000100,
    }

    [Serializable]
    public class ClientBuildManagerParameter {
        private string _strongNameKeyFile;
        private string _strongNameKeyContainer;
        private PrecompilationFlags _precompilationFlags = PrecompilationFlags.Default;
        private List<string> _excludedVirtualPaths;

        public List<string> ExcludedVirtualPaths {
            get {
                if (_excludedVirtualPaths == null) {
                    _excludedVirtualPaths = new List<string>();
                }
                return _excludedVirtualPaths;
            }
        }

        // Determines the behavior of the precompilation
        public PrecompilationFlags PrecompilationFlags {
            get { return _precompilationFlags; }
            set { _precompilationFlags = value; }
        }

        public string StrongNameKeyFile {
            get { return _strongNameKeyFile; }
            set { _strongNameKeyFile = value; }
        }

        public string StrongNameKeyContainer {
            get { return _strongNameKeyContainer; }
            set { _strongNameKeyContainer = value; }
        }
    }

    public sealed class ClientBuildManager : MarshalByRefObject, IDisposable {
        private readonly string _appVirtualDir;
        private readonly string _appPhysicalSourceDir;
        private readonly string _appPhysicalTargetDir;
        private readonly ClientBuildManagerParameter _parameter;

        public ClientBuildManager(string appVirtualDir, string appPhysicalSourceDir) :
            this(appVirtualDir, appPhysicalSourceDir,
            appPhysicalTargetDir: null, parameter: null) {
        }

        public ClientBuildManager(string appVirtualDir, string appPhysicalSourceDir,
            string appPhysicalTargetDir) : this(appVirtualDir, appPhysicalSourceDir,
                appPhysicalTargetDir, parameter: null) {
        }

        public ClientBuildManager(string appVirtualDir, string appPhysicalSourceDir,
            string appPhysicalTargetDir, ClientBuildManagerParameter parameter) :
            this(appVirtualDir, appPhysicalSourceDir,
                appPhysicalTargetDir, parameter, typeDescriptionProvider: null) {
        }

        public ClientBuildManager(string appVirtualDir, string appPhysicalSourceDir,
            string appPhysicalTargetDir, ClientBuildManagerParameter parameter,
            TypeDescriptionProvider typeDescriptionProvider) {

            if (parameter == null) {
                parameter = new ClientBuildManagerParameter();
            }

            // Always build clean in precompilation for deployment mode, 
            // since building incrementally raises all kind of issues (VSWhidbey 382954).
            if (!String.IsNullOrEmpty(appPhysicalTargetDir)) {
                parameter.PrecompilationFlags |= PrecompilationFlags.Clean;
            }

            if (appVirtualDir == null) {
                throw new ArgumentNullException("appVirtualDir");
            }

            // Make sure the app virtual dir starts with /
            if (appVirtualDir.Length == 0 || appVirtualDir[0] != '/')
                appVirtualDir = "/" + appVirtualDir;

            _appVirtualDir = appVirtualDir;
            _appPhysicalSourceDir = appPhysicalSourceDir;
            _appPhysicalTargetDir = appPhysicalTargetDir;
            _parameter = parameter;
        }

        private static Exception NoHost() {
            return new PlatformNotSupportedException("ClientBuildManager needs a build host in a separate application domain, which .NET 10 does not support.");
        }

        // Raised by 4.8 when the runtime appdomain started, is shutting down or was unloaded. No host is created here, so they
        // are never raised.
#pragma warning disable CS0067 // never raised
        public event BuildManagerHostUnloadEventHandler AppDomainUnloaded;

        public event EventHandler AppDomainStarted;

        public event BuildManagerHostUnloadEventHandler AppDomainShutdown;
#pragma warning restore CS0067

        // returns the codegendir used by runtime appdomain
        public string CodeGenDir {
            get { throw NoHost(); }
        }

        // Indicates whether the host is created.
        public bool IsHostCreated {
            get { return false; }
        }

        // Create an object in the runtime appdomain
        public IRegisteredObject CreateObject(Type type, bool failIfExists) {
            if (type == null) {
                throw new ArgumentNullException("type");
            }
            throw NoHost();
        }

        public string[] GetVirtualCodeDirectories() {
            throw NoHost();
        }

        public IDictionary GetBrowserDefinitions() {
            throw NoHost();
        }

        public void GetCodeDirectoryInformation(string virtualCodeDir,
            out Type codeDomProviderType, out CompilerParameters compilerParameters,
            out string generatedFilesDir) {
            throw NoHost();
        }

        public void GetCompilerParameters(string virtualPath,
            out Type codeDomProviderType, out CompilerParameters compilerParameters) {
            throw NoHost();
        }

        public string GetGeneratedSourceFile(string virtualPath) {
            throw NoHost();
        }

        public string GetGeneratedFileVirtualPath(string filePath) {
            throw NoHost();
        }

        public string[] GetAppDomainShutdownDirectories() {
            throw NoHost();
        }

        public void CompileApplicationDependencies() {
            throw NoHost();
        }

        public string GenerateCode(string virtualPath, string virtualFileString, out IDictionary linePragmasTable) {
            throw NoHost();
        }

        public CodeCompileUnit GenerateCodeCompileUnit(
            string virtualPath, out Type codeDomProviderType,
            out CompilerParameters compilerParameters, out IDictionary linePragmasTable) {
            throw NoHost();
        }

        public CodeCompileUnit GenerateCodeCompileUnit(
            string virtualPath, String virtualFileString, out Type codeDomProviderType,
            out CompilerParameters compilerParameters, out IDictionary linePragmasTable) {
            throw NoHost();
        }

        public string[] GetTopLevelAssemblyReferences(string virtualPath) {
            throw NoHost();
        }

        public Type GetCompiledType(string virtualPath) {
            throw NoHost();
        }

        public void CompileFile(string virtualPath) {
            CompileFile(virtualPath, null);
        }

        public void CompileFile(string virtualPath, ClientBuildManagerCallback callback) {
            throw NoHost();
        }

        public bool IsCodeAssembly(string assemblyName) {
            throw NoHost();
        }

        public bool Unload() {
            // 4.8 unloaded the runtime appdomain when one had been created; none is.
            return false;
        }

        public void PrecompileApplication() {
            PrecompileApplication(null);
        }

        public void PrecompileApplication(ClientBuildManagerCallback callback) {
            PrecompileApplication(callback, false);
        }

        public void PrecompileApplication(ClientBuildManagerCallback callback, bool forceCleanBuild) {
            throw NoHost();
        }

        [Obsolete("This Remoting API is not supported and throws PlatformNotSupportedException.", DiagnosticId = "SYSLIB0010")]
        public override Object InitializeLifetimeService() {
            return null; // never expire lease
        }

        //Dispose the runtime appdomain properly when CBM is disposed
        void IDisposable.Dispose() {
            Unload();
        }
    }

    public class BuildManagerHostUnloadEventArgs : EventArgs {
        ApplicationShutdownReason _reason;

        public BuildManagerHostUnloadEventArgs(ApplicationShutdownReason reason) {
            _reason = reason;
        }

        // Get the reason for the hosted appdomain shutdown
        public ApplicationShutdownReason Reason { get { return _reason; } }
    }

    public delegate void BuildManagerHostUnloadEventHandler(object sender, BuildManagerHostUnloadEventArgs e);

    // Type of the entries in the table returned by GenerateCodeCompileUnit
    [Serializable]
    public sealed class LinePragmaCodeInfo {

        public LinePragmaCodeInfo() {
        }

        public LinePragmaCodeInfo(int startLine, int startColumn, int startGeneratedColumn, int codeLength, bool isCodeNugget) {
            this._startLine = startLine;
            this._startColumn = startColumn;
            this._startGeneratedColumn = startGeneratedColumn;
            this._codeLength = codeLength;
            this._isCodeNugget = isCodeNugget;
        }

        // Starting line in ASPX file
        internal int _startLine;

        public int StartLine { get { return _startLine; } }

        // Starting column in the ASPX file
        internal int _startColumn;

        public int StartColumn { get { return _startColumn; } }

        // Starting column in the generated source file (assuming no indentations are used)
        internal int _startGeneratedColumn;

        public int StartGeneratedColumn { get { return _startGeneratedColumn; } }

        // Length of the code snippet
        internal int _codeLength;

        public int CodeLength { get { return _codeLength; } }

        // Whether the script block is a nugget.
        internal bool _isCodeNugget;

        public bool IsCodeNugget { get { return _isCodeNugget; } }
    }

    public class ClientBuildManagerCallback : MarshalByRefObject {

        public ClientBuildManagerCallback() {
        }

        public virtual void ReportCompilerError(CompilerError error) {}

        public virtual void ReportParseError(ParserError error) {}

        public virtual void ReportProgress(string message) {}

        [Obsolete("This Remoting API is not supported and throws PlatformNotSupportedException.", DiagnosticId = "SYSLIB0010")]
        public override object InitializeLifetimeService() {
            return null;
        }
    }
}
