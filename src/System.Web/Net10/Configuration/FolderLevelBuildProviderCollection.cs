//------------------------------------------------------------------------------
// <copyright file="FolderLevelBuildProviderCollection.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation.  All rights reserved.
// </copyright>
//------------------------------------------------------------------------------

namespace System.Web.Configuration {
    using System;
    using System.Collections.Generic;
    using System.Configuration;
    using System.Web.Compilation;

    // class CompilationSection

    [ConfigurationCollection(typeof(FolderLevelBuildProvider))]
    public sealed class FolderLevelBuildProviderCollection : ConfigurationElementCollection {
        private static ConfigurationPropertyCollection _properties;

        static FolderLevelBuildProviderCollection() {
            // Property initialization
            _properties = new ConfigurationPropertyCollection();
        }
        
        public FolderLevelBuildProviderCollection()
            : base(StringComparer.OrdinalIgnoreCase) {
        }

        protected override ConfigurationPropertyCollection Properties {
            get {
                return _properties;
            }
        }

        public new BuildProvider this[string name] {
            get {
                return (BuildProvider)BaseGet(name);
            }
        }
        public FolderLevelBuildProvider this[int index] {
            get {
                return (FolderLevelBuildProvider)BaseGet(index);
            }
            set {
                if (BaseGet(index) != null)
                    BaseRemoveAt(index);
                BaseAdd(index, value);
            }
        }

        public void Add(FolderLevelBuildProvider buildProvider) {
            BaseAdd(buildProvider);
        }
        
        public void Remove(String name) {
            BaseRemove(name);
        }
        
        public void RemoveAt(int index) {
            BaseRemoveAt(index);
        }
        
        public void Clear() {
            BaseClear();
        }
        
        protected override ConfigurationElement CreateNewElement() {
            return new FolderLevelBuildProvider();
        }

        protected override Object GetElementKey(ConfigurationElement element) {
            return ((FolderLevelBuildProvider)element).Name;
        }

    }
}
