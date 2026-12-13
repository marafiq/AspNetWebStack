// Ported from the .NET Framework 4.8 reference source (System.Web/Compilation: ControlBuilderInterceptor.cs,
// FolderLevelBuildProviderAppliesTo.cs, FolderLevelBuildProviderAppliesToAttribute.cs, IAssemblyPostProcessor.cs).
// IAssemblyPostProcessor (<compilation assemblyPostProcessorType>) is called by RoslynCompiler for every assembly it compiles,
// on a copy written to the codegen directory, before that copy is loaded, as 4.8's AssemblyBuilder did.
// ControlBuilderInterceptor (<compilation controlBuilderInterceptorType>) is a Web Forms page-compilation hook; this runtime
// does not compile Web Forms pages, so it is never called. FolderLevelBuildProviderAppliesTo(Attribute) is read by nothing
// here either (App_Code/App_GlobalResources build providers are not run).
#nullable disable

namespace System.Web.Compilation {
    using System;
    using System.CodeDom;
    using System.Collections;
    using System.Web.UI;

    public abstract class ControlBuilderInterceptor {
        protected ControlBuilderInterceptor() {
        }

        public virtual void PreControlBuilderInit(ControlBuilder controlBuilder,
                                                  TemplateParser parser,
                                                  ControlBuilder parentBuilder,
                                                  Type type,
                                                  string tagName,
                                                  string id,
                                                  IDictionary attributes,
                                                  IDictionary additionalState) {
        }

        public virtual void OnProcessGeneratedCode(ControlBuilder controlBuilder,
                                                   CodeCompileUnit codeCompileUnit,
                                                   CodeTypeDeclaration baseType,
                                                   CodeTypeDeclaration derivedType,
                                                   CodeMemberMethod buildMethod,
                                                   CodeMemberMethod dataBindingMethod,
                                                   IDictionary additionalState) {
        }
    }

    [Flags]
    public enum FolderLevelBuildProviderAppliesTo {
        None = 0,
        Code = 1,
        WebReferences = 2,
        LocalResources = 4,
        GlobalResources = 8,
    }

    [AttributeUsage(AttributeTargets.Class, AllowMultiple = false)]
    public sealed class FolderLevelBuildProviderAppliesToAttribute : Attribute {

        private FolderLevelBuildProviderAppliesTo _appliesTo;

        public FolderLevelBuildProviderAppliesToAttribute(FolderLevelBuildProviderAppliesTo appliesTo) {
            _appliesTo = appliesTo;
        }

        public FolderLevelBuildProviderAppliesTo AppliesTo {
            get {
                return _appliesTo;
            }
        }
    }

    public interface IAssemblyPostProcessor : IDisposable {

        // Give the implementor a chance to modify the assembly before it gets loaded.
        // This can be used for example by a profiling tool which needs to insert some probes.
        void PostProcessAssembly(string path);
    }
}
