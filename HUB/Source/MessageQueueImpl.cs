using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;
using System.Messaging;
          
namespace AscomEntitlementHub
{
    public class DebugQueueImpl : IQueue
    {
        public String Directory { get; set; }
        public String Filename { get; set; }
        public Boolean Indented { get; set; }
        public Boolean ArchiveEnabled { get; set; }

        JsonSerializerSettings jsonSettings = new JsonSerializerSettings
        {
            NullValueHandling = Global.Settings.DumpIgnoreNulls? NullValueHandling.Ignore : NullValueHandling.Include,
            Formatting = Global.Settings.DumpIndented ? Formatting.Indented : Formatting.None,
            DateFormatHandling = DateFormatHandling.IsoDateFormat
        };

        public void post(ILabel ilabel, object cargo)
        {
            if (!System.IO.Directory.Exists(Directory))
            {
                var dir = System.IO.Directory.CreateDirectory(Directory);

                Global.Queues.post(QueueType.DEBUG, new Label("Dump directory created - " + Directory), dir);
            }

            var path = Path.Combine(
                Directory,
                DateTime.Now.ToString(@"yyyy-MM-dd-") + Filename);

            using (var writer = File.AppendText(path))
            {
                writer.WriteLine(@"{0}", Global.serialize(ilabel.make(), Formatting.None));

                writer.WriteLine(@"{0}", Global.serialize(cargo, jsonSettings));
            }
        }

        public List<String> getMessageLabels()
        {
            return new List<String>();
        }
        public String getMessage(String id)
        {
            return null;
        }
        public Dictionary<String, String> purgeMessages(DateTime threshold)
        {
            return new Dictionary<String, String>();
        }
        public bool archiveEnabled()
        {
            return false;
        }
    }

    public class MessageQueueImpl : IQueue
    {
        //static AccessControlList ACL = new AccessControlList();
        static MessageQueueAccessControlEntry MQACE;

        public String Uri { get; internal set; }
        public String Name { get; internal set; }
        public String Label { get; internal set; }
        public Boolean ArchiveEnabled { get; internal set; }

        JsonSerializerSettings jsonSettings = new JsonSerializerSettings
        {
            NullValueHandling = Global.Settings.MessageIgnoreNulls ? NullValueHandling.Ignore : NullValueHandling.Include,
            Formatting = Global.Settings.MessageIndented ? Formatting.Indented : Formatting.None,
            DateFormatHandling = DateFormatHandling.IsoDateFormat
        };

        MessageQueue m_queue;

        static MessageQueueImpl()
        {
            var everyone = new Trustee("Everyone");
            
            //ACL.Add(new AccessControlEntry(everyone, GenericAccessRights.All, StandardAccessRights.All, AccessControlEntryType.Set));

            MQACE = new MessageQueueAccessControlEntry(everyone, MessageQueueAccessRights.FullControl, AccessControlEntryType.Set);
        }

        public void initialize()
        {
            // create message queue
            if (!MessageQueue.Exists(Uri))
            {
                using (var q = MessageQueue.Create(Uri, false))
                {
                    q.Label = Label;
                    q.QueueName = Name;

                    q.Close();
                }
            }

            m_queue = new MessageQueue(Uri);
            //queue.SetPermissions(ACL);
            m_queue.SetPermissions(MQACE);

            m_queue.Formatter = new XmlMessageFormatter(new Type[]
            {
                typeof(String),
                typeof(string)
            });
        }

        public void terminate()
        {
            m_queue.Dispose();
        }

        public void post(ILabel label, Object cargo)
        {
            var message = new Message
            {
                Body = Global.serialize(cargo, jsonSettings),
                Label = label.make(),
                AttachSenderId = true,
                Priority = MessagePriority.Normal,
                Recoverable = true,
                UseDeadLetterQueue = true
            };

            m_queue.Send(message); 
        }

        public List<String> getMessageLabels()
        {
            var response = new List<String>();

            if (m_queue != null)
            {
                var enumerator = m_queue.GetMessageEnumerator2();

                while (enumerator.MoveNext())
                {
                    response.Add(enumerator.Current.Label);
                }
            }

            return response;
        }

        public String getMessage(String label)
        {
            if (m_queue != null)
            {
                m_queue.MessageReadPropertyFilter = new MessagePropertyFilter
                {
                    Body = true,
                    Label = true
                };

                using (var enumerator = m_queue.GetMessageEnumerator2())
                {
                    enumerator.Reset();

                    while (enumerator.MoveNext())
                    {
                        if (String.Compare(enumerator.Current.Label, label, StringComparison.CurrentCulture) == 0)
                        {
                            return enumerator.Current.Body.ToString();
                        }
                    }
                }
            }
            return null;
        }

        public Dictionary<String, String> purgeMessages(DateTime threshold)
        {
            var purgedMessages = new Dictionary<String, String>();

            if (m_queue != null)
            {
                var date = threshold.ToString("yyyy-MM-dd");

                m_queue.MessageReadPropertyFilter = new MessagePropertyFilter
                {
                    Body = true,
                    Id = true,
                    Label = true
                };

                var purgees = new List<String>();

                using (var enumerator = m_queue.GetMessageEnumerator2())
                {
                    enumerator.Reset();

                    while (enumerator.MoveNext())
                    {
                        if (String.Compare(enumerator.Current.Label, date, StringComparison.InvariantCulture) < 0)
                        {
                            purgees.Add(enumerator.Current.Id);
                        }
                    }
                }

                foreach(var id in purgees)
                {
                    var message = m_queue.ReceiveById(id);

                    purgedMessages[message.Label] = message.Body.ToString();
                }

            }
            return purgedMessages;
        }

        public bool archiveEnabled()
        {
            return ArchiveEnabled;
        }
    }
}