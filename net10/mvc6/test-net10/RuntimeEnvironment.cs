// .NET 10 version of the test helper: the 4.5+ behaviour is the only one there is.
namespace Microsoft.TestCommon
{
    public static class RuntimeEnvironment
    {
        public static bool IsVersion45Installed => true;
    }
}
