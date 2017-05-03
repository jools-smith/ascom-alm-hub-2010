using AscomEntitlementHub.Interface;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;

namespace AscomEntitlementHub   
{
    public class ResponseManager
    {
        static readonly Dictionary<String, RegistrationResultCode> m_errors = new Dictionary<String, RegistrationResultCode>();

        static ResponseManager()
        {
            // TODO read this from config
            m_errors["BackOfficeError_flxBotErr.duplicateHostId: "] = RegistrationResultCode.Fail_AlreadyRegistered;
            m_errors["LFSError_PUBLISHER_NOT_FOUND:"] = RegistrationResultCode.Fail_PublisherNotFound;
            m_errors["LFSError_HOST_TYPE_NOT_FOUND:"] = RegistrationResultCode.Fail_ModelDoesNotExist;
            m_errors["LFSError_IDENTITY_NOT_FOUND:"] = RegistrationResultCode.Fail_InvalidHostIdentity;
            m_errors["LFSError_HOST_NOT_FOUND:"] = RegistrationResultCode.Fail_HostNotFound;
            m_errors["FNOError_9999:"] = RegistrationResultCode.Fail_Error9999;
            m_errors["7041:"] = RegistrationResultCode.Fail_DuplicateEntitlementId;
            m_errors["7194:"] = RegistrationResultCode.Fail_NoExpirationOrDuration;
            m_errors["7304:"] = RegistrationResultCode.Fail_InvalidSoldTo;
            m_errors["7338:"] = RegistrationResultCode.Fail_NumberOfCopies;
            m_errors["7392:"] = RegistrationResultCode.Fail_NumberOfCopiesNegative;
            m_errors["7408:"] = RegistrationResultCode.Fail_InvalidPartNumber;
            m_errors["8200:"] = RegistrationResultCode.Fail_NoProductOrVersion;
            m_errors["9999:"] = RegistrationResultCode.Error9999;

        }

        static readonly char[] m_tokens = { ':' };

        static void setupReason(String reason, ResponseGenerator generator)
        {
            generator.Cargo["fno-reason"] = reason;

            foreach (var item in m_errors)
            {
                if (reason.StartsWith(item.Key, StringComparison.InvariantCulture))
                {
                    generator.Reason = reason.Substring(item.Key.Length).Trim();
                    generator.Error = item.Value;
                    return;
                }
            }

            // TODO - ue regex to decode nnnn: to error code

            var tokens = reason.Split(m_tokens);
            if (tokens.Length == 2)
            {
                generator.Reason = tokens[1];
                generator.Error = (RegistrationResultCode)Convert.ToInt32(tokens[0]);
                return;
            }

            generator.Reason = reason;
            generator.Error = RegistrationResultCode.Fail_Error9999;
        }

        public FNOODResponse createFailureResponse(String reason, RegistrationResultCode code)
        {
            var generator = new ResponseGenerator
            {
                Status = FNOODResponseType.FAILURE,
                Reason = reason,
                Error = code
            };
            return generator.Response;
        }

        public FNOODResponse createFailureResponse(Exception e)
        {
            var generator = new ResponseGenerator
            {
                Status = FNOODResponseType.EXCEPTION,
                Reason = e.Message
            };

            generator.Cargo["message"] = e.Message;
            generator.Cargo["helpLink"] = e.HelpLink;
            generator.Cargo["stackTrace"] = e.StackTrace;
            generator.Cargo["source"] = e.Source;
            generator.Cargo["_type_1"] = e.GetType().Name;
            generator.Cargo["_type_2"] = e.GetType().Namespace;
            generator.Cargo["_type_3"] = e.GetType().UnderlyingSystemType.Name;

            for (int i = 0; ; i++)
            {
                var f = new StackFrame(i, true);

                var method = f.GetMethod();
                if (method == null)
                {
                    break;
                }
                generator.Cargo[string.Format("{0}", i)] = string.Format("{0} {1} {2} {3}", method.Module.Name, Path.GetFileName(f.GetFileName()), method.Name, f.GetFileLineNumber());
            }

            return generator.Response;
        }

