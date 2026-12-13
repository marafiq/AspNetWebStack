//------------------------------------------------------------------------------
// <copyright file="TransformerInfoCollection.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation.  All rights reserved.
// </copyright>
//------------------------------------------------------------------------------

namespace System.Web.Configuration {

    using System;
    using System.Configuration;
    using System.Collections;
    using System.Collections.Specialized;
    using System.Security.Principal;
    using System.Web;
    using System.Web.Compilation;
    using System.Web.Configuration;
    using System.Web.UI;
    using System.Web.UI.WebControls;
    using System.Web.Util;
    using System.Xml;
    using System.Security.Permissions;

    [ConfigurationCollection(typeof(TransformerInfo))]
    public sealed class TransformerInfoCollection : ConfigurationElementCollection {

        private static ConfigurationPropertyCollection _properties;

        private Hashtable _transformerEntries;

        static TransformerInfoCollection() {
            _properties = new ConfigurationPropertyCollection();
        }

        /// <internalonly />
        protected override ConfigurationPropertyCollection Properties {
            get {
                return _properties;
            }
        }

        public TransformerInfo this[int index] {
            get {
                return (TransformerInfo)BaseGet(index);
            }
            set {
                if (BaseGet(index) != null) {
                    BaseRemoveAt(index);
                }
                BaseAdd(index, value);
            }
        }

        public void Add(TransformerInfo transformerInfo) {
            BaseAdd(transformerInfo);
        }

        public void Clear() {
            BaseClear();
        }

        /// <internalonly />
        protected override ConfigurationElement CreateNewElement() {
            return new TransformerInfo();
        }

        public void Remove(string s) {
            BaseRemove(s);
        }

        public void RemoveAt(int index) {
            BaseRemoveAt(index);
        }

        /// <internalonly />
        protected override object GetElementKey(ConfigurationElement element) {
            return ((TransformerInfo)element).Name;
        }

    }
}
