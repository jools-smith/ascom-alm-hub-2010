
using AscomEntitlementHub.Interface;
using System.Collections.Generic;
using System;
                   
namespace AscomEntitlementHub
{
    public class ResponseGenerator
    {
        public FNOODResponseType Status { private get; set; }
        public String Reason { private get; set; }
        public Dictionary<String, Object> Cargo { get; private set; }
        public RegistrationResultCode?Error { private get; set; }
        public FNOODResponse Response
        {
            get
            {
                if (null != Error)
                {
                    Cargo["Error"] = ((int)Error).ToString();
                }

                var response = new FNOODResponse
                {
                    Status = this.Status,
                    Reason = this.Reason
                };

                if (Cargo.Count > 0)
                {
                    var cargo = new List<FNOODCargo>();

                    foreach (var element in Cargo)
                    {
                        cargo.Add(new FNOODCargo
                        {
                            Key = element.Key,
                            Value = element.Value == null ? null : element.Value.ToString()
                        });
                    }
                    response.Cargo = cargo.ToArray();
                }
                return response;
            }
        }

        public ResponseGenerator()
        {
            Cargo = new Dictionary<String, Object>();
            Error =  null;
        }
    }
}