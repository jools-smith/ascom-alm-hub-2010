using System;
using System.Collections.Generic;

namespace AscomEntitlementHub {
  public interface IQueue {
    void post(ILabel label, Object cargo);

    List<String> getMessageLabels();

    String getMessage(String id);

    Dictionary<String, String> purgeMessages(DateTime threshold);

    Boolean archiveEnabled();
  }
}