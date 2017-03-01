using System;
using System.Collections.Generic;
using System.Configuration;
using System.Linq;
using System.Reflection;
using System.Web.Services;
using AscomEntitlementHub.Interface;
using Newtonsoft.Json;

namespace AscomEntitlementHub
{
    /// <summary>
    /// Summary description for AscomDiagnosticServiceV1
    /// </summary>
    [WebService(Namespace = "http://ascomfnood.com/")]
    [WebServiceBinding(ConformsTo = WsiProfiles.BasicProfile1_1)]
    [System.ComponentModel.ToolboxItem(false)]
    [System.Web.Script.Services.ScriptService]
    public class AscomHubDiagnosticServiceV1 : AscomHubDiagnosticService
    {
        public class MessageQueueDetails
        {
            public QueueType Type { get; set; }
            public List<String> Labels { get; set; }
        }

        [WebMethod]
        public List<MessageQueueDetails> ListMessages()
        {
            var details = new List<MessageQueueDetails>();

            foreach (var type in Enum.GetValues(typeof(QueueType)).Cast<QueueType>())
            {
                details.Add(new MessageQueueDetails
                {
                    Type = type,
                    Labels = Global.Queues.GetMessageLabels(type)
                });
            }

            return details;
        }


        [WebMethod]
        public String PeekMessage(String label)
        {
            var transaction = new Transaction(MethodBase.GetCurrentMethod());
            try
            {
                return transaction.complete(Global.Queues.getMessage(label));
            }
            catch (Exception e)
            {
                transaction.append("exception", e);

                return transaction.complete<String>(e.Message);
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
        public HubConfiguration GetHubConfigurationRaw()
        {
            var transaction = new Transaction(MethodBase.GetCurrentMethod());
            try
            {
                var settings = new List<HubSetting>();

                var hidden = Global.Settings.HiddenKeys;

                var keys = ConfigurationManager.AppSettings.AllKeys.Clone() as String[];

                Array.Sort<String>(keys);

                foreach (var key in keys)
                {
                    settings.Add(new HubSetting
                    {
                        Key = key,
                        Value = hidden.Contains(key) ? "********" : ConfigurationManager.AppSettings[key]
                    });
                }

                return transaction.complete(new HubConfiguration { Settings = settings.ToArray() });
            }
            catch (Exception e)
            {
                transaction.append("exception", e);

                return transaction.complete<HubConfiguration>(null);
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
        public HubData2 GetHubInformation2()
        {
            var transaction = new Transaction(MethodBase.GetCurrentMethod());
            try
            {
                var assembly = Assembly.GetExecutingAssembly();

                var info = new HubData2
                {
                    FullName = assembly.FullName,
                    Title = "?",
                    Product = "?",
                    Copyright = "?",
                    Company = "?",
                    Description = "?",
                    Info = new HubData2.VersionInfo
                    {
                        Major = assembly.GetName().Version.Major,
                        Minor = assembly.GetName().Version.Minor,
                        Build = assembly.GetName().Version.Build,
                        MinorRevision = assembly.GetName().Version.MinorRevision,
                        MajorRevision = assembly.GetName().Version.MajorRevision
                    }
                };

                var att = assembly.GetCustomAttributes(typeof(AssemblyTitleAttribute), false);
                if (att != null && att.Length > 0)
                {
                    info.Title = (att[0] as AssemblyTitleAttribute).Title;
                }

                att = assembly.GetCustomAttributes(typeof(AssemblyProductAttribute), false);
                if (att != null && att.Length > 0)
                {
                    info.Product = (att[0] as AssemblyProductAttribute).Product;
                }

                att = assembly.GetCustomAttributes(typeof(AssemblyDescriptionAttribute), false);
                if (att != null && att.Length > 0)
                {
                    info.Description = (att[0] as AssemblyDescriptionAttribute).Description;
                }

                att = assembly.GetCustomAttributes(typeof(AssemblyCompanyAttribute), false);
                if (att != null && att.Length > 0)
                {
                    info.Company = (att[0] as AssemblyCompanyAttribute).Company;
                }

                att = assembly.GetCustomAttributes(typeof(AssemblyCopyrightAttribute), false);
                if (att != null && att.Length > 0)
                {
                    info.Copyright = (att[0] as AssemblyCopyrightAttribute).Copyright;
                }

                return transaction.complete(info);
            }
            catch (Exception e)
            {
                transaction.append("exception", e);

                return transaction.complete<HubData2>(null);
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
        public List<String> ArchiveMesssages()
        {
            var transaction = new Transaction(MethodBase.GetCurrentMethod());
            try
            {
                return transaction.complete(Global.Queues.purgeAllQueues(Global.Settings.MessageArchiveThreshold));
            }
            catch (Exception e)
            {
                transaction.append("exception", e);

                return transaction.complete<List<String>>(null);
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
