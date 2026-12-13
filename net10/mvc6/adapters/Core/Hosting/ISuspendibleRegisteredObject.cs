// From the 4.8 reference source (Hosting/ISuspendibleRegisteredObject.cs). 4.8 called Suspend when IIS suspended an idle
// worker process (and the returned Action when it resumed it); no host on .NET 10 suspends the process, so it is never called.
#nullable disable

namespace System.Web.Hosting {
    public interface ISuspendibleRegisteredObject : IRegisteredObject {
        // Returns the callback to run when the process resumes.
        Action Suspend();
    }
}
