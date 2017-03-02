using FNO;
using AscomEntitlementHub.Interface;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Text;
using AscomEntitlementHub.Properties;


namespace AscomEntitlementHub
{
    public class WebServices
    {
        readonly FlexnetOperations m_fno;

        public WebServices()
        {
            m_fno = new FlexnetOperations(
                Global.Settings.FnoHost,
                Global.Settings.FnoPort,
                Global.Settings.UserId,
                Global.Settings.UserPasswordPlaintext,
                Global.Settings.FnoDomain,
                Global.Settings.FnoUseSsl);
        }

        //DEBUG ONLY remove later
        public ProductPackagingService.getFeaturesQueryResponseType queryFeatures(Transaction transaction)
        {

            var content = new List<ProductPackagingService.featureQueryDataType>();
            var actualResponse = new ProductPackagingService.getFeaturesQueryResponseType();

            for (int pageNumber = 1; ; pageNumber++)
            {
                var request = new ProductPackagingService.getFeaturesQueryRequestType
                {
                    queryParams = new ProductPackagingService.featureQueryParametersType
                    {
                    },
                    batchSize = Global.Settings.HubBatchSize.ToString(),
                    pageNumber = pageNumber.ToString()
                };
                transaction.append("query features request - page:" + pageNumber, request);

                var response = m_fno.getProductPackagingService().getFeaturesQuery(request);
                transaction.append("query features response", response);

                actualResponse.statusInfo = response.statusInfo;

                if (response.statusInfo.status != ProductPackagingService.StatusType.SUCCESS || response.responseData == null)
                {
                    break;
                }

                content.AddRange(response.responseData);

                if (response.responseData.Length < Global.Settings.HubBatchSize)
                {
                    break;
                }
            }

            // construct response object;
            actualResponse.responseData = content.ToArray();
            return actualResponse;
        }

        public EntitlementOrderService.createSimpleEntitlementResponseType createUpdateEntitlement(Transaction transaction, FNOODEntitlement order, Boolean createOnly)
        {
            var option = createOnly ?
                EntitlementOrderService.CreateOrUpdateOperationType.CREATE_OR_IGNORE :
                EntitlementOrderService.CreateOrUpdateOperationType.CREATE_OR_UPDATE;

            var request = new EntitlementOrderService.createSimpleEntitlementRequestType
            {
                opType = option,
                opTypeSpecified = true,
                simpleEntitlement = new EntitlementOrderService.createSimpleEntitlementDataType[]
                 {
                     new EntitlementOrderService.createSimpleEntitlementDataType
                     {
                         description = Global.Settings.MakeDescription(order.Notes),
                         allowPortalLogin = true,
                         allowPortalLoginSpecified = true,

                         autoDeploy = true,
                         autoDeploySpecified = true,

                         entitlementId = new EntitlementOrderService.idType
                         {
                             autoGenerate = false,
                             autoGenerateSpecified = true,
                             id = order.EntitlementId
                         },

                         //shipToAddress = "unknown",
                         //shipToEmail = "unknown",
                         soldTo = order.AccountId
                     }
                 }
            };

            var ca = new List<EntitlementOrderService.attributeDescriptorType>();

            if (!String.IsNullOrWhiteSpace(order.PurchaseOrderId))
            {
                ca.Add(new EntitlementOrderService.attributeDescriptorType
                {
                    attributeName = Global.UdfNames["POID"],
                    stringValue = order.PurchaseOrderId
                });
            }

            if (!String.IsNullOrWhiteSpace(order.InvoiceId))
            {
                ca.Add(new EntitlementOrderService.attributeDescriptorType
                {
                    attributeName = Global.UdfNames["IID"],
                    stringValue = order.InvoiceId
                });
            }

            if (order.InvoiceDate != null)
            {
                ca.Add(new EntitlementOrderService.attributeDescriptorType
                {
                    attributeName = Global.UdfNames["IDate"],
                    dateValue = (DateTime)order.InvoiceDate,
                    dateValueSpecified = true
                });
            }

            if (order.OrderDate != null)
            {
                ca.Add(new EntitlementOrderService.attributeDescriptorType
                {
                    attributeName = Global.UdfNames["EDate"],
                    dateValue = (DateTime)order.OrderDate,
                    dateValueSpecified = true
                });
            }

            if (ca.Count > 0)
            {
                request.simpleEntitlement[0].entitlementAttributes = ca.ToArray();
            }

            var lines = new List<EntitlementOrderService.createEntitlementLineItemDataType>();

            foreach (var orderLine in order.Lines)
            {
                var line = new EntitlementOrderService.createEntitlementLineItemDataType
                {
                    description = Global.Settings.MakeDescription(order.Notes)
                };

                if (order.PurchaseOrderId != null)
                {
                    line.orderId = order.PurchaseOrderId;
                }

                if (orderLine.LineNumber != null)
                {
                    line.orderLineNumber = Convert.ToString(orderLine.LineNumber);
                }

                if (orderLine.Quantity != null)
                {
                    line.numberOfCopies = Convert.ToString(orderLine.Quantity);
                }

                if (orderLine.EffectiveDate != null)
                {
                    line.startDate = orderLine.EffectiveDate.Value;
                    line.startDateSpecified = true;
                }

                if (orderLine.ExpirationDate != null)
                {
                    line.expirationDate = orderLine.ExpirationDate.Value;
                    line.expirationDateSpecified = true;
                }
                else
                {
                    //JPS specific request from Ascom - if the expiraion date is not specified -> PERMANENT
                    line.isPermanent = true;
                    line.isPermanentSpecified = true;
                    transaction.append("no expiration date (UDF) specifed - defaulting to permanent", line.isPermanent);
                }

                if (orderLine.SKU != null)
                {
                    line.partNumber = new EntitlementOrderService.partNumberIdentifierType
                    {
                        primaryKeys = new EntitlementOrderService.partNumberPKType
                        {
                            partId = orderLine.SKU
                        }
                    };
                }

                if (string.IsNullOrEmpty(orderLine.ActivationCode))
                {
                    line.activationId = new EntitlementOrderService.idType
                    {
                        autoGenerate = true,
                        autoGenerateSpecified = true
                    };
                }
                else
                {
                    line.activationId = new EntitlementOrderService.idType
                    {
                        id = orderLine.ActivationCode
                    };
                }
                lines.Add(line);
            }

            /* 
             * We are only creating one entitlement!
             * */
            request.simpleEntitlement[0].lineItems = lines.ToArray();

            transaction.append(option.ToString().ToLowerInvariant() + " entitlement request", request);

            var response = m_fno.getEntitlementOrderService().createSimpleEntitlement(request);

            transaction.append(option.ToString().ToLowerInvariant() + " entitlement response", response);

            return response;
        }

