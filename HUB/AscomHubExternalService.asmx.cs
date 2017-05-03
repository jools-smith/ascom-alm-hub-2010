using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Web.Services;
using AscomEntitlementHub.Interface;

namespace AscomEntitlementHub
{        
    /// <summary>
    /// Summary description for AscomHubExternalService
    /// </summary>
    [WebService(Namespace = "http://ascomfnood.com/")]
    [WebServiceBinding(ConformsTo = WsiProfiles.BasicProfile1_1)]
    [System.ComponentModel.ToolboxItem(false)]
    [System.Web.Script.Services.ScriptService]
    public class AscomHubExternalService : ServiceBase
    {

        #region DeviceRegistration
        [WebMethod]
        public FNOODResponse AuthenticateUser(string memberEmail, string memberPassword)
        {
            var transaction = new Transaction(MethodBase.GetCurrentMethod(), memberEmail, memberPassword);
            try
            {
                if (String.IsNullOrWhiteSpace(memberEmail))
                {
                    return transaction.complete(responseManager.createFailureResponse("A valid email address must be specified", RegistrationResultCode.Fail_RequiredFieldMissing));
                }

                var services = new WebServices();

                return transaction.complete(authenticateUser(transaction, services, memberEmail, memberPassword));
            }
            catch (Exception e)
            {
                transaction.append("exception", e);

                return transaction.complete(responseManager.createFailureResponse(e));
            }
            finally
            {
                try
                {
                    transaction.post();
                }
                catch (Exception e)
                {
                    Global.Queues.post(QueueType.ERROR, new Label(MethodBase.GetCurrentMethod().Name), e);
                }
            }
        }

        FNOODResponse registerDevice(Transaction transaction, String deviceId, String deviceModelId, String deviceAlias, String memberEmail, String memberPassword, String providedAccountId)
        {
            var accountDisplayName = providedAccountId;

            if (String.IsNullOrWhiteSpace(deviceId))
            {
                return transaction.complete(responseManager.createFailureResponse("The device ID must be specified", RegistrationResultCode.Fail_RequiredFieldMissing));
            }

            if (String.IsNullOrWhiteSpace(deviceModelId))
            {
                return transaction.complete(responseManager.createFailureResponse("The device model name must be specified", RegistrationResultCode.Fail_RequiredFieldMissing));
            }

            if (String.IsNullOrWhiteSpace(memberEmail))
            {
                return transaction.complete(responseManager.createFailureResponse("A valid user ID must be specified", RegistrationResultCode.Fail_RequiredFieldMissing));
            }

            var services = new WebServices();

            var userResponse = services.getUsers(transaction, memberEmail);
            if (userResponse.statusInfo.status != UserOrgHierarchyService.StatusType.SUCCESS)
            {
                return transaction.complete(responseManager.createFailureResponse(userResponse));
            }
            if (userResponse.responseData == null || userResponse.responseData.Count() == 0)
            {
                return transaction.complete(responseManager.createFailureResponse("Member '" + memberEmail + "' cannot be found", RegistrationResultCode.Fail_MemberInvalid));
            }
            // cannot happen
            if (userResponse.responseData.Count() != 1)
            {
                return transaction.complete(responseManager.createFailureResponse("Member '" + memberEmail + "' is multiply defined", RegistrationResultCode.Fail_MemberInvalid));
            }

            if (userResponse.responseData.First().status != UserOrgHierarchyService.UserStatusType.Active)
            {
                return transaction.complete(responseManager.createFailureResponse("Member '" + memberEmail + "' is not active", RegistrationResultCode.Fail_MemberInvalid));
            }

            var authenticationResponse = authenticateUser(transaction, services, memberEmail, memberPassword);
            if (authenticationResponse.Status != FNOODResponseType.SUCCESS)
            {
                return transaction.complete(authenticationResponse);
            }

            String soldToName = null;

            if (!String.IsNullOrWhiteSpace(accountDisplayName))
            {
                var queryOrgResponse = services.getOrganizationFromDisplayName(transaction, accountDisplayName);

                if (queryOrgResponse.statusInfo.status != UserOrgHierarchyService.StatusType.SUCCESS ||
                    queryOrgResponse.responseData == null ||
                    queryOrgResponse.responseData.Length == 0)
                {
                    return transaction.complete(responseManager.createFailureResponse(queryOrgResponse));
                }

                soldToName = queryOrgResponse.responseData.First().organization.primaryKeys.name;
            }
            // orgs roles for this user
            var roles = userResponse.responseData.First().orgRolesList;

            // if no account provided and the role count is 1 then ignore and apply the
            if (roles.Count() == 1 && String.IsNullOrWhiteSpace(accountDisplayName))
            {
                soldToName = roles.First().organization.primaryKeys.name;
            }
            else
            {
                var roleOrgs = new Dictionary<String, String>();

                foreach (var org in roles)
                {
                    var resp = services.getOrganization(transaction, org.organization.primaryKeys.name);
                    if (resp.statusInfo.status != UserOrgHierarchyService.StatusType.SUCCESS ||
                        resp.responseData == null ||
                        resp.responseData.Length == 0)
                    {
                        return transaction.complete(responseManager.createFailureResponse(resp));
                    }

                    roleOrgs[resp.responseData.First().organization.primaryKeys.name] = resp.responseData.First().displayName;
                }

                // see if soldToName is a mapped account
                if (String.IsNullOrWhiteSpace(soldToName) || !roleOrgs.ContainsKey(soldToName))
                {
                    var generator = new ResponseGenerator
                    {
                        Status = FNOODResponseType.FAILURE,
                    };

                    // not found org
                    if (roleOrgs.Count() > 0)
                    {
                        generator.Error = RegistrationResultCode.Fail_NeedAccountSpecified;
                        generator.Reason = "The member details refer to multiple accounts";
                    }
                    else
                    {
                        generator.Error = RegistrationResultCode.Fail_AccountInvalid;
                        generator.Reason = "The Account provided is not valid";
                    }

                    // TODO retrieve display names...
                    foreach (var item in roleOrgs)
                    {
                        generator.Cargo[item.Key] = item.Value;
                    }
                    return transaction.complete(generator.Response);
                }
            }
            // soldTo validated

            var deviceResponse = services.createDevice(transaction, deviceId, deviceModelId, deviceAlias);
            if (deviceResponse.statusInfo.status != ManageDeviceService.OpsEmbeddedStatusType.SUCCESS)
            {
                return transaction.complete(responseManager.createFailureResponse(deviceResponse));
            }

            var moveResponse = services.moveDevice(transaction, soldToName, deviceId);
            if (moveResponse.statusInfo.status != ManageDeviceService.OpsEmbeddedStatusType.SUCCESS)
            {
                return transaction.complete(responseManager.createFailureResponse(moveResponse));
            }

            return transaction.complete(new FNOODResponse { Status = FNOODResponseType.SUCCESS });
        }

