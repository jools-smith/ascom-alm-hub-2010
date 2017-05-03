using AscomEntitlementHub.Interface;
using System;
using System.Collections.Generic;
using System.Reflection;
                  
namespace AscomEntitlementHub
{
    public class TransactionElement
    {
        public String Action { get; private set; }
        public DateTime Time { get; private set; }
        public Double Elapse { get; private set; }
        public String Type { get; private set; }
        public Object Cargo { get; private set; }

        public TransactionElement(String action, Object cargo, Double elaspse)
        {
            Time = DateTime.Now;
            Action = action;
            if (cargo != null)
            {
                Cargo = cargo;
                Type = cargo.GetType().Name;
            }
            Elapse = elaspse;
        }
    }

    public class Transaction
    {
        public Dictionary<String, Object> Context = new Dictionary<String, Object>();
        public Guid Id { get; private set; }
        public DateTime Start { get; private set; }
        public DateTime Stop { get; private set; }
        public Double Elapse { get; private set; }
        public QueueType Endpoint { get; set; }
        public List<TransactionElement> Actions { get; private set; }

        private DateTime lastAppendTime;

        public Transaction()
        {
            Id = Guid.NewGuid();
            Start = lastAppendTime = DateTime.Now;
            Actions = new List<TransactionElement>();
        }

        public Transaction(MethodBase method, params object[] parameters) : this()
        {
            var mps = method.GetParameters();

            Context["context"] = method.Name;

            if (parameters != null && parameters.Length > 0)
            {
                int i = 0;
                foreach (var parameter in parameters)
                {
                    Context[mps[i++].Name] = parameter;
                }
            }

            Context["full-context"] = new string[] { method.Module.Name, method.DeclaringType.FullName, method.Name };
        }

        public Transaction append(String action, Object cargo)
        {
            var now = DateTime.Now;

            Actions.Add(new TransactionElement(action, cargo, (now - lastAppendTime).TotalSeconds));

            lastAppendTime = now;

            return this;
        }

        public FNOODResponse complete(FNOODResponse response)
        {
            append("complete", response);

            switch(response.Status)
            {
                case FNOODResponseType.SUCCESS:
                    Endpoint = QueueType.SUCCESS;
                    break;
                case FNOODResponseType.FAILURE:
                    Endpoint = QueueType.FAIL;
                    break;
                default:
                    Endpoint = QueueType.ERROR;
                    break;
            }

            return response;
        }

        public T complete<T>(T response)
        {
            append("complete", response);

            return response;
        }
        public void post()
        {
            Stop = DateTime.Now; //getTime();

            Elapse = (Stop - Start).TotalSeconds;
            Global.Queues.post(Endpoint, new Label(Start, Context["context"]), this);
        }

    }
}