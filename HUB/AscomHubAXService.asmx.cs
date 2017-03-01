using System;
using System.Linq;
using System.Reflection;
using System.Web.Services;
using AscomEntitlementHub.Interface;
           
namespace AscomEntitlementHub
{
    /// <summary>
    /// Summary description for AscomHubAXService
    /// </summary>
    [WebService(Namespace = "http://ascomfnood.com/")]
    [WebServiceBinding(ConformsTo = WsiProfiles.BasicProfile1_1)]
    [System.ComponentModel.ToolboxItem(false)]
    [System.Web.Script.Services.ScriptService]
    public class AscomHubAXService : ServiceBase
    {
        #region Account
        public FNOODResponse addUpdateAccount(Transaction transaction, FNOODAccount account, Boolean createOnly)
        {
            try
            {
                var services = new WebServices();

                var createOrgResponse = services.createUpdateOrganization(transaction, account, createOnly);
                if (createOrgResponse.statusInfo.status != UserOrgHierarchyService.StatusType.SUCCESS)
                {
                    return transaction.complete(responseManager.createFailureResponse(createOrgResponse));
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

        [WebMethod]
        public FNOODResponse AddAccount(FNOODAccount account)
        {
            var transaction = new Transaction(MethodBase.GetCurrentMethod(), account);

            return addUpdateAccount(transaction, account, true);
        }

        [WebMethod]
        public FNOODResponse UpdateAccount(FNOODAccount account)
        {
            var transaction = new Transaction(MethodBase.GetCurrentMethod(), account);

            return addUpdateAccount(transaction, account, false);
        }

        [WebMethod]
        public FNOODResponse AddUpdateAccount(FNOODAccount account)
        {
            var transaction = new Transaction(MethodBase.GetCurrentMethod(), account);

            return addUpdateAccount(transaction, account, false);
        }
        #endregion

        #region Member
        public FNOODResponse addUpdateMember(Transaction transaction, FNOODMember member, Boolean createOnly)
        {
            try
            {
                var services = new WebServices();

                var response = services.createUpdateUser(transaction, member, createOnly);
                if (response.statusInfo.status != UserOrgHierarchyService.StatusType.SUCCESS)
                {
                    return transaction.complete(responseManager.createFailureResponse(response));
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

        [WebMethod]
        public FNOODResponse AddMember(FNOODMember member)
        {
            var transaction = new Transaction(MethodBase.GetCurrentMethod(), member);

            return addUpdateMember(transaction, member, true);
        }

        [WebMethod]
        public FNOODResponse UpdateMember(FNOODMemberUpdate member)
        {
            var transaction = new Transaction(MethodBase.GetCurrentMethod(), member);

            return addUpdateMember(transaction, member, false);
        }

        [WebMethod]
        public FNOODResponse AddUpdateMember(FNOODMember member)
        {
            var transaction = new Transaction(MethodBase.GetCurrentMethod(), member);

            return addUpdateMember(transaction, member, false);
        }
        #endregion

        #region Order
        FNOODResponse addEntitlement(Transaction transaction, FNOODEntitlement entitlement)
        {
            if (String.IsNullOrWhiteSpace(entitlement.EntitlementId))
            {
                return responseManager.createFailureResponse("A valid entitlement id must be specified", RegistrationResultCode.Error9999);
            }

            if (entitlement.Lines == null || entitlement.Lines.Length == 0)
            {
                return responseManager.createFailureResponse("At least one line item must be specified", RegistrationResultCode.Error9999);
            }

            // JPS default Entitlement_Date to TODAY 
            if (entitlement.OrderDate == null)
            {
                entitlement.OrderDate = DateTime.Today;

                transaction.append("no order date specifed - defaulting to today", entitlement.OrderDate);
            }

            var attributes = entitlement.Lines.
                Where(x => x.UDF != null).
                Select(y => y.UDF);

            if (attributes != null && attributes.Count() > 0)
            {
                var generator = new ResponseGenerator
                {
                    Status = FNOODResponseType.FAILURE,
                    Reason = "Entitlement Line level custom atributes are not supported",
                    Error = RegistrationResultCode.Error9999
                };

                foreach (var item in attributes)
                {
                    foreach (var udf in item)
                    {
                        generator.Cargo[udf.Code] = udf.Value;
                    }
                }
                return generator.Response;
            }

            var services = new WebServices();

            var response = services.createUpdateEntitlement(transaction, entitlement, true);

            if (response.statusInfo.status != EntitlementOrderService.StatusType.SUCCESS)
            {
                return transaction.complete(responseManager.createFailureResponse(response));
            }

            if (entitlement.Recipients != null && entitlement.Recipients.Length > 0)
            {
                var emailResponse = services.emailEntitlement(transaction, response.responseData.First().entitlementId, entitlement.Recipients);
                if (emailResponse.statusInfo.status != EntitlementOrderService.StatusType.SUCCESS)
                {
                    return transaction.complete(responseManager.createFailureResponse(emailResponse));
                }
            }

            return transaction.complete(new FNOODResponse { Status = FNOODResponseType.SUCCESS });
        }

        [WebMethod]
        public FNOODResponse DummyAddOrder(
            string accountId, string invoiceId, string purchaseOrderId, DateTime invoiceDate, DateTime orderDate,
            DateTime effectiveDate, DateTime expirationDate, long lineNumber, int quantity, string sku)
        {
            var order = new FNOODOrder
            {
                AccountId = accountId,
                InvoiceId = invoiceId,
                PurchaseOrderId = purchaseOrderId,
                InvoiceDate = invoiceDate,
                OrderDate = orderDate,
                Lines = new FNODDOrderLine[]
                {
                    new FNODDOrderLine
                    {
                        EffectiveDate = effectiveDate,
                        ExpirationDate = expirationDate,
                        LineNumber = lineNumber,
                        Quantity = quantity,
                        SKU = sku
                    }
                }
            };

            return AddOrder(order);
        }

        [WebMethod]
        public FNOODResponse AddOrder(FNOODOrder order)
        {
            var transaction = new Transaction(MethodBase.GetCurrentMethod(), order);
            try
            {
                return addEntitlement(transaction, new FNOODEntitlement
                {
                    AccountId = order.AccountId,
                    InvoiceDate = order.InvoiceDate,
                    InvoiceId = order.InvoiceId,
                    Lines = order.Lines,
                    OrderDate = order.OrderDate,
                    PurchaseOrderId = order.PurchaseOrderId,
                    Recipients = order.Recipients,
                    /*
                     * apply specific rule that the entitlement id should be equal to the invoice id
                     */
                    EntitlementId = order.InvoiceId
                });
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
        public FNOODResponse AddEntitlement(FNOODEntitlement order)
        {
            var transaction = new Transaction(MethodBase.GetCurrentMethod(), order);
            try
            {
                return addEntitlement(transaction, order);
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
