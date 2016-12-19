using System;
using System.Collections.Generic;
using System.Configuration;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Web;
using System.Web.Security;
using System.Web.SessionState;
using AscomEntitlementHub.Interface;
using Newtonsoft.Json;

namespace AscomEntitlementHub
{
    public class Global : System.Web.HttpApplication
    {
        //public class AppDetails
        //{
        //    public String Method { get; set; }
        //    public Object Sender { get; set; }
        //    public Object Args { get; set; }
        //}

        //public class AppStartDetails : AppDetails
        //{
        //    static UInt64 s_startCount = 0;

        //    public readonly UInt64 Count = ++s_startCount;
        //}

        public static readonly HubSettings Settings = new HubSettings
        {
        };

        public static readonly CryptAES Crypto = new CryptAES
        {
        };
        public static readonly QueueManager Queues = new QueueManager
        {
        };
        public static readonly Dictionary<String, String> UdfNames = new Dictionary<String, String>();
        public static readonly Dictionary<String, UDF_Type> UdfTypes = new Dictionary<String, UDF_Type>();

        public static string serialize(object obj, Newtonsoft.Json.Formatting format)
        {
            try
            {
                return JsonConvert.SerializeObject(obj, format);
            }
            catch (Exception)
            {
                return "";
            }
            finally
            {
            }
        }

        public static string serialize(object obj, Newtonsoft.Json.JsonSerializerSettings settings)
        {
            try
            {
                return JsonConvert.SerializeObject(obj, settings);
            }
            catch (Exception)
            {
                return "";
            }
            finally
            {
            }
        }

        static Global()
        {
            var transaction = new Transaction(MethodBase.GetCurrentMethod());
            try
            {
                foreach (var eval in Enum.GetValues(typeof(QueueType)).Cast<QueueType>())
                {
                    var item = Settings.MessageQueueDetails(eval);
                    var queue = new MessageQueueImpl
                    {
                        Uri = item.Item1,
                        Name = item.Item2,
                        Label = item.Item3,
                        ArchiveEnabled = item.Item4
                    };
                    queue.initialize();
                    Queues.addQueue(eval, queue);
                    if (Settings.DumpEnabled)
                    {
                        Queues.addQueue(eval, new DebugQueueImpl
                        {
                            Directory = Settings.DumpPath,
                            Filename = Settings.DumpFilename,
                            Indented = Settings.DumpIndented
                        });
                    }
                }   

                var types = new Dictionary<String, UDF_Type>();
                types["bool"] = UDF_Type.Boolean;
                types["boolean"] = UDF_Type.Boolean;
                types["string"] = UDF_Type.Text;
                types["text"] = UDF_Type.Text;
                types["int"] = UDF_Type.Integer;
                types["integer"] = UDF_Type.Integer;
                types["number"] = UDF_Type.Integer;
                types["date"] = UDF_Type.Date;
                var udfs = ConfigurationManager.
                    AppSettings.
                    AllKeys.
                    Where(x => x.StartsWith("udf.", StringComparison.InvariantCultureIgnoreCase)).
                    Where(x => x.EndsWith(".code", StringComparison.InvariantCultureIgnoreCase));
                foreach (var code in udfs)
                {
                    var key = ConfigurationManager.AppSettings[code];
                    UdfNames[key] = ConfigurationManager.AppSettings[code.Replace(".code", ".name")];
                    UdfTypes[key] = types[ConfigurationManager.AppSettings[code.Replace(".code", ".type")].ToLowerInvariant()];
                }

                transaction.append("UDF Names", UdfNames);
                transaction.append("UDF Types", UdfTypes);
            }
            catch (Exception e)
            {
                transaction.append("exception", e);
            }
            finally
            {
                try
                {
                    transaction.Endpoint = QueueType.DEBUG;
                    transaction.post();
                }
                catch (Exception e)
                {
                    Global.Queues.post(QueueType.ERROR, new Label(MethodBase.GetCurrentMethod().Name), e);
                }
            }
        }

        CancellationTokenSource m_cancellationTokenSource = null;

        Task m_purgeMessageQueues = null;

        void PurgeMessageQueuesTask()
        {
            UInt64 loopCount = 0;
            TimeSpan wait = new TimeSpan(0, 2, 0);
            do
            {
                var trans = new Transaction(MethodBase.GetCurrentMethod());
                try
                {
                    trans.append("Loop", loopCount);
                    trans.append("Thread", Thread.CurrentThread);
                    trans.append("Token", m_cancellationTokenSource);
                    trans.append("Wait", wait);

                    Thread.Sleep(wait);

                    var purged = Queues.purgeAllQueues(Settings.MessageArchiveThreshold);

                    trans.append("Purged messages", purged);

                    wait = DateTime.Today.AddHours(24.1).Subtract(DateTime.Now);
                    trans.append("Next wait", wait);
                }
                catch (Exception e)
                {
                    trans.append("exception", e);
                }
                finally
                {
                    try
                    {
                        trans.Endpoint = QueueType.DEBUG;
                        trans.post();
                    }
                    catch (Exception e)
                    {
                        Global.Queues.post(QueueType.ERROR, new Label(MethodBase.GetCurrentMethod().Name), e);
                    }
                }
            }
            while (!m_cancellationTokenSource.IsCancellationRequested);
        }

        protected void Application_Start(object sender, EventArgs args)
        {
            var transaction = new Transaction(MethodBase.GetCurrentMethod());
            try
            {
                m_cancellationTokenSource = new CancellationTokenSource();
                transaction.append("Token", m_cancellationTokenSource);

                m_purgeMessageQueues = new Task(PurgeMessageQueuesTask, m_cancellationTokenSource.Token);
                transaction.append("Task", m_purgeMessageQueues);

                // start the message purge task...
                m_purgeMessageQueues.Start();
            }
            catch (Exception e)
            {
                transaction.append("exception", e);
            }
            finally
            {
                try
                {
                    transaction.Endpoint = QueueType.DEBUG;
                    transaction.post();
                }
                catch (Exception e)
                {
                    Global.Queues.post(QueueType.ERROR, new Label(MethodBase.GetCurrentMethod().Name), e);
                }
            }
        }

        protected void Application_Error(Object sender, EventArgs args)
        {
            //Queues.post(QueueType.ERROR, new Label("Application Error"), Thread.CurrentThread);
        }

        protected void Application_End(Object sender, EventArgs args)
        {
            var transaction = new Transaction(MethodBase.GetCurrentMethod());
            try
            {
                m_cancellationTokenSource.Cancel();
            }
            catch (Exception e)
            {
                transaction.append("exception", e);
            }
            finally
            {
                try
                {
                    transaction.Endpoint = QueueType.DEBUG;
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