        public EntitlementOrderService.emailEntitlementResponseType emailEntitlement(Transaction transaction, String entitlementId, String[] emails)
        {
            var request = new EntitlementOrderService.emailEntitlementRequestType
            {
                ignoreExistingEmailList = true,
                ignoreExistingEmailListSpecified = true,
                entitlementIdentifier = new EntitlementOrderService.entitlementIdentifierType
                {
                    primaryKeys = new EntitlementOrderService.entitlementPKType
                    {
                        entitlementId = entitlementId
                    }
                },
                emailIdList = emails,
                validateEmailAddresses = true,
                validateEmailAddressesSpecified = true
            };

            transaction.append("email entitlement request", request);

            var response = m_fno.getEntitlementOrderService().emailEntitlement(request);

            transaction.append("email entitlement response", request);

            return response;
        }

        public AuthenticationService.AuthenticateUserReturnType authenticateUser(Transaction transaction, String userid, String password, String domain)
        {
            var request = new AuthenticationService.AuthenticateUserInputType
            {
                domainName = domain,
                password = password,
                userName = userid
            };

            transaction.append("authenticate user request", request);

            var response = m_fno.getAuthenticationService().authenticateUser(request);

            transaction.append("authenticate user response", response);

            return response;
        }

        public UserOrgHierarchyService.createOrgResponseType createUpdateOrganization(Transaction transaction, FNOODAccount account, Boolean createOnly)
        {
            var option = createOnly ?
                UserOrgHierarchyService.CreateOrUpdateOperationType.CREATE_OR_IGNORE :
                UserOrgHierarchyService.CreateOrUpdateOperationType.CREATE_OR_UPDATE;

            var request = new UserOrgHierarchyService.createOrgRequestType
            {
                opType = option,
                opTypeSpecified = true,
                organization = new UserOrgHierarchyService.organizationDataType[]
                {
                    new UserOrgHierarchyService.organizationDataType
                    {
                        name = account.AccountId,
                        displayName = account.AccountName,
                        description = account.AccountNote
                    }
                }
            };

            if (account.UDF != null)
            {
                var udfs = new List<UserOrgHierarchyService.attributeDescriptorType>();

                foreach (var udf in account.UDF)
                {
                    udfs.Add(udf.ToUserOrgUDF());
                }
                request.organization[0].customAttributes = udfs.ToArray();
            }

            transaction.append(option.ToString().ToLowerInvariant() + " organization request", request);

            var response = m_fno.getUserOrgHierarchyService().createOrganization(request);

            transaction.append(option.ToString().ToLowerInvariant() + " organization response", response);

            return response;
        }

