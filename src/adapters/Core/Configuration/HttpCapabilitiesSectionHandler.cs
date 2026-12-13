// Ported from the .NET Framework 4.8 reference source (System.Web/Configuration/HttpCapabilitiesSectionHandler.cs).
// Builds the HttpCapabilitiesDefaultProvider of a <browserCaps> section. Read: userAgentCacheKeyLength, provider,
// <result type inherit cacheTime> and <use var>. The legacy <filter>/<case> rules, their "a=b" lines and <file src> includes
// are handed to AddRuleList as their XML nodes without being compiled: 4.8's CapabilitiesRule engine is not ported.
#nullable disable

using System.Collections;
using System.Configuration;
using System.Xml;

namespace System.Web.Configuration;

public class HttpCapabilitiesSectionHandler : IConfigurationSectionHandler
{
    private const int _defaultUserAgentCacheKeyLength = 64;

    public HttpCapabilitiesSectionHandler()
    {
    }

    public virtual object Create(object parent, object configurationContext, XmlNode section)
    {
        ArgumentNullException.ThrowIfNull(section);

        HttpCapabilitiesDefaultProvider evaluator = new HttpCapabilitiesDefaultProvider((HttpCapabilitiesDefaultProvider)parent);
        HttpCapabilitiesDefaultProvider parentEvaluator = parent as HttpCapabilitiesDefaultProvider;

        int userAgentCacheKeyLength = parentEvaluator?.UserAgentCacheKeyLength ?? 0;
        string value = RemoveAttribute(section, "userAgentCacheKeyLength");
        if (value != null)
        {
            if (!int.TryParse(value, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out userAgentCacheKeyLength) || userAgentCacheKeyLength <= 0)
            {
                throw new ConfigurationErrorsException("The 'userAgentCacheKeyLength' attribute must be set to a positive integer value.", section);
            }
        }
        if (userAgentCacheKeyLength == 0)
        {
            userAgentCacheKeyLength = _defaultUserAgentCacheKeyLength;
        }
        evaluator.UserAgentCacheKeyLength = userAgentCacheKeyLength;

        string providerType = parentEvaluator?.BrowserCapabilitiesProviderType;
        value = RemoveAttribute(section, "provider");
        if (value != null)
        {
            if (value.Length == 0)
            {
                throw new ConfigurationErrorsException("The 'provider' attribute cannot be an empty string.", section);
            }
            providerType = value;
        }
        evaluator.BrowserCapabilitiesProviderType = providerType;

        CheckForUnrecognizedAttributes(section);

        ArrayList rules = new ArrayList();
        bool top = true;
        foreach (XmlNode child in section.ChildNodes)
        {
            switch (child.NodeType)
            {
                case XmlNodeType.Element when child.Name == "result":
                    if (!top)
                    {
                        throw new ConfigurationErrorsException("The <result> element must be at the top of the browser section.", child);
                    }
                    ProcessResult(evaluator, child);
                    break;
                case XmlNodeType.Element:
                    top = false;
                    AddDependencies(evaluator, child);
                    rules.Add(child);
                    break;
                case XmlNodeType.Text:
                case XmlNodeType.CDATA:
                    top = false;
                    rules.Add(child);
                    break;
            }
        }

        evaluator.AddRuleList(rules);
        return evaluator;
    }

    private static void AddDependencies(HttpCapabilitiesDefaultProvider evaluator, XmlNode node)
    {
        if (node.Name == "use" && node.Attributes?["var"]?.Value is { } var)
        {
            evaluator.AddDependency(var);
        }
        foreach (XmlNode child in node.ChildNodes)
        {
            if (child.NodeType == XmlNodeType.Element)
            {
                AddDependencies(evaluator, child);
            }
        }
    }

    private static void ProcessResult(HttpCapabilitiesDefaultProvider evaluator, XmlNode node)
    {
        string value = RemoveAttribute(node, "inherit");
        if (value != null)
        {
            if (!bool.TryParse(value, out bool inherit))
            {
                throw new ConfigurationErrorsException("The 'inherit' attribute must be set to 'true' or 'false'.", node);
            }
            if (!inherit)
            {
                evaluator.ClearParent();
            }
        }

        value = RemoveAttribute(node, "type");
        if (value != null)
        {
            Type resultType = ResolveType(value);
            if (resultType == null)
            {
                throw new ConfigurationErrorsException($"Could not load type '{value}'.", node);
            }
            if (!resultType.Equals(evaluator._resultType))
            {
                if (evaluator._resultType != null && !evaluator._resultType.IsAssignableFrom(resultType))
                {
                    throw new ConfigurationErrorsException($"Type '{resultType.FullName}' does not inherit from '{evaluator._resultType.FullName}'.", node);
                }
                evaluator._resultType = resultType;
            }
        }

        value = RemoveAttribute(node, "cacheTime");
        if (value != null)
        {
            if (!int.TryParse(value, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out int cacheTime) || cacheTime <= 0)
            {
                throw new ConfigurationErrorsException("The 'cacheTime' attribute must be set to a positive integer value.", node);
            }
            evaluator.CacheTime = TimeSpan.FromSeconds(cacheTime);
        }

        CheckForUnrecognizedAttributes(node);
    }

    // 4.8 used BuildManager.GetType (the application's assemblies for an unqualified name).
    internal static Type ResolveType(string typeName)
    {
        Type type = Type.GetType(typeName, throwOnError: false);
        if (type == null && typeName.IndexOf(',') < 0)
        {
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                type = assembly.GetType(typeName, throwOnError: false);
                if (type != null)
                {
                    break;
                }
            }
        }
        return type;
    }

    private static string RemoveAttribute(XmlNode node, string name)
    {
        XmlAttribute attribute = node.Attributes?[name];
        if (attribute == null)
        {
            return null;
        }
        node.Attributes.Remove(attribute);
        return attribute.Value;
    }

    private static void CheckForUnrecognizedAttributes(XmlNode node)
    {
        if (node.Attributes != null && node.Attributes.Count != 0)
        {
            throw new ConfigurationErrorsException($"Unrecognized attribute '{node.Attributes[0].Name}'. Note that attribute names are case-sensitive.", node.Attributes[0]);
        }
    }
}
