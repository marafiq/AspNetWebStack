// 4.8's System.Web.UI metadata attributes and their enums. Web Forms is not supported, but libraries that also ship controls
// (and so carry [assembly: TagPrefix], [PersistenceMode] and the rest) must still load and be reflected over in MVC apps.
using System.ComponentModel;

namespace System.Web.UI
{
    public enum PersistenceMode { Attribute = 0, InnerProperty = 1, InnerDefaultProperty = 2, EncodedInnerDefaultProperty = 3 }
    public enum TemplateInstance { Multiple = 0, Single = 1 }
    public enum VerificationConditionalOperator { Equals = 0, NotEquals = 1 }
    public enum VerificationReportLevel { Error = 0, Warning = 1, Guideline = 2 }
    public enum VerificationRule { Required = 0, Prohibited = 1, NotEmptyString = 2 }

    [AttributeUsage(AttributeTargets.Class)]
    public sealed class DataKeyPropertyAttribute : Attribute
    {
        public DataKeyPropertyAttribute(string name) { Name = name; }
        public string Name { get; }
        public override bool Equals(object obj) => obj is DataKeyPropertyAttribute a && string.Equals(Name, a.Name, StringComparison.Ordinal);
        public override int GetHashCode() => Name?.GetHashCode() ?? 0;
    }

    [AttributeUsage(AttributeTargets.Property)]
    public sealed class IDReferencePropertyAttribute : Attribute
    {
        public IDReferencePropertyAttribute() : this(typeof(Control)) { }
        public IDReferencePropertyAttribute(Type referencedControlType) { ReferencedControlType = referencedControlType; }
        public Type ReferencedControlType { get; }
        public override int GetHashCode() => ReferencedControlType?.GetHashCode() ?? 0;
        public override bool Equals(object obj) => obj == this || obj is IDReferencePropertyAttribute a && a.ReferencedControlType == ReferencedControlType;
    }

    [AttributeUsage(AttributeTargets.Class)]
    public sealed class PartialCachingAttribute : Attribute
    {
        public PartialCachingAttribute(int duration) { Duration = duration; }
        public PartialCachingAttribute(int duration, string varyByParams, string varyByControls, string varyByCustom)
            : this(duration, varyByParams, varyByControls, varyByCustom, null, false) { }
        public PartialCachingAttribute(int duration, string varyByParams, string varyByControls, string varyByCustom, bool shared)
            : this(duration, varyByParams, varyByControls, varyByCustom, null, shared) { }
        public PartialCachingAttribute(int duration, string varyByParams, string varyByControls, string varyByCustom, string sqlDependency, bool shared)
        {
            Duration = duration; VaryByParams = varyByParams; VaryByControls = varyByControls; VaryByCustom = varyByCustom; SqlDependency = sqlDependency; Shared = shared;
        }
        public int Duration { get; }
        public string VaryByParams { get; }
        public string VaryByControls { get; }
        public string VaryByCustom { get; }
        public string SqlDependency { get; }
        public bool Shared { get; }
        public string ProviderName { get; set; }
    }

    [AttributeUsage(AttributeTargets.All)]
    public sealed class PersistenceModeAttribute : Attribute
    {
        public static readonly PersistenceModeAttribute Attribute = new(PersistenceMode.Attribute);
        public static readonly PersistenceModeAttribute InnerProperty = new(PersistenceMode.InnerProperty);
        public static readonly PersistenceModeAttribute InnerDefaultProperty = new(PersistenceMode.InnerDefaultProperty);
        public static readonly PersistenceModeAttribute EncodedInnerDefaultProperty = new(PersistenceMode.EncodedInnerDefaultProperty);
        public static readonly PersistenceModeAttribute Default = Attribute;
        public PersistenceModeAttribute(PersistenceMode mode)
        {
            if (mode < PersistenceMode.Attribute || mode > PersistenceMode.EncodedInnerDefaultProperty) throw new ArgumentOutOfRangeException(nameof(mode));
            Mode = mode;
        }
        public PersistenceMode Mode { get; }
        public override int GetHashCode() => Mode.GetHashCode();
        public override bool Equals(object obj) => obj == this || obj is PersistenceModeAttribute a && a.Mode == Mode;
        public override bool IsDefaultAttribute() => Equals(Default);
    }

