using System;
           
namespace AscomEntitlementHub.Interface
{
    public class FNOODMember : FNOODEntity
    {
        public String AccountId;
        public String MemberId;
        public String FirstName;
        public String LastName;
        public String JobTitle;
        public String AddressLine1;
        public String AddressLine2;
        public String AddressLine3;
        public String AddressLine4;
        public String Email;
        public String City;
        public String PostalCode;
        public String Country;
        public String State;
        public String Phone;
        public String FAX;
        public String MemberNote;
        public bool? DownloadPrivilege;
        public bool? AdminPrivilege;
        public bool? MoveHostDevicePrivilege;
        public bool? TransferSplitPrivilege;
        public DateTime? ExpirationDate;
        public FNOODStatus Status;

        public FNOOD_UDF[] UDF;

    }

    public class FNOODMemberUpdate : FNOODMember
    {

        public FNOODMemberPermission[] Permissions;
    }
}