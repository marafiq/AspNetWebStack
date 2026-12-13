//------------------------------------------------------------------------------
// <copyright file="CompilationSection.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation.  All rights reserved.
// </copyright>
//------------------------------------------------------------------------------

namespace System.Web.Configuration {
    using System;
    using System.Xml;
    using System.Configuration;
    using System.Collections.Concurrent;
    using System.Collections.Specialized;
    using System.Collections;
    using System.Globalization;
    using System.IO;
    using System.Text;
    using System.Web.Compilation;
    using System.Reflection;
    using System.Web.Hosting;
    using System.Web.UI;
    using System.CodeDom.Compiler;
    using System.Web.Util;
    using System.Threading;
    using System.ComponentModel;
    using System.Security.Permissions;

    /*
        <!-- compilation Attributes:
          tempDirectory="directory"
          debug="[true|false]"      // Default: false
          strict="[true|false]"     // Default: false
          explicit="[true|false]"   // Default: true   !!! This follow how it was defined in Machine.config
          batch="[true|false]"      // Default: true
          batchTimeout="timeout in seconds"     // Default: 15 seconds
          maxBatchSize="max number of pages per batched compilation"    // Default: 1000 classes
          maxBatchGeneratedFileSize="max combined size (in KB) of the generated source files per batched compilation"   // Default: 3000KB
          numRecompilesBeforeAppRestart="max number of recompilations before appdomain is cycled"    // Default: 15 recomplations
          defaultLanguage="name of a language as specified in a <compiler/> tag below"      // Default: VB
          urlLinePragmas="[true|false]"     // Default: false, meaning pragmas use physical paths
          targetFramework="target framework moniker" eg ".NET Framework,Version=v4.0" // Default: null
          controlBuilderInterceptorType="type name of ControlBuilderInterceptor implementation"  //Default: ""
          disableObsoleteWarnings="[true|false]" // Default: true
          maxConcurrentCompilations="max number of concurrent assemblyBuilder compilations" // Default: 1
        -->
        <compilation debug="false" explicit="true" defaultLanguage="vb">

            <!-- codeSubDirectories example:
            Note that this section is only valid in web.config in the application root.
            <codeSubDirectories>
                <add directoryName="CodeSubDir1" />
                <add directoryName="CodeSubDir2" />
            </codeSubDirectories>
            -->

            <buildProviders>
                <add extension=".aspx" type="System.Web.Compilation.PageBuildProvider" />
                <add extension=".ascx" type="System.Web.Compilation.UserControlBuildProvider" />
                <add extension=".master" type="System.Web.Compilation.MasterPageBuildProvider" />
                <add extension=".asix" type="System.Web.Compilation.ImageGeneratorBuildProvider" />
                <add extension=".asmx" type="System.Web.Compilation.WebServiceBuildProvider" />
                <add extension=".soap" type="System.Web.Compilation.WebServiceBuildProvider" />
                <add extension=".resx" type="System.Web.Compilation.ResXBuildProvider" />
                <add extension=".resources" type="System.Web.Compilation.ResourcesBuildProvider" />
                <add extension=".wsdl" type="System.Web.Compilation.WsdlBuildProvider" />
                <add extension=".xsd" type="System.Web.Compilation.XsdBuildProvider" />
            </buildProviders>

            <!-- folderLevelBuildProviders example:
            <folderLevelBuildProviders>
                <add type="MyBuildProvider, MyAssembly,Version=1.0.0.0,PublicKeyToken=TOKEN" />
            </folderLevelBuildProviders>
            -->

            <assemblies>
                <add assembly="mscorlib" />
                <add assembly="System, Version=%ASSEMBLY_VERSION%, Culture=neutral, PublicKeyToken=%ECMA_PUBLICKEY%" />
                <add assembly="System.Configuration, Version=%ASSEMBLY_VERSION%, Culture=neutral, PublicKeyToken=%MICROSOFT_PUBLICKEY%" />
                <add assembly="System.Web, Version=%ASSEMBLY_VERSION%, Culture=neutral, PublicKeyToken=%MICROSOFT_PUBLICKEY%" />
                <add assembly="System.Data, Version=%ASSEMBLY_VERSION%, Culture=neutral, PublicKeyToken=%ECMA_PUBLICKEY%" />
                <add assembly="System.Web.Services, Version=%ASSEMBLY_VERSION%, Culture=neutral, PublicKeyToken=%MICROSOFT_PUBLICKEY%" />
                <add assembly="System.Xml, Version=%ASSEMBLY_VERSION%, Culture=neutral, PublicKeyToken=%ECMA_PUBLICKEY%" />
                <add assembly="System.Drawing, Version=%ASSEMBLY_VERSION%, Culture=neutral, PublicKeyToken=%MICROSOFT_PUBLICKEY%" />
                <add assembly="System.EnterpriseServices, Version=%ASSEMBLY_VERSION%, Culture=neutral, PublicKeyToken=%MICROSOFT_PUBLICKEY%" />
                <add assembly="System.Web.Mobile, Version=%ASSEMBLY_VERSION%, Culture=neutral, PublicKeyToken=%MICROSOFT_PUBLICKEY%" />
                <add assembly="*" />
            </assemblies>

            <expressionBuilders>
                <add expressionPrefix="Resources" type="System.Web.Compilation.ResourceExpressionBuilder" />
                <add expressionPrefix="ConnectionStrings" type="System.Web.Compilation.ConnectionStringsExpressionBuilder" />
                <add expressionPrefix="AppSettings" type="System.Web.Compilation.AppSettingsExpressionBuilder" />
            </expressionBuilders>

        </compilation>
*/