        [WebMethod]
        public FNOODResponse RegisterDevice(string deviceHostId, string deviceModelId, string memberEmail, string memberPassword, string providedAccountId)
        {
            var transaction = new Transaction(MethodBase.GetCurrentMethod(), deviceHostId, deviceModelId, memberEmail, "***", providedAccountId);
            try
            {
                return registerDevice(
                    transaction,
                    deviceHostId,
                    deviceModelId,
                    null, // ALIAS
                    memberEmail,
                    memberPassword,
                    providedAccountId);
            }
            catch (Exception e)
            {
                transaction.append("exception", e);

                return transaction.complete(responseManager.createFailureResponse(e));
            }
            finally
            {
                try
                {
                    transaction.post();
                }
                catch (Exception e)
                {
                    Global.Queues.post(QueueType.ERROR, new Label(MethodBase.GetCurrentMethod().Name), e);
                }
            }
        }


        [WebMethod]
        public FNOODResponse RegisterDevice1(string deviceHostId, string deviceModelId, string deviceAlias, string memberEmail, string memberPassword, string memberAccountName)
        {
            var transaction = new Transaction(
                MethodBase.GetCurrentMethod(),
                deviceHostId,
                deviceModelId,
                deviceAlias,
                memberEmail, "***",
                memberAccountName);
            try
            {
                return registerDevice(
                    transaction,
                    deviceHostId,
                    deviceModelId,
                    deviceAlias,
                    memberEmail,
                    memberPassword,
                    memberAccountName);
            }
            catch (Exception e)
            {
                transaction.append("exception", e);

                return transaction.complete(responseManager.createFailureResponse(e));
            }
            finally
            {
                try
                {
                    transaction.post();
                }
                catch (Exception e)
                {
                    Global.Queues.post(QueueType.ERROR, new Label(MethodBase.GetCurrentMethod().Name), e);
                }
            }
        }
        #endregion
    }
}
