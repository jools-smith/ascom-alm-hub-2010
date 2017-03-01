using System;
using System.Collections.Generic;
using System.Configuration;
using System.Runtime.Serialization;
         
namespace AscomEntitlementHub.Interface
{
    public enum UDF_Type
    {
        Boolean, Integer, Text, Date
    }

    public sealed class FNOOD_UDF
    {
        public string Code;
        public string Value;

        public UserOrgHierarchyService.attributeDescriptorType ToUserOrgUDF()
        {
            var type = Global.UdfTypes[Code];

            var almCode = Global.UdfNames[Code];

            switch (type)
            {
                case UDF_Type.Boolean:
                    return new UserOrgHierarchyService.attributeDescriptorType
                    {
                        attributeName = almCode,
                        booleanValue = Convert.ToBoolean(Value),
                        booleanValueSpecified = true
                    };
                case UDF_Type.Text:
                    return new UserOrgHierarchyService.attributeDescriptorType
                    {
                        attributeName = almCode,
                        stringValue = Value
                    };
                case UDF_Type.Integer:
                    return new UserOrgHierarchyService.attributeDescriptorType
                    {
                        attributeName = almCode,
                        integerValue = Int64.Parse(Value).ToString()
                    };
                case UDF_Type.Date:
                    return new UserOrgHierarchyService.attributeDescriptorType
                    {
                        attributeName = almCode,
                        dateValue = DateTime.Parse(Value),
                        dateValueSpecified = true
                    };
                default:
                    throw new ApplicationException(String.Format("Illegal UDF {0},{1}] type {2}", Code, Value, type.ToString()));
            }
        }
    }
}