using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace AscomEntitlementHub {

  public class QueueManager {
    readonly Object m_lock = new object();

    readonly Dictionary<QueueType, List<IQueue>> m_queues = new Dictionary<QueueType, List<IQueue>>();

    public int addQueue(QueueType key, IQueue endpoint) {
      lock (m_lock) {
        if (!m_queues.ContainsKey(key)) {
          m_queues[key] = new List<IQueue>();
        }
        m_queues[key].Add(endpoint);

        return m_queues.Count;
      }
    }

    public Boolean removeQueue(QueueType key) {
      lock (m_lock) {
        return m_queues.Remove(key);
      }
    }

    Boolean postAsync(QueueType key, ILabel label, Object cargo) {
      lock (m_lock) {
        if (m_queues.ContainsKey(key)) {
          foreach (var queue in m_queues[key]) {
            queue.post(label, cargo);
          }

          return true;
        }
        else {
          foreach (var queue in m_queues[QueueType.ERROR]) {
            queue.post(new Label("Invalid queue type"), new Object[] { key.GetType(), key, label, cargo });
          }

          return false;
        }
      }
    }

    public void post(QueueType key, ILabel label, Object cargo) {
      // only post DEBUG messages if Debug is enabled
      if (key != QueueType.DEBUG || Global.Settings.DebugEnabled) {
        Task.Factory.StartNew(() => {
          postAsync(key, label, cargo);
        });
      }
    }

    public List<QueueType> GetQueueTypes() {
      lock (m_lock) {
        return m_queues.Keys.ToList();
      }
    }

    public List<String> GetMessageLabels(QueueType key) {
      lock (m_lock) {
        //var response = new List<String>();

        //foreach (var queue in m_queues[key]) {
        //  var messages = queue.getMessageLabels();
        //  if (messages != null) {
        //    response.AddRange(messages);
        //  }
        //}
        //return response;
        return m_queues[key].SelectMany(q => q.getMessageLabels()).ToList();
      }
    }

    public String getMessage(String label) {
      lock (m_lock) {
        return m_queues.SelectMany(q => q.Value).Select(q => q.getMessage(label)).FirstOrDefault(m => m != null);

        //foreach (var queue in m_queues) {
        //  foreach (var q in queue.Value) {
        //    var content = q.getMessage(label);
        //    if (content != null) {
        //      return content;
        //    }
        //  }
        //}
      }
      //return null;
    }

    public List<String> purgeAllQueues(DateTime threshold) {
      var files = new List<String>();
      lock (m_lock) {
        foreach (var queue in m_queues) {
          var type = queue.Key.ToString().ToUpperInvariant();

          foreach (var q in queue.Value) {
            var purgedMessages = q.purgeMessages(threshold);
            if (q.archiveEnabled()) {
              foreach (var message in purgedMessages) {
                var archiveDirectory = Path.Combine(Global.Settings.MessageArchivePath, message.Key.Substring(0, 10));
                if (!System.IO.Directory.Exists(archiveDirectory)) {
                  var dir = System.IO.Directory.CreateDirectory(archiveDirectory);

                  Global.Queues.post(QueueType.DEBUG, new Label("Messsage archive directory created"), dir);
                }

                var filename = Path.Combine(archiveDirectory, message.Key.Replace(':', '-') + "." + type + ".json");

                using (var writer = File.CreateText(filename)) {
                  writer.WriteLine(@"{0}\n", message.Value);
                }

                files.Add(filename);
              }
            }
          }
        }
      }
      return files;
    }
  }
}