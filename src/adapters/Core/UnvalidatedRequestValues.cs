// System.Web 4.8 public types for Request.Unvalidated: the request's values without request validation.
#nullable disable
using System.Collections.Specialized;

namespace System.Web
{
    public sealed class UnvalidatedRequestValues
    {
        private readonly HttpRequest _request;

        internal UnvalidatedRequestValues(HttpRequest request) => _request = request;

        public NameValueCollection Form => _request.RawForm;
        public NameValueCollection QueryString => _request.RawQueryString;
        public NameValueCollection Headers => _request.Headers;
        public HttpCookieCollection Cookies => _request.Cookies;
        public HttpFileCollection Files => _request.Files;
        public string RawUrl => _request.RawUrl;
        public string Path => _request.Path;
        public string PathInfo => _request.PathInfo;
        public Uri Url => _request.Url;

        // Same lookup order as 4.8: QueryString, Form, Cookies, ServerVariables.
        public string this[string field]
        {
            get
            {
                string q = QueryString[field];
                if (q != null) return q;
                string f = Form[field];
                if (f != null) return f;
                HttpCookie c = Cookies[field];
                if (c != null) return c.Value;
                return _request.ServerVariables[field];
            }
        }
    }

    public class UnvalidatedRequestValuesWrapper : UnvalidatedRequestValuesBase
    {
        private readonly UnvalidatedRequestValues _requestValues;

        public UnvalidatedRequestValuesWrapper(UnvalidatedRequestValues requestValues)
        {
            _requestValues = requestValues ?? throw new ArgumentNullException(nameof(requestValues));
        }

        public override NameValueCollection Form => _requestValues.Form;
        public override NameValueCollection QueryString => _requestValues.QueryString;
        public override NameValueCollection Headers => _requestValues.Headers;
        public override HttpCookieCollection Cookies => _requestValues.Cookies;
        public override HttpFileCollectionBase Files => new HttpFileCollectionWrapper(_requestValues.Files);
        public override string RawUrl => _requestValues.RawUrl;
        public override string Path => _requestValues.Path;
        public override string PathInfo => _requestValues.PathInfo;
        public override Uri Url => _requestValues.Url;
        public override string this[string field] => _requestValues[field];
    }
}
