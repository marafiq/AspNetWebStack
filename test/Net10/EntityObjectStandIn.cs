// System.Data.Entity (Entity Framework 4's ObjectContext types) does not exist on .NET 10.
// MVC's own tests use EntityObject only to check that its framework properties are hidden by
// the object templates; this stand-in carries the same attributes so that check still runs.
using System.ComponentModel;

namespace System.Data.Objects.DataClasses
{
    public abstract class EntityObject
    {
        [Browsable(false)] public object EntityKey { get; set; }
        [Browsable(false)] public object EntityState { get; }
    }
}
