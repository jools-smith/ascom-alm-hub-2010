using System;
using System.Collections.Generic;

namespace AscomEntitlementHub {
public partial class AscomHubDiagnosticServiceV1 {
    public class MessageQueueDetails {
      public QueueType Type { get; set; }
      public List<String> Labels { get; set; }
    }
  }
}
