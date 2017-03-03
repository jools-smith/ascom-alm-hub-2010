using System;
using System.Collections.Generic;
using System.Configuration;
using System.Reflection;
using System.Web.Services;
using AscomEntitlementHub.Interface;
using Newtonsoft.Json;

namespace AscomEntitlementHub
{
    /// <summary>
    /// Summary description for AscomHubDiagnosticService
    /// </summary>
    [WebService(Namespace = "http://ascomfnood.com/")]
    [WebServiceBinding(ConformsTo = WsiProfiles.BasicProfile1_1)]
    [System.ComponentModel.ToolboxItem(false)]
    [System.Web.Script.Services.ScriptService]
    public class AscomHubDiagnosticService : ServiceBase
    {
            
        [WebMethod]
        public HubConfiguration GetHubConfiguration()
        {
            var transaction = new Transaction(MethodBase.GetCurrentMethod());
            try
            {
                var settings = new List<HubSetting>();

                settings.Add(new HubSetting { Key = "ZuluTime", Value = Global.Settings.ZuluTime });
                settings.Add(new HubSetting { Key = "FnoHost", Value = Global.Settings.FnoHost });
                settings.Add(new HubSetting { Key = "FnoPort", Value = Global.Settings.FnoPort });
                settings.Add(new HubSetting { Key = "FnoDomain", Value = Global.Settings.FnoDomain });
                settings.Add(new HubSetting { Key = "FnoUseSsl", Value = Global.Settings.FnoUseSsl.ToString() });
                settings.Add(new HubSetting { Key = "UserId", Value = Global.Settings.UserId });
                settings.Add(new HubSetting { Key = "GetAvailableServersIncludeSuborgs", Value = Global.Settings.GetAvailableServersIncludeSuborgs.ToString() });
                settings.Add(new HubSetting { Key = "GetAvailableServersUseFilter", Value = Global.Settings.GetAvailableServersUseFilter.ToString() });

                settings.Add(new HubSetting { Key = "DumpEnabled", Value = Global.Settings.DumpEnabled.ToString() });
                settings.Add(new HubSetting { Key = "DumpFilename", Value = Global.Settings.DumpFilename });
                settings.Add(new HubSetting { Key = "DumpIndented", Value = Global.Settings.DumpIndented.ToString() });
                settings.Add(new HubSetting { Key = "DumpPath", Value = Global.Settings.DumpPath });
                settings.Add(new HubSetting { Key = "DumpIgnoreNulls", Value = Global.Settings.DumpIgnoreNulls.ToString() });

                settings.Add(new HubSetting { Key = "DebugEnabled", Value = Global.Settings.DebugEnabled.ToString() });

                settings.Add(new HubSetting { Key = "FnePublisher", Value = Global.Settings.FnePublisher });

                settings.Add(new HubSetting { Key = "MessageIndented", Value = Global.Settings.MessageIndented.ToString() });
                settings.Add(new HubSetting { Key = "MessageIgnoreNulls", Value = Global.Settings.MessageIgnoreNulls.ToString() });
                settings.Add(new HubSetting { Key = "MessageArchivePath", Value = Global.Settings.MessageArchivePath.ToString() });
                settings.Add(new HubSetting { Key = "MessageArchiveThreshold", Value = Global.Settings.MessageArchiveThreshold.ToString() });

                settings.Add(new HubSetting { Key = "MemberPrivilegeDefault", Value = Global.Settings.MemberPrivilegeDefault });
                settings.Add(new HubSetting { Key = "MemberPrivilegeAdmin", Value = Global.Settings.MemberPrivilegeAdmin });
                settings.Add(new HubSetting { Key = "MemberPrivilegeDownload", Value = Global.Settings.MemberPrivilegeDownload });
                settings.Add(new HubSetting { Key = "MemberPrivilegeMoveHostDevice", Value = Global.Settings.MemberPrivilegeMoveHostDevice });
                settings.Add(new HubSetting { Key = "MemberPrivilegeTransferSplit", Value = Global.Settings.MemberPrivilegeTransferSplit });

                settings.Add(new HubSetting { Key = "Success - Queue URI", Value = ConfigurationManager.AppSettings["message.queue.success.uri"] });
                settings.Add(new HubSetting { Key = "Success - Queue Name", Value = ConfigurationManager.AppSettings["message.queue.success.name"] });
                settings.Add(new HubSetting { Key = "Success - Queue Label", Value = ConfigurationManager.AppSettings["message.queue.success.label"] });
                settings.Add(new HubSetting { Key = "Fail - Queue URI", Value = ConfigurationManager.AppSettings["message.queue.fail.uri"] });
                settings.Add(new HubSetting { Key = "Fail - Queue Name", Value = ConfigurationManager.AppSettings["message.queue.fail.name"] });
                settings.Add(new HubSetting { Key = "Fail - Queue Label", Value = ConfigurationManager.AppSettings["message.queue.fail.label"] });
                settings.Add(new HubSetting { Key = "Info - Queue URI", Value = ConfigurationManager.AppSettings["message.queue.info.uri"] });
                settings.Add(new HubSetting { Key = "Info - Queue Name", Value = ConfigurationManager.AppSettings["message.queue.info.name"] });
                settings.Add(new HubSetting { Key = "Info - Queue Label", Value = ConfigurationManager.AppSettings["message.queue.info.label"] });
                settings.Add(new HubSetting { Key = "Error - Queue URI", Value = ConfigurationManager.AppSettings["message.queue.error.uri"] });
                settings.Add(new HubSetting { Key = "Error - Queue Name", Value = ConfigurationManager.AppSettings["message.queue.error.name"] });
                settings.Add(new HubSetting { Key = "Error - Queue Label", Value = ConfigurationManager.AppSettings["message.queue.error.label"] });
                settings.Add(new HubSetting { Key = "Debug - Queue URI", Value = ConfigurationManager.AppSettings["message.queue.debug.uri"] });
                settings.Add(new HubSetting { Key = "Debug - Queue Name", Value = ConfigurationManager.AppSettings["message.queue.debug.name"] });
                settings.Add(new HubSetting { Key = "Debug - Queue Label", Value = ConfigurationManager.AppSettings["message.queue.debug.label"] });

                settings.Add(new HubSetting
                {
                    Key = "HiddenKeys",
                    Value = Global.serialize(Global.Settings.HiddenKeys, Formatting.None)
                });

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
        public HubData GetHubInformation()
        {
            var transaction = new Transaction(MethodBase.GetCurrentMethod());
            try
            {
                var assembly = Assembly.GetExecutingAssembly();

                var info = new HubData
                {
                    Title = "?",
                    Product = "?",
                    Company = "?",
                    Description = "?",
                    VersionMajor = assembly.GetName().Version.Major,
                    VersionMajorRevision = assembly.GetName().Version.MajorRevision,
                    VersionMinor = assembly.GetName().Version.Minor,
                    VersionMinorRevision = assembly.GetName().Version.MinorRevision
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

                return transaction.complete(info);
            }
            catch (Exception e)
            {
                transaction.append("exception", e);

                return transaction.complete<HubData>(null);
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
