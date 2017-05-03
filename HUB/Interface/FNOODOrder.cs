using System;

namespace AscomEntitlementHub.Interface
{          
    public class FNOODOrder : FNOODEntity
    {
        public String AccountId;
        public String InvoiceId;
        public String PurchaseOrderId;
        public DateTime? InvoiceDate;
        public DateTime? OrderDate;
        public FNODDOrderLine[] Lines;
        public String[] Recipients;

    }
}