    [AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true)]
    public sealed class TagPrefixAttribute : Attribute
    {
        public TagPrefixAttribute(string namespaceName, string tagPrefix)
        {
            if (string.IsNullOrEmpty(namespaceName)) throw new ArgumentNullException(nameof(namespaceName));
            if (string.IsNullOrEmpty(tagPrefix)) throw new ArgumentNullException(nameof(tagPrefix));
            NamespaceName = namespaceName; TagPrefix = tagPrefix;
        }
        public string NamespaceName { get; }
        public string TagPrefix { get; }
    }

    [AttributeUsage(AttributeTargets.Property)]
    public sealed class TemplateContainerAttribute : Attribute
    {
        public TemplateContainerAttribute(Type containerType) : this(containerType, BindingDirection.OneWay) { }
        public TemplateContainerAttribute(Type containerType, BindingDirection bindingDirection) { ContainerType = containerType; BindingDirection = bindingDirection; }
        public BindingDirection BindingDirection { get; }
        public Type ContainerType { get; }
    }

    [AttributeUsage(AttributeTargets.Property)]
    public sealed class TemplateInstanceAttribute : Attribute
    {
        public static readonly TemplateInstanceAttribute Multiple = new(TemplateInstance.Multiple);
        public static readonly TemplateInstanceAttribute Single = new(TemplateInstance.Single);
        public static readonly TemplateInstanceAttribute Default = Multiple;
        public TemplateInstanceAttribute(TemplateInstance instances) { Instances = instances; }
        public TemplateInstance Instances { get; }
        public override bool Equals(object obj) => obj == this || obj is TemplateInstanceAttribute a && a.Instances == Instances;
        public override int GetHashCode() => Instances.GetHashCode();
        public override bool IsDefaultAttribute() => Equals(Default);
    }

    [AttributeUsage(AttributeTargets.Class)]
    public sealed class ToolboxDataAttribute : Attribute
    {
        public static readonly ToolboxDataAttribute Default = new(string.Empty);
        public ToolboxDataAttribute(string data) { Data = data; }
        public string Data { get; }
        public override int GetHashCode() => Data?.GetHashCode() ?? 0;
        public override bool Equals(object obj) => obj == this || obj is ToolboxDataAttribute a && string.Equals(a.Data, Data, StringComparison.OrdinalIgnoreCase);
        public override bool IsDefaultAttribute() => Equals(Default);
    }

    [AttributeUsage(AttributeTargets.Property)]
    public sealed class UrlPropertyAttribute : Attribute
    {
        public UrlPropertyAttribute() : this("*.*") { }
        public UrlPropertyAttribute(string filter) { Filter = filter ?? "*.*"; }
        public string Filter { get; }
        public override int GetHashCode() => Filter.ToUpperInvariant().GetHashCode();
        public override bool Equals(object obj) => obj == this || obj is UrlPropertyAttribute a && string.Equals(Filter, a.Filter, StringComparison.OrdinalIgnoreCase);
    }

    [AttributeUsage(AttributeTargets.Class)]
    public sealed class ValidationPropertyAttribute : Attribute
    {
        public ValidationPropertyAttribute(string name) { Name = name; }
        public string Name { get; }
    }

    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Property, AllowMultiple = true)]
    public sealed class VerificationAttribute : Attribute
    {
        public VerificationAttribute(string guideline, string checkpoint, VerificationReportLevel reportLevel, int priority, string message)
            : this(guideline, checkpoint, reportLevel, priority, message, VerificationRule.Required, string.Empty) { }
        public VerificationAttribute(string guideline, string checkpoint, VerificationReportLevel reportLevel, int priority, string message, VerificationRule rule, string conditionalProperty)
            : this(guideline, checkpoint, reportLevel, priority, message, rule, conditionalProperty, VerificationConditionalOperator.Equals, string.Empty, string.Empty) { }
        public VerificationAttribute(string guideline, string checkpoint, VerificationReportLevel reportLevel, int priority, string message, VerificationRule rule, string conditionalProperty, VerificationConditionalOperator conditionalOperator, string conditionalValue, string guidelineUrl)
        {
            Guideline = guideline; Checkpoint = checkpoint; VerificationReportLevel = reportLevel; Priority = priority; Message = message;
            VerificationRule = rule; ConditionalProperty = conditionalProperty; VerificationConditionalOperator = conditionalOperator;
            ConditionalValue = conditionalValue; GuidelineUrl = guidelineUrl;
        }
        public string Guideline { get; }
        public string Checkpoint { get; }
        public VerificationReportLevel VerificationReportLevel { get; }
        public int Priority { get; }
        public string Message { get; }
        public VerificationRule VerificationRule { get; }
        public string ConditionalProperty { get; }
        public VerificationConditionalOperator VerificationConditionalOperator { get; }
        public string ConditionalValue { get; }
        public string GuidelineUrl { get; }
    }

    [AttributeUsage(AttributeTargets.Class)]
    public sealed class ViewStateModeByIdAttribute : Attribute
    {
        public ViewStateModeByIdAttribute() { }
    }
}