        public FNOODResponse createFailureResponse(UserOrgHierarchyService.getOrganizationsQueryResponseType response)
        {
            var generator = new ResponseGenerator
            {
                Status = FNOODResponseType.FAILURE,
                Reason = response.statusInfo.reason
            };

            if (response.responseData != null && response.responseData.Length > 0)
            {
                // TODO
                throw new NotSupportedException(MethodBase.GetCurrentMethod().Name);
            }
            else
            {
                // sold-to not found
                generator.Reason = "Unable to retrieve account details";
                generator.Error = RegistrationResultCode.Fail_AccountInvalid;
            }

            return generator.Response;
        }

        public FNOODResponse createFailureResponse(UserOrgHierarchyService.createOrgResponseType response)
        {
            var generator = new ResponseGenerator
            {
                Status = FNOODResponseType.FAILURE,
                Reason = response.statusInfo.reason
            };

            if (response.responseData != null && response.responseData.Length > 0)
            {
                setupReason(response.statusInfo.reason, generator);
            }

            return generator.Response;
        }

        public FNOODResponse createFailureResponse(UserOrgHierarchyService.createUserResponseType response)
        {
            var generator = new ResponseGenerator
            {
                Status = FNOODResponseType.FAILURE,
                Reason = response.statusInfo.reason
            };

            if (response.failedData != null)
            {       
                setupReason(response.failedData[0].reason, generator);
            }
            else
            {
                setupReason(response.statusInfo.reason, generator);
            }

            return generator.Response;
        }

        public FNOODResponse createFailureResponse(UserOrgHierarchyService.getUsersQueryResponseType response)
        {
            var generator = new ResponseGenerator
            {
                Status = FNOODResponseType.FAILURE,
                Reason = response.statusInfo.reason
            };

            setupReason(response.statusInfo.reason, generator);

            return generator.Response;
        }

        public FNOODResponse createFailureResponse(UserOrgHierarchyService.getSubOrganizationsResponseType response)
        {
            var generator = new ResponseGenerator
            {
                Status = FNOODResponseType.FAILURE,
                Reason = response.statusInfo.reason
            };

            setupReason(response.statusInfo.reason, generator);

            return generator.Response;
        }
        public FNOODResponse createFailureResponse(ManageDeviceService.createDevResponseType response)
        {
            var generator = new ResponseGenerator
            {
                Status = FNOODResponseType.FAILURE,
            };

            if (response.failedData != null)
            {
                setupReason(response.failedData.First().reason, generator);
            }
            else
            {
                throw new NotSupportedException(MethodBase.GetCurrentMethod().Name);
            }

            return generator.Response;
        }
        public FNOODResponse createFailureResponse(ManageDeviceService.getDevicesResponseType response)
        {
            var generator = new ResponseGenerator
            {
                Status = FNOODResponseType.FAILURE,
            };

            if (response.failedData != null)
            {
                setupReason(response.failedData.reason, generator);
            }
            else
            {
                throw new NotSupportedException(MethodBase.GetCurrentMethod().Name);
            }

            return generator.Response;
        }

        public FNOODResponse createFailureResponse(ManageDeviceService.moveDeviceResponseType response)
        {
            var generator = new ResponseGenerator
            {
                Status = FNOODResponseType.FAILURE
            };

            if (response.failedData == null)
            {
                setupReason(response.statusInfo.reason, generator);
            }
            else
            {
                setupReason(response.failedData.First().reason, generator);
            }

            return generator.Response;
        }

        public FNOODResponse createFailureResponse(EntitlementOrderService.createSimpleEntitlementResponseType response)
        {
            var generator = new ResponseGenerator
            {
                Status = FNOODResponseType.FAILURE
            };

            if (response.failedData.Length == 0)
            {
                setupReason(response.statusInfo.reason, generator);
            }
            else
            {
                setupReason(response.failedData.First().reason, generator);
            }

            return generator.Response;
        }

        public FNOODResponse createFailureResponse(EntitlementOrderService.emailEntitlementResponseType response)
        {
            var generator = new ResponseGenerator
            {
                Status = FNOODResponseType.FAILURE
            };

            setupReason(response.statusInfo.reason, generator);

            return generator.Response;
        }
    }
}