//------------------------------------------------------------------------------
// <copyright file="HttpHandlerAction.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation.  All rights reserved.
// </copyright>
//------------------------------------------------------------------------------

namespace System.Web.Configuration {
    using System;
    using System.Xml;
    using System.Configuration;
    using System.Collections.Specialized;
    using System.Collections;
    using System.IO;
    using System.Text;
    using System.Web.Util;
    using System.Web.Compilation;
    using System.Globalization;
    using System.Security.Permissions;

    public sealed class HttpHandlerAction : ConfigurationElement {
        private static ConfigurationPropertyCollection _properties;
        private static readonly ConfigurationProperty _propPath =
            new ConfigurationProperty("path",
                                      typeof(string),
                                      null,
                                      null,
                                      StdValidatorsAndConverters.NonEmptyStringValidator,
                                      ConfigurationPropertyOptions.IsRequired | ConfigurationPropertyOptions.IsKey);
        private static readonly ConfigurationProperty _propVerb =
            new ConfigurationProperty("verb",
                                      typeof(string),
                                      null,
                                      null,
                                      StdValidatorsAndConverters.NonEmptyStringValidator,
                                      ConfigurationPropertyOptions.IsRequired | ConfigurationPropertyOptions.IsKey);
        private static readonly ConfigurationProperty _propType =
            new ConfigurationProperty("type",
                                      typeof(string),
                                      null,
                                      null,
                                      StdValidatorsAndConverters.NonEmptyStringValidator,
                                      ConfigurationPropertyOptions.IsRequired | ConfigurationPropertyOptions.IsTypeStringTransformationRequired);
        private static readonly ConfigurationProperty _propValidate =
            new ConfigurationProperty("validate",
                                      typeof(bool),
                                      true,
                                      ConfigurationPropertyOptions.None);

        private string typeCache = null;

        static HttpHandlerAction() {
            _properties = new ConfigurationPropertyCollection();
            _properties.Add(_propPath);
            _properties.Add(_propVerb);
            _properties.Add(_propType);
            _properties.Add(_propValidate);
        }

        public HttpHandlerAction(String path, String type, String verb)
            : this(path, type, verb, true) {
        }

        public HttpHandlerAction(String path, String type, String verb, bool validate) {
            Path = path;
            Type = type;
            Verb = verb;
            Validate = validate;
        }

        internal HttpHandlerAction() {
        }

        internal string Key {
            get {
                return "verb=" + Verb + " | path=" + Path;
            }
        }

        protected override ConfigurationPropertyCollection Properties {
            get {
                return _properties;
            }
        }

        [ConfigurationProperty("path", IsRequired = true, IsKey = true)]
        public string Path {
            get {
                return (string)base[_propPath];
            }
            set {
                base[_propPath] = value;
            }
        }

        [ConfigurationProperty("verb", IsRequired = true, IsKey = true)]
        public string Verb {
            get {
                return (string)base[_propVerb];
            }
            set {
                base[_propVerb] = value;
            }
        }

        [ConfigurationProperty("type", IsRequired = true)]
        public string Type {
            get {
                if (typeCache == null)
                    typeCache = (string)base[_propType];
                return typeCache;
            }
            set {
                base[_propType] = value;
                typeCache = value;
            }
        }


        [ConfigurationProperty("validate", DefaultValue = true)]
        public bool Validate {
            get {
                return (bool)base[_propValidate];
            }
            set {
                base[_propValidate] = value;
            }
        }



    }
}

