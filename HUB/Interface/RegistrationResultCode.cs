using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
           
namespace AscomEntitlementHub.Interface
{
    public enum RegistrationResultCode
    {
        Fail_RequiredFieldMissing = 9000,
        Fail_NotAuthenticated = 9001,
        Fail_AccountInvalid = 9002,
        Fail_NeedAccountSpecified = 9003,
        Fail_MemberInvalid = 9004,
        Fail_PublisherNotFound = 9005,
        Fail_HostNotFound = 9006,
        Fail_Error9999 = 9999,
        Error9999 = 9999,
        Fail_DuplicateEntitlementId = 7041,
        Fail_InvalidSoldTo = 7304,
        Fail_InvalidPartNumber = 7408,
        Fail_AlreadyRegistered = 4735,
        Fail_InvalidHostIdentity = 4780,
        Fail_ModelDoesNotExist = 4751,
        Fail_NumberOfCopies = 7338,
        Fail_NumberOfCopiesNegative = 7392,
        Fail_NoExpirationOrDuration = 7194,
        Fail_NoProductOrVersion = 8200
    }
}