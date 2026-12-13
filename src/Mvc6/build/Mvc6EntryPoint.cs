// Added by the Mvc6 package: the application's entry point, which starts it the way IIS started it on .NET Framework.
// To write your own Main (and call Mvc6.Hosting.Mvc6Application.Run from it), add a Program.cs or set <Mvc6GenerateEntryPoint>false</Mvc6GenerateEntryPoint>.
internal static class Mvc6EntryPoint
{
    private static void Main(string[] args) => Mvc6.Hosting.Mvc6Application.Run(args);
}
