// The API of 4.8's IRegiisUtility and RegiisUtility (Management/regiisutil.cs), the COM helper aspnet_regiis.exe used to
// register System.Web, encrypt configuration sections and remove the browser capabilities assembly. aspnet_regiis and its
// native side do not exist on .NET 10: every method throws PlatformNotSupportedException.
#nullable disable

namespace System.Web.Management {
    using System.Runtime.InteropServices;

    [ComImport, Guid("c84f668a-cc3f-11d7-b79e-505054503030"), System.Runtime.InteropServices.InterfaceTypeAttribute(System.Runtime.InteropServices.ComInterfaceType.InterfaceIsIUnknown)]
    public interface IRegiisUtility {

        void ProtectedConfigAction(long actionToPerform,
            [In, MarshalAs(UnmanagedType.LPWStr)] string firstArgument,
            [In, MarshalAs(UnmanagedType.LPWStr)] string secondArgument,
            [In, MarshalAs(UnmanagedType.LPWStr)] string providerName,
            [In, MarshalAs(UnmanagedType.LPWStr)] string appPath,
            [In, MarshalAs(UnmanagedType.LPWStr)] string site,
            [In, MarshalAs(UnmanagedType.LPWStr)] string cspOrLocation,
            int keySize,
            out IntPtr exception);

        void RegisterSystemWebAssembly(int doReg, out IntPtr exception);

        void RegisterAsnetMmcAssembly(int doReg, [In, MarshalAs(UnmanagedType.LPWStr)] string assemblyName, [In, MarshalAs(UnmanagedType.LPWStr)] string binaryDirectory, out IntPtr exception);

        void RemoveBrowserCaps(out IntPtr exception);
    }

    public sealed class RegiisUtility : IRegiisUtility {
        internal const string NotSupportedMessage =
            "RegiisUtility is not supported on .NET: it serves aspnet_regiis.exe of the .NET Framework, which does not exist here.";

        public void RegisterSystemWebAssembly(int doReg, out IntPtr exception) {
            exception = IntPtr.Zero;
            throw new PlatformNotSupportedException(NotSupportedMessage);
        }

        public void RegisterAsnetMmcAssembly(int doReg, string typeName, string binaryDirectory, out IntPtr exception) {
            exception = IntPtr.Zero;
            throw new PlatformNotSupportedException(NotSupportedMessage);
        }

        public void ProtectedConfigAction(long options, string firstArgument, string secondArgument, string providerName, string appPath, string site, string cspOrLocation, int keySize, out IntPtr exception) {
            exception = IntPtr.Zero;
            throw new PlatformNotSupportedException(NotSupportedMessage);
        }

        public void RemoveBrowserCaps(out IntPtr exception) {
            exception = IntPtr.Zero;
            throw new PlatformNotSupportedException(NotSupportedMessage);
        }
    }
}
