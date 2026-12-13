// 4.8's System.Web.IPartitionResolver (PartitionResolver.cs): picks the state server or SQL connection string for a session id
// (<sessionState partitionResolverType>). The out-of-process StateServer / SQLServer session modes are served by the adapters'
// session here, which does not partition, so only the interface is provided for code that implements it.
#nullable disable
namespace System.Web {
  public interface IPartitionResolver {
    void Initialize();

    string ResolvePartition(object key);
  }
}
