using System;

//TODO: consider adding a label type to support categorization and better searching in the queues
namespace AscomEntitlementHub {
  public class Label : ILabel {
    public DateTime Timestamp { get; private set; }
    public Object Text { get; private set; }

    public Label(Object label) {
      Timestamp = DateTime.Now;
      Text = label;
    }

    public Label(DateTime start, Object label) {
      Timestamp = start;
      Text = label;
    }

    public String make() {
      return Timestamp.ToString("yyyy-MM-dd HH:mm:ss.fff") + " " + Text.ToString();
    }
  }
}