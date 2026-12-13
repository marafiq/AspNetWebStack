// 4.8's System.Web.UI.Pair (UI/Pair.cs): two objects, used by ConnectionStringsExpressionBuilder's parsed data.
#nullable disable
namespace System.Web.UI {
  [Serializable]
  public sealed class Pair {
    public object First;
    public object Second;

    public Pair() { }

    public Pair(object x, object y) {
      First = x;
      Second = y;
    }
  }
}
