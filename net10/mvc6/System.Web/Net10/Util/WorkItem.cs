// 4.8's System.Web.Util helpers. WorkItem.Post queues the callback on the thread pool (4.8 used the ASP.NET/CLR thread pool
// the same way). Transactions ran a callback in a COM+ (System.EnterpriseServices) transaction; its two InvokeTransacted
// overloads take System.EnterpriseServices.TransactionOption, which .NET 10 doesn't have, so they can't be declared and only the
// type is here. IWebPropertyAccessor is the interface 4.8's compiled pages used for fast property access.
#nullable disable
using System.Threading;

namespace System.Web.Util {
  public delegate void WorkItemCallback();

  public class WorkItem {
    public WorkItem() { }

    public static void Post(WorkItemCallback callback) {
      ArgumentNullException.ThrowIfNull(callback);
      ThreadPool.QueueUserWorkItem(static cb => ((WorkItemCallback)cb)(), callback);
    }
  }

  public delegate void TransactedCallback();

  public class Transactions {
    public Transactions() { }
  }

  public interface IWebPropertyAccessor {
    object GetProperty(object target);
    void SetProperty(object target, object value);
  }
}
