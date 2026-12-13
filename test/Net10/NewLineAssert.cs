// MVC 5.3's tests expect Windows line endings ("\r\n") in generated HTML because the product writes
// Environment.NewLine / StringBuilder.AppendLine. On Windows .NET 10 the output is byte-for-byte the
// same; on Linux it is "\n". String comparisons therefore ignore the line-ending style off Windows.
namespace Microsoft.TestCommon
{
    public partial class Assert
    {
        public static new void Equal(string expected, string actual)
        {
            if (!System.OperatingSystem.IsWindows() && expected != null && actual != null)
            {
                expected = expected.Replace("\r\n", "\n");
                actual = actual.Replace("\r\n", "\n");
            }
            Xunit.Assert.Equal(expected, actual);
        }
    }
}
