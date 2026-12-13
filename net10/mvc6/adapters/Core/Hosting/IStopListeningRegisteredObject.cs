// From the 4.8 reference source (Hosting/IStopListeningRegisteredObject.cs). As in 4.8, HostingEnvironment calls StopListening
// on every registered object that implements it when the application starts shutting down, before IRegisteredObject.Stop.
#nullable disable

namespace System.Web.Hosting {
    public interface IStopListeningRegisteredObject : IRegisteredObject {
        // Called when the application should stop listening for new requests (before Stop).
        void StopListening();
    }
}
