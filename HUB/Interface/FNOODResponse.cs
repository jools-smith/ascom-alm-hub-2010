using System;

namespace AscomEntitlementHub.Interface
{

        
    public class FNOODResponse
    {
        public FNOODResponseType Status;
        public String Reason;
        public FNOODCargo[] Cargo;
    }
}