    public sealed class CompilationSection : ConfigurationSection {
        private const string tempDirectoryAttributeName = "tempDirectory";
        private const string assemblyPostProcessorTypeAttributeName = "assemblyPostProcessorType";
        private const string controlBuilderInterceptorTypeAttributeName = "controlBuilderInterceptorType";

        private static ConfigurationPropertyCollection _properties;
        private static readonly ConfigurationProperty _propTempDirectory =
            new ConfigurationProperty(tempDirectoryAttributeName, typeof(string), 
                                        String.Empty, ConfigurationPropertyOptions.None);
        private static readonly ConfigurationProperty _propDebug =
            new ConfigurationProperty("debug", typeof(bool), false, ConfigurationPropertyOptions.None);
        private static readonly ConfigurationProperty _propStrict =
            new ConfigurationProperty("strict", typeof(bool), false, ConfigurationPropertyOptions.None);
        private static readonly ConfigurationProperty _propExplicit =
            new ConfigurationProperty("explicit", typeof(bool), true, ConfigurationPropertyOptions.None);
        private static readonly ConfigurationProperty _propBatch =
            new ConfigurationProperty("batch", typeof(bool), true, ConfigurationPropertyOptions.None);
        private static readonly ConfigurationProperty _propOptimizeCompilations =
            new ConfigurationProperty("optimizeCompilations", typeof(bool), false, ConfigurationPropertyOptions.None);
        private static readonly ConfigurationProperty _propBatchTimeout =
            new ConfigurationProperty("batchTimeout",
                                        typeof(TimeSpan),
                                        TimeSpan.FromMinutes(15.0),
                                        StdValidatorsAndConverters.TimeSpanSecondsOrInfiniteConverter,
                                        StdValidatorsAndConverters.PositiveTimeSpanValidator,
                                        ConfigurationPropertyOptions.None);
        private static readonly ConfigurationProperty _propMaxBatchSize =
            new ConfigurationProperty("maxBatchSize", typeof(int), 1000, ConfigurationPropertyOptions.None);
        private static readonly ConfigurationProperty _propMaxBatchGeneratedFileSize =
            new ConfigurationProperty("maxBatchGeneratedFileSize", typeof(int), 1000, ConfigurationPropertyOptions.None);
        private static readonly ConfigurationProperty _propNumRecompilesBeforeAppRestart =
            new ConfigurationProperty("numRecompilesBeforeAppRestart", typeof(int), 15, ConfigurationPropertyOptions.None);
#if !FEATURE_PAL // FEATURE_PAL does not support VisualBasic
        private static readonly ConfigurationProperty _propDefaultLanguage =
            new ConfigurationProperty("defaultLanguage", typeof(string), "vb", ConfigurationPropertyOptions.None);
#else // !FEATURE_PAL
        private static readonly ConfigurationProperty _propDefaultLanguage =
            new ConfigurationProperty("defaultLanguage", typeof(string),"c#",ConfigurationPropertyFlags.None);
#endif // !FEATURE_PAL
        private static readonly ConfigurationProperty _propTargetFramework =
            new ConfigurationProperty("targetFramework", typeof(string), null, ConfigurationPropertyOptions.None);

