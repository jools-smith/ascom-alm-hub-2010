using System;
using System.ServiceModel;
using System.ServiceModel.Channels;
using System.ServiceModel.Description;
using System.ServiceModel.Dispatcher;
using System.Text;
            
namespace FNO
{
    public class FlexnetAuthenticationInitializer
    {
        readonly HttpBasicPreAuthenticationEndpointBehavior behaviour;

        public string Host { get; internal set; }
        public int Port { get; internal set; }
        public string Scheme { get; internal set; }

        //public FlexnetAuthenticationInitializer(string host, int port, string domain, string username, string password, string scheme)
        public FlexnetAuthenticationInitializer(String domain, String username, String password)
        {
            behaviour = new HttpBasicPreAuthenticationEndpointBehavior(domain, username, password);
        }

        public void initialize(ClientCredentials clientCredentials, ServiceEndpoint endpoint)
        {
            clientCredentials.SupportInteractive = false;
            clientCredentials.UserName.UserName = "notused";
            clientCredentials.UserName.Password = "notused";
            endpoint.Behaviors.Add(behaviour);

            var uri = new UriBuilder(endpoint.Address.Uri);
            uri.Host = this.Host;
            uri.Port = this.Port;
            uri.Scheme = this.Scheme;
            endpoint.Address = new EndpointAddress(uri.Uri);
        }
    }

    class HttpBasicPreAuthenticationEndpointBehavior : IEndpointBehavior
    {
        private HttpBasicPreauthenticationMessageInspector inspector;
        public HttpBasicPreAuthenticationEndpointBehavior(string domain, string username, string password)
        {
            inspector = new HttpBasicPreauthenticationMessageInspector(domain, username, password);
        }

        public void AddBindingParameters(ServiceEndpoint endpoint, BindingParameterCollection bindingParameters)
        {
        }

        public void ApplyClientBehavior(ServiceEndpoint endpoint, ClientRuntime clientRuntime)
        {
            clientRuntime.MessageInspectors.Add((IClientMessageInspector)inspector);
        }

        public void ApplyDispatchBehavior(ServiceEndpoint endpoint, EndpointDispatcher endpointDispatcher)
        {
        }

        public void Validate(ServiceEndpoint endpoint)
        {
        }
    }

    public class HttpBasicPreauthenticationMessageInspector : IClientMessageInspector
    {
        private const string AUTHORISATION_HTTP_HEADER = "Authorization";

        private readonly string authorisation;

        public HttpBasicPreauthenticationMessageInspector(string domain, string username, string password)
        {
            this.authorisation = "Basic " + Convert.ToBase64String(Encoding.UTF8.GetBytes(username + "##" + domain + ":" + password));
        }

        public void AfterReceiveReply(ref System.ServiceModel.Channels.Message reply, object correlationState)
        {
        }

        public object BeforeSendRequest(ref System.ServiceModel.Channels.Message request, System.ServiceModel.IClientChannel channel)
        {
            HttpRequestMessageProperty httpRequestMessage;

            object httpRequestMessageObject;

            if (request.Properties.TryGetValue(HttpRequestMessageProperty.Name, out httpRequestMessageObject))
            {
                httpRequestMessage = httpRequestMessageObject as HttpRequestMessageProperty;

                if (string.IsNullOrEmpty(httpRequestMessage.Headers[AUTHORISATION_HTTP_HEADER]))
                {
                    httpRequestMessage.Headers[AUTHORISATION_HTTP_HEADER] = authorisation;
                }
            }
            else
            {
                httpRequestMessage = new HttpRequestMessageProperty();

                httpRequestMessage.Headers.Add(AUTHORISATION_HTTP_HEADER, authorisation);

                request.Properties.Add(HttpRequestMessageProperty.Name, httpRequestMessage);
            }
            return null;
        }
    }
    public class FlexnetOperations
    {
        readonly FlexnetAuthenticationInitializer m_fno;

        public Boolean SSL { get; private set; }

        public FlexnetOperations(string host, string port, string username, string password, string domain, bool ssl = false)
        {
            m_fno = new FlexnetAuthenticationInitializer(domain, username, password);

            m_fno.Host = host;
            m_fno.Port = Int32.Parse(port);
            if (ssl)
            {
                m_fno.Scheme = "https";
            }
            else
            {
                m_fno.Scheme = "http";
            }

            SSL = ssl;
        }

        public AscomEntitlementHub.ManageDeviceService.ManageDeviceServiceInterfaceV1Client getManageDeviceService()
        {
            var endpointName = "ManageDeviceService";
            if (SSL)
            {
                endpointName += "_Secure";
            }
            var service = new AscomEntitlementHub.ManageDeviceService.ManageDeviceServiceInterfaceV1Client(endpointName);

            m_fno.initialize(service.ClientCredentials, service.Endpoint);

            return service;
        }

        public AscomEntitlementHub.EntitlementOrderService.EntitlementOrderServiceInterfaceV1Client getEntitlementOrderService()
        {
            var endpointName = "EntitlementOrderService";
            if (SSL)
            {
                endpointName += "_Secure";
            }
            var service = new AscomEntitlementHub.EntitlementOrderService.EntitlementOrderServiceInterfaceV1Client(endpointName);

            m_fno.initialize(service.ClientCredentials, service.Endpoint);

            return service;
        }

        public AscomEntitlementHub.UserOrgHierarchyService.UserOrgHierarchyServiceInterfaceV1Client getUserOrgHierarchyService()
        {
            var endpointName = "UserOrgHierarchyService";
            if (SSL)
            {
                endpointName += "_Secure";
            }
            var service = new AscomEntitlementHub.UserOrgHierarchyService.UserOrgHierarchyServiceInterfaceV1Client(endpointName);

            m_fno.initialize(service.ClientCredentials, service.Endpoint);

            return service;
        }

        public AscomEntitlementHub.AuthenticationService.FlexnetAuthenticationV1Client getAuthenticationService()
        {
            var endpointName = "FlexnetAuthentication";
            if (SSL)
            {
                endpointName += "_Secure";
            }
            var service = new AscomEntitlementHub.AuthenticationService.FlexnetAuthenticationV1Client(endpointName);

            m_fno.initialize(service.ClientCredentials, service.Endpoint);

            return service;
        }
        public AscomEntitlementHub.ProductPackagingService.ProductPackagingServiceInterfaceV1Client getProductPackagingService()
        {
            var endpointName = "ProductPackagingService";
            if (SSL)
            {
                endpointName += "_Secure";
            }
            var service = new AscomEntitlementHub.ProductPackagingService.ProductPackagingServiceInterfaceV1Client(endpointName);

            m_fno.initialize(service.ClientCredentials, service.Endpoint);

            return service;
        }
    }
}