// Small System.Web 4.8 types that members of HttpContext, HttpRequest, HttpResponse and HttpSessionState use.
// They live here, beside those classes, and System.Web forwards them.
#nullable disable
using System.Collections;
using System.Collections.Specialized;
using System.IO;

namespace System.Web
{
    public enum HttpCookieMode { UseUri = 0, UseCookies = 1, AutoDetect = 2, UseDeviceProfile = 3 }

    public delegate string HttpResponseSubstitutionCallback(HttpContext context);

    public interface ITlsTokenBindingInfo
    {
        byte[] GetProvidedTokenBindingId();
        byte[] GetReferredTokenBindingId();
    }

    // <object runat="server" scope="Application|Session"> declarations in global.asax; ASP.NET Core apps have none, so it is empty.
    public sealed class HttpStaticObjectsCollection : ICollection
    {
        private readonly Hashtable _objects = new(StringComparer.OrdinalIgnoreCase);
        public HttpStaticObjectsCollection() { }
        public object this[string name] => _objects[name];
        public object GetObject(string name) => _objects[name];
        public int Count => _objects.Count;
        public IEnumerator GetEnumerator() => _objects.GetEnumerator();
        public void CopyTo(Array array, int index) { foreach (var o in this) array.SetValue(o, index++); }
        public object SyncRoot => this;
        public bool IsReadOnly => true;
        public bool IsSynchronized => false;
        public bool NeverAccessed => _objects.Count == 0;
        public void Serialize(BinaryWriter writer) => writer.Write(0);
        public static HttpStaticObjectsCollection Deserialize(BinaryReader reader) { reader.ReadInt32(); return new HttpStaticObjectsCollection(); }
    }

    public abstract class HttpStaticObjectsCollectionBase : ICollection
    {
        protected HttpStaticObjectsCollectionBase() { }
        public virtual object this[string name] => throw new NotImplementedException();
        public virtual object GetObject(string name) => throw new NotImplementedException();
        public virtual int Count => throw new NotImplementedException();
        public virtual IEnumerator GetEnumerator() => throw new NotImplementedException();
        public virtual void CopyTo(Array array, int index) => throw new NotImplementedException();
        public virtual object SyncRoot => throw new NotImplementedException();
        public virtual bool IsReadOnly => throw new NotImplementedException();
        public virtual bool IsSynchronized => throw new NotImplementedException();
        public virtual bool NeverAccessed => throw new NotImplementedException();
        public virtual void Serialize(BinaryWriter writer) => throw new NotImplementedException();
    }

    public class HttpStaticObjectsCollectionWrapper : HttpStaticObjectsCollectionBase
    {
        private readonly HttpStaticObjectsCollection _collection;
        public HttpStaticObjectsCollectionWrapper(HttpStaticObjectsCollection httpStaticObjectsCollection) => _collection = httpStaticObjectsCollection ?? throw new ArgumentNullException(nameof(httpStaticObjectsCollection));
        public override object this[string name] => _collection[name];
        public override object GetObject(string name) => _collection.GetObject(name);
        public override int Count => _collection.Count;
        public override IEnumerator GetEnumerator() => _collection.GetEnumerator();
        public override void CopyTo(Array array, int index) => _collection.CopyTo(array, index);
        public override object SyncRoot => _collection.SyncRoot;
        public override bool IsReadOnly => _collection.IsReadOnly;
        public override bool IsSynchronized => _collection.IsSynchronized;
        public override bool NeverAccessed => _collection.NeverAccessed;
        public override void Serialize(BinaryWriter writer) => _collection.Serialize(writer);
    }

    // Request.ClientCertificate: the TLS client certificate ASP.NET Core received, in 4.8's shape.
    public class HttpClientCertificate : NameValueCollection
    {
        private readonly System.Security.Cryptography.X509Certificates.X509Certificate2 _cert;
        internal HttpClientCertificate(System.Security.Cryptography.X509Certificates.X509Certificate2 cert, bool isSecure)
        {
            _cert = cert;
            IsPresent = cert != null;
            if (cert != null)
            {
                Certificate = cert.RawData; BinaryIssuer = cert.IssuerName.RawData; PublicKey = cert.GetPublicKey();
                Issuer = cert.Issuer; Subject = cert.Subject; SerialNumber = cert.SerialNumber;
                ValidFrom = cert.NotBefore; ValidUntil = cert.NotAfter; KeySize = cert.PublicKey.Key?.KeySize ?? 0;
                IsValid = DateTime.Now >= ValidFrom && DateTime.Now <= ValidUntil;
                Add("ISSUER", Issuer); Add("SUBJECT", Subject); Add("SERIALNUMBER", SerialNumber);
            }
            Flags = IsPresent ? 1 : 0;
            SecretKeySize = isSecure ? 256 : 0;
        }
        public override string Get(string field) => field == null ? string.Empty : base.Get(field.ToUpperInvariant()) ?? string.Empty;
        public string Cookie { get; } = string.Empty;
        public byte[] Certificate { get; } = Array.Empty<byte>();
        public int Flags { get; }
        public bool IsPresent { get; }
        public bool IsValid { get; } = true;
        public int KeySize { get; }
        public int SecretKeySize { get; }
        public string Issuer { get; } = string.Empty;
        public string ServerIssuer { get; } = string.Empty;
        public string Subject { get; } = string.Empty;
        public string ServerSubject { get; } = string.Empty;
        public string SerialNumber { get; } = string.Empty;
        public DateTime ValidFrom { get; } = DateTime.Now;
        public DateTime ValidUntil { get; } = DateTime.Now;
        public int CertEncoding { get; }
        public byte[] PublicKey { get; } = Array.Empty<byte>();
        public byte[] BinaryIssuer { get; } = Array.Empty<byte>();
    }
}

namespace System.Web.Configuration
{
    [Flags]
    public enum AsyncPreloadModeFlags { None = 0, Form = 1, FormMultiPart = 2, AllFormTypes = 3, NonForm = 4, All = 7 }
}