        static String makeAddress(params String[] values)
        {
            var buffer = new StringBuilder();

            foreach (var value in values)
            {
                if (!String.IsNullOrWhiteSpace(value))
                {
                    if (buffer.Length > 0)
                    {
                        buffer.Append("\n");
                    }
                    buffer.Append(value);
                }
            }

            return buffer.ToString();
        }

        public UserOrgHierarchyService.createUserResponseType createUpdateUser(Transaction transaction, FNOODMember member, Boolean createOnly)
        {
            var option = createOnly ?
                UserOrgHierarchyService.CreateOrUpdateOperationType.CREATE_OR_IGNORE :
                UserOrgHierarchyService.CreateOrUpdateOperationType.CREATE_OR_UPDATE;

            var request = new UserOrgHierarchyService.createUserRequestType
            {
                opType = option,
                opTypeSpecified = true,
                user = new UserOrgHierarchyService.createUserDataType[]
                {
                    new UserOrgHierarchyService.createUserDataType
                    {
                        firstName = member.FirstName,
                        lastName = member.LastName,
                        displayName = member.FirstName + " " + member.LastName,
                        city = member.City,
                        emailAddress = member.Email,
                        //* JPS 2017-03-01 this is incorrect, should have the email address!
                        //* userName = member.MemberId,
                        userName = member.Email,
                        phoneNumber = member.Phone,
                        faxNumber = member.FAX,
                        state = member.State,
                        country = member.Country,
                        street = makeAddress(member.AddressLine1, member.AddressLine2, member.AddressLine3, member.AddressLine4),
                        canLogin = true,
                        zipcode = member.PostalCode,
                        orgRolesList = new UserOrgHierarchyService.createUserOrganizationType[]
                        {
                            new UserOrgHierarchyService.createUserOrganizationType
                            {
                                organization = new UserOrgHierarchyService.organizationIdentifierType
                                {
                                    primaryKeys = new UserOrgHierarchyService.organizationPKType
                                    {
                                        name = member.AccountId
                                    }
                                }
                            }
                        },
                        // JPS 2017-02-03 - seems like a dropoff!
                        status = member.Status == FNOODStatus.ACTIVE ? 
                            UserOrgHierarchyService.UserStatusType.Active :
                            UserOrgHierarchyService.UserStatusType.Inactive
                    }
                }
            };

            var roles = new List<UserOrgHierarchyService.roleIdentifierType>();
            roles.Add(new UserOrgHierarchyService.roleIdentifierType
            {
                primaryKeys = new UserOrgHierarchyService.rolePKType
                {
                    name = Global.Settings.MemberPrivilegeDefault
                }
            });
            if (member.AdminPrivilege == true)
            {
                roles.Add(new UserOrgHierarchyService.roleIdentifierType
                {
                    primaryKeys = new UserOrgHierarchyService.rolePKType
                    {
                        name = Global.Settings.MemberPrivilegeAdmin
                    }
                });
            }
            if (member.DownloadPrivilege == true)
            {
                roles.Add(new UserOrgHierarchyService.roleIdentifierType
                {
                    primaryKeys = new UserOrgHierarchyService.rolePKType
                    {
                        name = Global.Settings.MemberPrivilegeDownload
                    }
                });
            }
            if (member.MoveHostDevicePrivilege == true)
            {
                roles.Add(new UserOrgHierarchyService.roleIdentifierType
                {
                    primaryKeys = new UserOrgHierarchyService.rolePKType
                    {
                        name = Global.Settings.MemberPrivilegeMoveHostDevice
                    }
                });
            }
            if (member.TransferSplitPrivilege == true)
            {
                roles.Add(new UserOrgHierarchyService.roleIdentifierType
                {
                    primaryKeys = new UserOrgHierarchyService.rolePKType
                    {
                        name = Global.Settings.MemberPrivilegeTransferSplit
                    }
                });
            }
            request.user[0].orgRolesList[0].roles = roles.ToArray();

            if (member.UDF != null)
            {
                var udfs = new List<UserOrgHierarchyService.attributeDescriptorType>();

                foreach (var udf in member.UDF)
                {
                    udfs.Add(udf.ToUserOrgUDF());
                }
                request.user[0].customAttributes = udfs.ToArray();
            }

            transaction.append(option.ToString().ToLowerInvariant() + " member request", request);

            var response = m_fno.getUserOrgHierarchyService().createUser(request);

            transaction.append(option.ToString().ToLowerInvariant() + " member response", response);

            return response;
        }