        private static readonly ConfigurationProperty _propCompilers =
            new ConfigurationProperty("compilers", typeof(CompilerCollection), null, ConfigurationPropertyOptions.IsDefaultCollection);
        private static readonly ConfigurationProperty _propAssemblies =
            new ConfigurationProperty("assemblies", typeof(AssemblyCollection), null, ConfigurationPropertyOptions.IsDefaultCollection);
        private static readonly ConfigurationProperty _propBuildProviders =
            new ConfigurationProperty("buildProviders", typeof(BuildProviderCollection),
                                        null, ConfigurationPropertyOptions.IsDefaultCollection);
        private static readonly ConfigurationProperty _propFolderLevelBuildProviders =
            new ConfigurationProperty("folderLevelBuildProviders", typeof(FolderLevelBuildProviderCollection),
                                        null, ConfigurationPropertyOptions.IsDefaultCollection);
        private static readonly ConfigurationProperty _propExpressionBuilders =
            new ConfigurationProperty("expressionBuilders", typeof(ExpressionBuilderCollection),
                                        null, ConfigurationPropertyOptions.IsDefaultCollection);
        private static readonly ConfigurationProperty _propUrlLinePragmas =
            new ConfigurationProperty("urlLinePragmas", typeof(bool), false, ConfigurationPropertyOptions.None);
        private static readonly ConfigurationProperty _propCodeSubDirs =
            new ConfigurationProperty("codeSubDirectories", typeof(CodeSubDirectoriesCollection),
                                        null, ConfigurationPropertyOptions.IsDefaultCollection);
        private static readonly ConfigurationProperty _propAssemblyPreprocessorType =
            new ConfigurationProperty(assemblyPostProcessorTypeAttributeName, typeof(string), 
                                        String.Empty, ConfigurationPropertyOptions.None);
        private static readonly ConfigurationProperty _propEnablePrefetchOptimization =
            new ConfigurationProperty("enablePrefetchOptimization", typeof(bool), false, ConfigurationPropertyOptions.None);
        private static readonly ConfigurationProperty _propProfileGuidedOptimizations =
            new ConfigurationProperty("profileGuidedOptimizations", typeof(ProfileGuidedOptimizationsFlags), 
                                        ProfileGuidedOptimizationsFlags.All, ConfigurationPropertyOptions.None);
        private static readonly ConfigurationProperty _propControlBuilderInterceptorType =
            new ConfigurationProperty(controlBuilderInterceptorTypeAttributeName, typeof(string),
                                        String.Empty, ConfigurationPropertyOptions.None);
        private static readonly ConfigurationProperty _propDisableObsoleteWarnings =
            new ConfigurationProperty("disableObsoleteWarnings", typeof(bool),
                                        true, ConfigurationPropertyOptions.None);
        private static readonly ConfigurationProperty _propMaxConcurrentCompilations =
            new ConfigurationProperty("maxConcurrentCompilations", typeof(int), 1, ConfigurationPropertyOptions.None);

        const char fieldSeparator = ';';





        private bool _isRuntimeObject = false;



        static CompilationSection() {
            // Property initialization
            _properties = new ConfigurationPropertyCollection();
            _properties.Add(_propTempDirectory);
            _properties.Add(_propDebug);
            _properties.Add(_propStrict);
            _properties.Add(_propExplicit);
            _properties.Add(_propBatch);
            _properties.Add(_propOptimizeCompilations);
            _properties.Add(_propBatchTimeout);
            _properties.Add(_propMaxBatchSize);
            _properties.Add(_propMaxBatchGeneratedFileSize);
            _properties.Add(_propNumRecompilesBeforeAppRestart);
            _properties.Add(_propDefaultLanguage);
            _properties.Add(_propTargetFramework);
            _properties.Add(_propCompilers);
            _properties.Add(_propAssemblies);
            _properties.Add(_propBuildProviders);
            _properties.Add(_propFolderLevelBuildProviders);
            _properties.Add(_propExpressionBuilders);
            _properties.Add(_propUrlLinePragmas);
            _properties.Add(_propCodeSubDirs);
            _properties.Add(_propAssemblyPreprocessorType);
            _properties.Add(_propEnablePrefetchOptimization);
            _properties.Add(_propProfileGuidedOptimizations);
            _properties.Add(_propControlBuilderInterceptorType);
            _properties.Add(_propDisableObsoleteWarnings);
            _properties.Add(_propMaxConcurrentCompilations);
        }

        public CompilationSection() {
        }

        protected override ConfigurationPropertyCollection Properties {
            get {
                return _properties;
            }
        }

        protected override object GetRuntimeObject() {
            _isRuntimeObject = true;
            return base.GetRuntimeObject();
        }

        [ConfigurationProperty(tempDirectoryAttributeName, DefaultValue = "")]
        public string TempDirectory {
            get {
                return (string)base[_propTempDirectory];
            }
            set {
                base[_propTempDirectory] = value;
            }
        }

