// A read-only copy of Request.Form or Request.QueryString that runs request validation on each value as it is read,
// as 4.8's HttpValueCollection did with granular validation.
#nullable disable
using System.Collections.Specialized;

namespace System.Web
{
    internal sealed class ValidatingNameValueCollection : NameValueCollection
    {
        private readonly HttpRequest _request;
        private readonly int _source;

        public ValidatingNameValueCollection(NameValueCollection raw, HttpRequest request, int source)
            : base(StringComparer.OrdinalIgnoreCase)
        {
            _request = request;
            _source = source;
            foreach (var key in raw.AllKeys)
            {
                var values = raw.GetValues(key);
                if (values is null || values.Length == 0)
                {
                    base.Add(key, null);
                }
                else
                {
                    foreach (var v in values) base.Add(key, v);
                }
            }
            IsReadOnly = true;
        }

        private void Check(string key, string value)
        {
            if (value != null)
            {
                HttpRequest.ValueValidator?.Invoke(_request, value, key, _source);
            }
        }

        public override string Get(string name)
        {
            var v = base.Get(name);
            Check(name, v);
            return v;
        }

        public override string Get(int index)
        {
            var v = base.Get(index);
            Check(GetKey(index), v);
            return v;
        }

        public override string[] GetValues(string name)
        {
            var v = base.GetValues(name);
            if (v != null) foreach (var s in v) Check(name, s);
            return v;
        }

        public override string[] GetValues(int index)
        {
            var v = base.GetValues(index);
            if (v != null) foreach (var s in v) Check(GetKey(index), s);
            return v;
        }
    }
}