        public UserOrgHierarchyService.getUsersQueryResponseType getUsers(Transaction transaction, String emailAddress)
        {
            var content = new List<UserOrgHierarchyService.userDetailDataType>();
            var actualResponse = new UserOrgHierarchyService.getUsersQueryResponseType();

            for (int pageNumber = 1; ; pageNumber++)
            {
                var request = new UserOrgHierarchyService.getUsersQueryRequestType
                {
                    queryParams = new UserOrgHierarchyService.userQueryParametersType
                    {
                        userName = new UserOrgHierarchyService.SimpleQueryType
                        {
                            searchType = UserOrgHierarchyService.simpleSearchType.EQUALS,
                            value = emailAddress
                        },
                        orgType = UserOrgHierarchyService.OrgType.CUSTOMER,
                        orgTypeSpecified = true
                    },
                    batchSize = Global.Settings.HubBatchSize.ToString(),
                    pageNumber = pageNumber.ToString()
                };
                transaction.append("query user request - page:" + pageNumber, request);

                var response = m_fno.getUserOrgHierarchyService().getUsersQuery(request);
                transaction.append("query user response - page:" + pageNumber, response);

                actualResponse.statusInfo = response.statusInfo;

                if (response.statusInfo.status != UserOrgHierarchyService.StatusType.SUCCESS || response.responseData == null)
                {
                    break;
                }

                content.AddRange(response.responseData);

                if (response.responseData.Length < Global.Settings.HubBatchSize)
                {
                    break;
                }
            }

            // construct response object;
            actualResponse.responseData = content.ToArray();
            return actualResponse;
        }

        public UserOrgHierarchyService.getOrganizationsQueryResponseType getOrganizationFromDisplayName(Transaction transaction, String displayName)
        {
            var content = new List<UserOrgHierarchyService.organizationDetailDataType>();
            var actualResponse = new UserOrgHierarchyService.getOrganizationsQueryResponseType();

            for (int pageNumber = 1; ; pageNumber++)
            {
                var request = new UserOrgHierarchyService.getOrganizationsQueryRequestType
                {
                    queryParams = new UserOrgHierarchyService.organizationQueryParametersType
                    {
                        orgDisplayName = new UserOrgHierarchyService.SimpleQueryType
                        {
                            searchType = UserOrgHierarchyService.simpleSearchType.EQUALS,
                            value = displayName
                        }
                    },
                    batchSize = Global.Settings.HubBatchSize.ToString(),
                    pageNumber = pageNumber.ToString()
                };
                transaction.append("query organization from display name request - page:" + pageNumber, request);

                var response = m_fno.getUserOrgHierarchyService().getOrganizationsQuery(request);
                transaction.append("query organization from display name response - page:" + pageNumber, response);

                actualResponse.statusInfo = response.statusInfo;

                if (response.statusInfo.status != UserOrgHierarchyService.StatusType.SUCCESS || response.responseData == null)
                {
                    break;
                }

                content.AddRange(response.responseData);

                if (response.responseData.Length < Global.Settings.HubBatchSize)
                {
                    break;
                }
            }

            // construct response object;
            actualResponse.responseData = content.ToArray();
            return actualResponse;
        }

