using System;
using System.Linq;
using System.Reflection;
using System.Web.Services;
using AscomEntitlementHub.Interface;



namespace AscomEntitlementHub
{
    /// <summary>
    /// Summary description for AscomHubInternalService
    /// </summary>
    [WebService(Namespace = "http://ascomfnood.com/")]
    [WebServiceBinding(ConformsTo = WsiProfiles.BasicProfile1_1)]
    [System.ComponentModel.ToolboxItem(false)]
    public class AscomHubInternalService : ServiceBase
    {

        #region Password
        [WebMethod]
        public string EncodePassword(string plaintext, string secret)
        {
            var transaction = new Transaction(MethodBase.GetCurrentMethod(), plaintext);
            try
            {
                return transaction.complete<String>(Global.Settings.Encode(plaintext));
            }
            catch (Exception e)
            {
                transaction.append("exception", e);

                return transaction.complete<String>(null);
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
        public string DecodePassword(string ciphertext, string secret)
        {
            var transaction = new Transaction(MethodBase.GetCurrentMethod(), ciphertext);
            try
            {
                return transaction.complete<String>(Global.Settings.Decode(ciphertext));
            }
            catch (Exception e)
            {
                transaction.append("exception", e);

                return transaction.complete<String>(null);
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

        #region Info
        [WebMethod]
        public string HubInfo()
        {
            var transaction = new Transaction(MethodBase.GetCurrentMethod());
            try
            {
                var assembly = Assembly.GetExecutingAssembly();

                var title = "?";
                var product = "?";
                var company = "?";
                var description = "?";

                var att = assembly.GetCustomAttributes(typeof(AssemblyTitleAttribute), false);
                if (att != null && att.Length > 0)
                {
                    title = (att[0] as AssemblyTitleAttribute).Title;
                }

                att = assembly.GetCustomAttributes(typeof(AssemblyProductAttribute), false);
                if (att != null && att.Length > 0)
                {
                    product = (att[0] as AssemblyProductAttribute).Product;
                }

                att = assembly.GetCustomAttributes(typeof(AssemblyDescriptionAttribute), false);
                if (att != null && att.Length > 0)
                {
                    description = (att[0] as AssemblyDescriptionAttribute).Description;
                }

                att = assembly.GetCustomAttributes(typeof(AssemblyCompanyAttribute), false);
                if (att != null && att.Length > 0)
                {
                    company = (att[0] as AssemblyCompanyAttribute).Company;
                }

                return transaction.complete(string.Format("Title:'{0}' Version:'{1}.{2}.{3}.{4} 'Product:'{5}' Description:'{6}' Company:'{7}' ",
                    title,
                    assembly.GetName().Version.Major,
                    assembly.GetName().Version.MajorRevision,
                    assembly.GetName().Version.Build,
                    assembly.GetName().Version.MinorRevision,
                    product,
                    description,
                    company));
            }
            catch (Exception e)
            {
                transaction.append("exception", e);

                return transaction.complete<String>(null);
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

        #region DeviceRegistration
        // TODO remove this a s a web method for production
        [WebMethod]
        public FNOODResponse RegisterDeviceInternal(string deviceHostId, string deviceModelId, string providedAccountId)
        {
            var device = new FNOODDevice()
            {
                DeviceId = deviceHostId,
                DeviceModelId = deviceModelId,
                LicenseModel = null
            };

            return RegisterDeviceInternalX(device, providedAccountId);
        }

        [WebMethod]
        public FNOODResponse RegisterDeviceInternalX(FNOODDevice device, string providedAccountId)
        {
            var transaction = new Transaction(MethodBase.GetCurrentMethod(), device, providedAccountId);
            try
            {
                var accountDisplayName = providedAccountId;

                if (null == device)
                {
                    return transaction.complete(responseManager.createFailureResponse("A device must be specified", RegistrationResultCode.Fail_RequiredFieldMissing));
                }

                if (string.IsNullOrWhiteSpace(device.DeviceId))
                {
                    return transaction.complete(responseManager.createFailureResponse("The device ID must be specified", RegistrationResultCode.Fail_RequiredFieldMissing));
                }

                if (string.IsNullOrWhiteSpace(device.DeviceModelId))
                {
                    return transaction.complete(responseManager.createFailureResponse("The device model name must be specified", RegistrationResultCode.Fail_RequiredFieldMissing));
                }

                if (string.IsNullOrWhiteSpace(accountDisplayName))
                {
                    return transaction.complete(responseManager.createFailureResponse("A valid organization name must be specified", RegistrationResultCode.Fail_RequiredFieldMissing));
                }

                var services = new WebServices();

                // Find organization from display name - need soldTo name
                var queryOrgResponse = services.getOrganizationFromDisplayName(transaction, accountDisplayName);
                if (queryOrgResponse.statusInfo.status != UserOrgHierarchyService.StatusType.SUCCESS ||
                    queryOrgResponse.responseData == null ||
                    queryOrgResponse.responseData.Length == 0)
                {
                    return transaction.complete(responseManager.createFailureResponse(queryOrgResponse));
                }

                // Get SoldTo name
                String soldToName = queryOrgResponse.responseData.First().organization.primaryKeys.name;

                // Create device
                var deviceResponse = services.createDevice(transaction, device.DeviceId, device.DeviceModelId);
                if (deviceResponse.statusInfo.status != ManageDeviceService.OpsEmbeddedStatusType.SUCCESS)
                {
                    return transaction.complete(responseManager.createFailureResponse(deviceResponse));
                }

                // Move device
                var moveResponse = services.moveDevice(transaction, soldToName, device.DeviceId);
                if (moveResponse.statusInfo.status != ManageDeviceService.OpsEmbeddedStatusType.SUCCESS)
                {
                    return transaction.complete(responseManager.createFailureResponse(moveResponse));
                }

                return transaction.complete(new FNOODResponse { Status = FNOODResponseType.SUCCESS });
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
