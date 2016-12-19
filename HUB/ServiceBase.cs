using AscomEntitlementHub.Interface;
using System;
using System.Web.Services;

namespace AscomEntitlementHub
{
    public class ServiceBase : WebService
    {
        internal readonly ResponseManager responseManager = new ResponseManager();

        internal FNOODResponse authenticateUser(Transaction transaction, WebServices services, String emailAddress, String password)
        {
            try
            {
                var authenticateResponse = services.authenticateUser(transaction, emailAddress, password, "FLEXnet");
                if (!authenticateResponse.Success)
                {
                    return responseManager.createFailureResponse("Member credentials provided for '" + emailAddress + "' cannot be authenticated", RegistrationResultCode.Fail_NotAuthenticated);
                }

                // OK we're good...
                return new FNOODResponse { Status = FNOODResponseType.SUCCESS };
            }
            catch (System.ServiceModel.FaultException e)
            {
                // FNO throws this if the user is not authenticated
                var generator = new ResponseGenerator
                {
                    Status = FNOODResponseType.FAILURE,
                    Reason = "Member credentials provided for '" + emailAddress + "' cannot be authenticated",
                    Error = RegistrationResultCode.Fail_NotAuthenticated
                };
                generator.Cargo["message"] = e.Message;
                return generator.Response;
            }
        }
    }

}