        public UserOrgHierarchyService.getOrganizationsQueryResponseType getOrganization(Transaction transaction, String soldToName)
        {
            var content = new List<UserOrgHierarchyService.organizationDetailDataType>();
            var actualResponse = new UserOrgHierarchyService.getOrganizationsQueryResponseType();

            for (int pageNumber = 1; ; pageNumber++)
            {
                var request = new UserOrgHierarchyService.getOrganizationsQueryRequestType
                {
                    queryParams = new UserOrgHierarchyService.organizationQueryParametersType
                    {
                        orgName = new UserOrgHierarchyService.SimpleQueryType
                        {
                            searchType = UserOrgHierarchyService.simpleSearchType.EQUALS,
                            value = soldToName
                        }
                    },
                    batchSize = Global.Settings.HubBatchSize.ToString(),
                    pageNumber = pageNumber.ToString()
                };
                transaction.append("query organization request - page:" + pageNumber, request);

                var response = m_fno.getUserOrgHierarchyService().getOrganizationsQuery(request);
                transaction.append("query organization response - page:" + pageNumber, response);

                actualResponse.statusInfo = response.statusInfo;

                if (response.statusInfo.status != UserOrgHierarchyService.StatusType.SUCCESS || response.responseData == null)
                {
                    break;
                }

                content.AddRange(response.responseData);

                if (response.responseData.Length < Global.Settings.HubBatchSize)
                {
                    break;
                }
            }

            // construct response object;
            actualResponse.responseData = content.ToArray();
            return actualResponse;
        }

        public UserOrgHierarchyService.getSubOrganizationsResponseType getSubOrganizations(Transaction transaction, String soldToName)
        {
            var request = new UserOrgHierarchyService.getSubOrganizationsRequestType
            {
                organization = new UserOrgHierarchyService.organizationIdentifierType
                {
                    primaryKeys = new UserOrgHierarchyService.organizationPKType
                    {
                        name = soldToName
                    }
                }
            };

            transaction.append("query sub-organizations request", request);

            var response = m_fno.getUserOrgHierarchyService().getSubOrganizations(request);

            transaction.append("query sub-organizations response", response);

            return response;
        }

        public ManageDeviceService.createDevResponseType createDevice(Transaction transaction, String deviceId, String deviceModelName, String deviceAlias = null)
        {
            var request = new ManageDeviceService.deviceDataType
            {
                description = Global.Settings.MakeDescription(),
                hostTypeName = new ManageDeviceService.hostTypeIdentifier
                {
                    name = deviceModelName
                },
                //publisherIdName = new ManageDeviceService.publisherIdentifier
                //{
                //    name = Global.Settings.FneIdentity
                //},
                deviceIdentifier = new ManageDeviceService.createDeviceIdentifier
                {
                    deviceId = deviceId,
                    deviceIdType = ManageDeviceService.deviceIdTypeType.STRING,     // TODO this has to be gotten from config?
                    deviceIdTypeSpecified = true,
                    deviceType = ManageDeviceService.WSDeviceType.CLIENT,           // TODO this has to be gotten from config?
                    publisherName = Global.Settings.FnePublisher
                }
            };

            // add in the alias if provided
            if (!String.IsNullOrWhiteSpace(deviceAlias))
            {
                request.alias = deviceAlias;
            }

            transaction.append("create device request", request);

            var response = m_fno.getManageDeviceService().createDevice(new ManageDeviceService.deviceDataType[] { request });

            transaction.append("create device response", response);

            return response;
        }

        public ManageDeviceService.moveDeviceResponseType moveDevice(Transaction transaction, String soldToName, String deviceId)
        {
            var request = new ManageDeviceService.moveDeviceRequestType
            {
                soldToName = soldToName,
                sourceDevices = new ManageDeviceService.deviceIdentifier[]
                {
                    new ManageDeviceService.deviceIdentifier
                    {
                        deviceId = deviceId,
                        deviceIdType = ManageDeviceService.deviceIdTypeType.STRING,     // TODO this has to be gotten from config?
                        deviceIdTypeSpecified = true,
                        deviceType = ManageDeviceService.WSDeviceType.CLIENT,           // TODO this has to be gotten from config?
                        publisherName = Global.Settings.FnePublisher
                    }
                },
                poolEntitlementsSpecified = false
            };

            transaction.append("move device request", request);

            var response = m_fno.getManageDeviceService().moveDevice(request);

            transaction.append("move device response", response);

            return response;
        }