        // Used for error handling when there is a problem withe the temp dir
        internal void GetTempDirectoryErrorInfo(out string tempDirAttribName,
            out string configFileName, out int configLineNumber) {
            tempDirAttribName = tempDirectoryAttributeName;
            configFileName = ElementInformation.Properties[tempDirectoryAttributeName].Source;
            configLineNumber = ElementInformation.Properties[tempDirectoryAttributeName].LineNumber;
        }

        [ConfigurationProperty("debug", DefaultValue = false)]
        public bool Debug {
            get {
                return (bool)base[_propDebug];
            }
            set {
                base[_propDebug] = value;
            }
        }

        [ConfigurationProperty("strict", DefaultValue = false)]
        public bool Strict {
            get {
                return (bool)base[_propStrict];
            }
            set {
                base[_propStrict] = value;
            }
        }

        [ConfigurationProperty("explicit", DefaultValue = true)]
        public bool Explicit {
            get {
                return (bool)base[_propExplicit];
            }
            set {
                base[_propExplicit] = value;
            }
        }

        [ConfigurationProperty("batch", DefaultValue = true)]
        public bool Batch {
            get {
                return (bool)base[_propBatch];
            }
            set {
                base[_propBatch] = value;
            }
        }

        [ConfigurationProperty("optimizeCompilations", DefaultValue = false)]
        public bool OptimizeCompilations {
            get {
                return (bool)base[_propOptimizeCompilations];
            }
            set {
                base[_propOptimizeCompilations] = value;
            }
        }

        [ConfigurationProperty("urlLinePragmas", DefaultValue = false)]
        public bool UrlLinePragmas {
            get {
                return (bool)base[_propUrlLinePragmas];
            }
            set {
                base[_propUrlLinePragmas] = value;
            }
        }

        [ConfigurationProperty("batchTimeout", DefaultValue = "00:15:00")]
        [TimeSpanValidator(MinValueString="00:00:00", MaxValueString=TimeSpanValidatorAttribute.TimeSpanMaxValue)]
        [TypeConverter(typeof(TimeSpanSecondsOrInfiniteConverter))]
        public TimeSpan BatchTimeout {
            get {
                return (TimeSpan)base[_propBatchTimeout];
            }
            set {
                base[_propBatchTimeout] = value;
            }
        }

        [ConfigurationProperty("maxBatchSize", DefaultValue = 1000)]
        public int MaxBatchSize {
            get {
                return (int)base[_propMaxBatchSize];
            }
            set {
                base[_propMaxBatchSize] = value;
            }
        }

        [ConfigurationProperty("maxBatchGeneratedFileSize", DefaultValue = 1000)]
        public int MaxBatchGeneratedFileSize {
            get {
                return (int)base[_propMaxBatchGeneratedFileSize];
            }
            set {
                base[_propMaxBatchGeneratedFileSize] = value;
            }
        }

        [ConfigurationProperty("numRecompilesBeforeAppRestart", DefaultValue = 15)]
        public int NumRecompilesBeforeAppRestart {
            get {
                return (int)base[_propNumRecompilesBeforeAppRestart];
            }
            set {
                base[_propNumRecompilesBeforeAppRestart] = value;
            }
        }

        [ConfigurationProperty("defaultLanguage", DefaultValue = "vb")]
        public string DefaultLanguage {
            get {
                return (string)base[_propDefaultLanguage];
            }
            set {
                base[_propDefaultLanguage] = value;
            }
        }

        [ConfigurationProperty("targetFramework", DefaultValue = null)]
        public string TargetFramework {
            get {
                return (string)base[_propTargetFramework];
            }
            set {
                base[_propTargetFramework] = value;
            }
        }

        [ConfigurationProperty("compilers")]
        public CompilerCollection Compilers {
            get {
                return (CompilerCollection)base[_propCompilers];
            }
        }

        [ConfigurationProperty("assemblies")]
        public AssemblyCollection Assemblies {
            get {
                return GetAssembliesCollection();
            }
        }

        private AssemblyCollection GetAssembliesCollection() {
            return (AssemblyCollection)base[_propAssemblies];
        }

        [ConfigurationProperty("buildProviders")]
        public BuildProviderCollection BuildProviders {
            get {
                return (BuildProviderCollection)base[_propBuildProviders];
            }
        }

        private FolderLevelBuildProviderCollection GetFolderLevelBuildProviders() {
            return (FolderLevelBuildProviderCollection)base[_propFolderLevelBuildProviders];
        }

