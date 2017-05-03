using System;
    
namespace AscomEntitlementHub.Interface
{
    public sealed class FNODDOrderLine : FNOODEntity
    {
        public DateTime? EffectiveDate;
        public DateTime? ExpirationDate;
        public long? LineNumber;
        public int? Quantity;
        public String SKU;
        public String ActivationCode;

        public FNOOD_UDF[] UDF;
    }
}