        public ManageDeviceService.getDevicesResponseType getServers(Transaction transaction, String soldToName)
        {
            var content = new List<ManageDeviceService.deviceQueryDataType>();
            var actualResponse = new ManageDeviceService.getDevicesResponseType();

            for (int pageNumber = 1; ; pageNumber++)
            {
                var request = new ManageDeviceService.getDevicesRequestType
                {
                    queryParams = new ManageDeviceService.getDevicesParametersType
                    {
                        soldTo = new ManageDeviceService.SimpleQueryType
                        {
                            searchType = ManageDeviceService.simpleSearchType.EQUALS,
                            value = soldToName
                        },
                        status = new ManageDeviceService.DeviceStateQueryType
                        {
                            searchType = ManageDeviceService.simpleSearchType.EQUALS,
                            value = ManageDeviceService.deviceStatusType.ACTIVE
                        },
                        isServer = true,
                        isServerSpecified = true,
                        deviceIdType = new ManageDeviceService.DeviceIdTypeQueryType
                        {
                            searchType = ManageDeviceService.enumSearchType.EQUALS,
                            value = ManageDeviceService.deviceIdTypeType.STRING
                        },
                        deviceTypes = new ManageDeviceService.WSDeviceType[]
                        {
                            ManageDeviceService.WSDeviceType.SERVER
                        }
                    },
                    deviceResponseConfig = new ManageDeviceService.deviceResponseConfigRequestType
                    {
                        alias = true,
                        aliasSpecified = true,
                        description = true,
                        descriptionSpecified = true,
                        machineType = true,
                        machineTypeSpecified = true,
                        soldTo = true,
                        soldToSpecified = true,
                        hostTypeName = true,
                        hostTypeNameSpecified = true,
                        status = true,
                        statusSpecified = true
                    },
                    batchSize = Global.Settings.HubBatchSize.ToString(),
                    pageNumber = pageNumber.ToString()
                };
                transaction.append("get servers request - page:" + pageNumber, request);

                var response = m_fno.getManageDeviceService().getDevicesQuery(request);
                transaction.append("get servers response - page:" + pageNumber, response);

                actualResponse.statusInfo = response.statusInfo;

                if (response.statusInfo.status != ManageDeviceService.OpsEmbeddedStatusType.SUCCESS || response.responseData == null)
                {
                    break;
                }

                content.AddRange(response.responseData);

                if (response.responseData.Length < Global.Settings.HubBatchSize)
                {
                    break;
                }
            }

            // construct response object;
            actualResponse.responseData = content.ToArray();

            //transaction.append("get servers combined response", actualResponse);

            return actualResponse;
        }


        public ManageDeviceService.getDevicesResponseType getAllServers(Transaction transaction)
        {
            var content = new List<ManageDeviceService.deviceQueryDataType>();
            var actualResponse = new ManageDeviceService.getDevicesResponseType();

            for (int pageNumber = 1; ; pageNumber++)
            {
                var request = new ManageDeviceService.getDevicesRequestType
                {
                    queryParams = new ManageDeviceService.getDevicesParametersType
                    {
                        status = new ManageDeviceService.DeviceStateQueryType
                        {
                            searchType = ManageDeviceService.simpleSearchType.EQUALS,
                            value = ManageDeviceService.deviceStatusType.ACTIVE
                        },
                        isServer = true,
                        isServerSpecified = true,
                        deviceIdType = new ManageDeviceService.DeviceIdTypeQueryType
                        {
                            searchType = ManageDeviceService.enumSearchType.EQUALS,
                            value = ManageDeviceService.deviceIdTypeType.STRING
                        },
                        deviceTypes = new ManageDeviceService.WSDeviceType[]
                        {
                            ManageDeviceService.WSDeviceType.SERVER
                        }
                    },
                    deviceResponseConfig = new ManageDeviceService.deviceResponseConfigRequestType
                    {
                        alias = true,
                        aliasSpecified = true,
                        description = true,
                        descriptionSpecified = true,
                        machineType = true,
                        machineTypeSpecified = true,
                        soldTo = true,
                        soldToSpecified = true,
                        hostTypeName = true,
                        hostTypeNameSpecified = true,
                        status = true,
                        statusSpecified = true
                    },
                    batchSize = Global.Settings.HubBatchSize.ToString(),
                    pageNumber = pageNumber.ToString()
                };
                transaction.append("get all servers request - page:" + pageNumber, request);

                var response = m_fno.getManageDeviceService().getDevicesQuery(request);
                transaction.append("get all servers response - page:" + pageNumber, response);

                actualResponse.statusInfo = response.statusInfo;

                if (response.statusInfo.status != ManageDeviceService.OpsEmbeddedStatusType.SUCCESS || response.responseData == null)
                {
                    break;
                }

                content.AddRange(response.responseData);

                if (response.responseData.Length < Global.Settings.HubBatchSize)
                {
                    break;
                }
            }

            // construct response object;
            actualResponse.responseData = content.ToArray();

            //transaction.append("get servers combined response", actualResponse);

            return actualResponse;
        }
    }
}

      