using System;

namespace Microsoft.AspNetCore.SystemWebAdapters.Internal;

// 4.8's request collections (Form, QueryString, Headers, ServerVariables) answer by index and through Keys, and code
// copies them with new NameValueCollection(c) or Add(c), which reads GetKey(i)/GetValues(i). These collections read
// their values live from ASP.NET Core, so index access goes through AllKeys, and Keys is rebuilt from it on each use.
internal abstract class NoGetByIntNameValueCollection : HttpValueCollection
{
    private protected const string IndexErrorMessage = "ASP.NET Core doesn't support accessing items by index.";

    public override string? Get(int index) => Get(AllKeys[index]);

    public override string? GetKey(int index) => AllKeys[index];

    public override string[]? GetValues(int index) => GetValues(AllKeys[index]);

    public override KeysCollection Keys
    {
        get
        {
            var keys = AllKeys;
            var readOnly = IsReadOnly;
            IsReadOnly = false;
            try
            {
                BaseClear();
                foreach (var key in keys)
                {
                    BaseAdd(key, null);
                }
            }
            finally
            {
                IsReadOnly = readOnly;
            }

            return base.Keys;
        }
    }
}