        [ConfigurationProperty("folderLevelBuildProviders")]
        public FolderLevelBuildProviderCollection FolderLevelBuildProviders {
            get {
                return GetFolderLevelBuildProviders();
            }
        }

        [ConfigurationProperty("expressionBuilders")]
        public ExpressionBuilderCollection ExpressionBuilders {
            get {
                return (ExpressionBuilderCollection)base[_propExpressionBuilders];
            }

        }

        [ConfigurationProperty(assemblyPostProcessorTypeAttributeName, DefaultValue = "")]
        public string AssemblyPostProcessorType {
            get {
                return (string)base[_propAssemblyPreprocessorType];
            }
            set {
                base[_propAssemblyPreprocessorType] = value;
            }
        }


        [ConfigurationProperty("codeSubDirectories")]
        public CodeSubDirectoriesCollection CodeSubDirectories {
            get {
                return (CodeSubDirectoriesCollection)base[_propCodeSubDirs];
            }

        }

        [ConfigurationProperty("enablePrefetchOptimization", DefaultValue = false)]
        public bool EnablePrefetchOptimization {
            get {
                return (bool)base[_propEnablePrefetchOptimization];
            }
            set {
                base[_propEnablePrefetchOptimization] = value;
            }
        }

        [ConfigurationProperty("profileGuidedOptimizations", DefaultValue = ProfileGuidedOptimizationsFlags.All)]
        public ProfileGuidedOptimizationsFlags ProfileGuidedOptimizations {
            get {
                return (ProfileGuidedOptimizationsFlags)base[_propProfileGuidedOptimizations];
            }
            set {
                base[_propProfileGuidedOptimizations] = value;
            }
        }

        [ConfigurationProperty(controlBuilderInterceptorTypeAttributeName, DefaultValue = "")]
        public string ControlBuilderInterceptorType {
            get {
                return (string)base[_propControlBuilderInterceptorType];
            }
            set {
                base[_propControlBuilderInterceptorType] = value;
            }
        }

        [ConfigurationProperty("disableObsoleteWarnings", DefaultValue = true)]
        public bool DisableObsoleteWarnings {
            get {
                return (bool)base[_propDisableObsoleteWarnings];
            }
            set {
                base[_propDisableObsoleteWarnings] = value;
            }
        }

        [ConfigurationProperty("maxConcurrentCompilations", DefaultValue = 1)]
        public int MaxConcurrentCompilations {
            get {
                return (int)base[_propMaxConcurrentCompilations];
            }
            set {
                base[_propMaxConcurrentCompilations] = value;
            }
        }


        /*
         * Return a CompilerType that a extension maps to.
         */

        /*
         * Return a CompilerType that a language maps to.
         */











        protected override void PostDeserialize() {
            // check to see if the _propCodeSubDirs was defined below the app level
            WebContext context = null;
            // A section deserialized outside a System.Configuration record (WebConfigurationManager's layered merge) has no context.
            try { context = EvaluationContext.HostingContext as WebContext; } catch (ConfigurationErrorsException) { }
            if (context != null) {
                if (context.ApplicationLevel == WebApplicationLevel.BelowApplication) {
                    if (CodeSubDirectories.ElementInformation.IsPresent) {
                        throw new ConfigurationErrorsException(
                            SR.GetString(SR.Config_element_below_app_illegal,
                                         _propCodeSubDirs.Name), CodeSubDirectories.ElementInformation.Source, CodeSubDirectories.ElementInformation.LineNumber);
                    }
                    if (BuildProviders.ElementInformation.IsPresent) {
                        throw new ConfigurationErrorsException(
                            SR.GetString(SR.Config_element_below_app_illegal,
                                         _propBuildProviders.Name), BuildProviders.ElementInformation.Source, BuildProviders.ElementInformation.LineNumber);
                    }

                    if (FolderLevelBuildProviders.ElementInformation.IsPresent) {
                        throw new ConfigurationErrorsException(
                            SR.GetString(SR.Config_element_below_app_illegal,
                                         _propFolderLevelBuildProviders.Name), FolderLevelBuildProviders.ElementInformation.Source, FolderLevelBuildProviders.ElementInformation.LineNumber);
                    }
                }

            }
        }


        // This is called as the last step of the deserialization process before the newly created section is seen by the consumer.
        // We can use it to change defaults on-the-fly.
        protected override void SetReadOnly() {
            // Unless overridden, set <compilation targetFramework="4.5" />
            ConfigUtil.SetFX45DefaultValue(this, _propTargetFramework, BinaryCompatibility.Current.TargetFramework.ToString());

            base.SetReadOnly();
        }
    }
}
