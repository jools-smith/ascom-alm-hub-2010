using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace AscomEntitlementHub.Interface
{            
    public class HubData
    {
        public string Title { get; set; }
        public string Product { get; set; }
        public string Description { get; set; }
        public string Company { get; set; }
        public int VersionMajor { get; set; }
        public int VersionMinor { get; set; }
        public short VersionMajorRevision { get; set; }
        public short VersionMinorRevision { get; set; }
    }

    public class HubData2
    {
        public string FullName;
        public string Title;
        public string Product;
        public string Description;
        public string Copyright;
        public string Company;
        public class VersionInfo
        {
            public int Major;
            public int Minor;
            public int Build;
            public short MinorRevision;
            public short MajorRevision;
        }
        public VersionInfo Info;
    }

    public class HubSetting
    {
        public string Key { get; set; }
        public string Value { get; set; }
    }

    public class HubConfiguration
    {
        public HubSetting[] Settings;
    }
}