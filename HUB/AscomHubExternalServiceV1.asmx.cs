using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Web.Services;
using Newtonsoft.Json;
using AscomEntitlementHub.Interface;

namespace AscomEntitlementHub
{
    /// <summary>
    /// Summary description for AscomHubExternalServiceV1
    /// </summary>
    [WebService(Namespace = "http://ascomfnood.com/")]
    [WebServiceBinding(ConformsTo = WsiProfiles.BasicProfile1_1)]
    [System.ComponentModel.ToolboxItem(false)]
    [System.Web.Script.Services.ScriptService]
    public class AscomHubExternalServiceV1 : AscomHubExternalService
    {

        class OrgResponse
        {
            public String DeviceId { get; set; }
            public String Alias { get; set; }
            public String Description { get; set; }
            public String OrgId { get; set; }
            public String OrgName { get; set; }
            public String OrgDisplayName { get; set; }
            public String HostTypeName { get; set; }
        }

        public class OrgDetails
        {
            public String Name { get; set; }
            public String DisplayName { get; set; }
        }



        [WebMethod]
        public FNOODResponse GetAvailableLicenseServers(String memberEmail, String memberPassword)
        {
            var transaction = new Transaction(MethodBase.GetCurrentMethod(), memberEmail, memberPassword);
            try
            {
                if (string.IsNullOrWhiteSpace(memberEmail))
                {
                    return responseManager.createFailureResponse("A valid email address must be specified", RegistrationResultCode.Fail_RequiredFieldMissing);
                }

                var services = new WebServices();
                    
                var authenticationResponse = authenticateUser(transaction, services, memberEmail, memberPassword);
                if (authenticationResponse.Status != FNOODResponseType.SUCCESS)
                {
                    return transaction.complete(authenticationResponse);
                }

                var userResponse = services.getUsers(transaction, memberEmail);
                if (userResponse.statusInfo.status != UserOrgHierarchyService.StatusType.SUCCESS)
                {
                    return transaction.complete(responseManager.createFailureResponse(userResponse));
                }
                //Should not ever happen as member has been authenticated!
                if (userResponse.responseData == null || userResponse.responseData.Count() == 0)
                {
                    return transaction.complete(responseManager.createFailureResponse("Member '" + memberEmail + "' cannot be found", RegistrationResultCode.Fail_MemberInvalid));
                }

                var orgs = new HashSet<String>();
                var candidates = new HashSet<String>();

                //get ORGS where member is active
                foreach (var item in userResponse.responseData.Where(x => x.status == UserOrgHierarchyService.UserStatusType.Active))
                {
                    foreach (var org in item.orgRolesList)
                    {
                        candidates.Add(org.organization.primaryKeys.name);
                    }
                }

                if (candidates.Count() == 0)
                {
                    return transaction.complete(responseManager.createFailureResponse("Member '" + memberEmail + "' is not active in any organizaton", RegistrationResultCode.Fail_MemberInvalid));
                }

                transaction.append("member organization list", candidates.ToArray());

                var organizations = new Dictionary<String, String>();

                // get the root orgs first
                foreach (var soldToName in candidates)
                {
                    var response = services.getOrganization(transaction, soldToName);
                    if (response.statusInfo.status != UserOrgHierarchyService.StatusType.SUCCESS)
                    {
                        return transaction.complete(responseManager.createFailureResponse(response));
                    }
                    //using the org id does not seem to work!!!
                    //organizations[response.responseData[0].organization.primaryKeys.name] = response.responseData[0].organization.primaryKeys.name;
                    organizations[response.responseData[0].organization.primaryKeys.name] = response.responseData[0].displayName;
                }

                // include sub-orgs in the processing...
                if (Global.Settings.GetAvailableServersIncludeSuborgs)
                {
                    while (candidates.Count() > 0)
                    {
                        var org = candidates.First();

                        var response = services.getSubOrganizations(transaction, org);

                        if (response.statusInfo.status != UserOrgHierarchyService.StatusType.SUCCESS)
                        {
                            return transaction.complete(responseManager.createFailureResponse(response));
                        }

                        if (response.responseData != null)
                        {
                            foreach (var soldTo in response.responseData)
                            {
                                if (!organizations.ContainsKey(soldTo.organization.primaryKeys.name))
                                {
                                    candidates.Add(soldTo.organization.primaryKeys.name);

                                    organizations[soldTo.organization.primaryKeys.name] = soldTo.displayName;
                                }
                            }
                        }

                        candidates.Remove(org);
                    }
                }

                transaction.append("organization list", organizations.ToArray());

                var generator = new ResponseGenerator();

                if (Global.Settings.GetAvailableServersUseFilter)
                {
                    var response = services.getAllCloudServers(transaction);

                    if (response.statusInfo.status != ManageDeviceService.OpsEmbeddedStatusType.SUCCESS)
                    {
                        return transaction.complete(responseManager.createFailureResponse(response));
                    }

                    /** now apply filter */
                    var filtered = response.responseData   
                        .Where(x => x != null &&
                                    x.deviceIdentifier != null &&
                                    x.deviceIdentifier.deviceIdType == ManageDeviceService.deviceIdTypeType.STRING &&
                                    x.deviceStatus == ManageDeviceService.deviceStatusType.ACTIVE &&
                                    x.soldTo != null && 
                                    organizations.ContainsKey(x.soldTo.id));

                    /** select active devices of type string */
                    foreach (var item in filtered)
                    {
                        generator.Cargo[item.deviceIdentifier.deviceId] = Global.serialize(new OrgResponse
                        {
                            DeviceId = item.deviceIdentifier.deviceId,
                            Description = item.description,
                            Alias = item.alias,
                            OrgId = item.soldTo.id,
                            OrgName = item.soldTo.name,                       // looks like a bug here!
                            OrgDisplayName = item.soldTo.displayName,
                            HostTypeName = item.hostTypeName.name
                        },
                        Formatting.None);
                    }
                }
                else
                {
                    foreach (var soldTo in organizations)
                    {
                        var response = services.getServers(transaction, soldTo.Value);

                        if (response.statusInfo.status != ManageDeviceService.OpsEmbeddedStatusType.SUCCESS)
                        {
                            return transaction.complete(responseManager.createFailureResponse(response));
                        }

                        var filtered = response.responseData.
                            Where(x => x != null).
                            Where(x => x.soldTo != null).
                            Where(x => x.deviceIdentifier != null).
                            Where(x => x.deviceIdentifier.deviceIdType == ManageDeviceService.deviceIdTypeType.STRING).
                            Where(x => x.deviceStatus == ManageDeviceService.deviceStatusType.ACTIVE);

                        /** select active devices of type string */
                        foreach (var item in filtered)
                        {
                            generator.Cargo[item.deviceIdentifier.deviceId] = Global.serialize(new OrgResponse
                            {
                                DeviceId = item.deviceIdentifier.deviceId,
                                Description = item.description,
                                Alias = item.alias,
                                OrgId = item.soldTo.id,
                                OrgName = item.soldTo.name,                       // looks like a bug here!
                                OrgDisplayName = item.soldTo.displayName,
                                HostTypeName = item.hostTypeName.name
                            },
                            Formatting.None);
                        }
                    }
                }

                return transaction.complete(generator.Response);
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
    }
}
