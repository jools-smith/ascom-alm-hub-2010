using System;

namespace AscomEntitlementHub.Interface
{      
    public sealed class FNOODAccount : FNOODEntity
    {
        public String AccountId;

        public String AccountName;

        public String AccountNote;

        public FNOODStatus Status;

        public FNOOD_UDF[] UDF;

    }
}