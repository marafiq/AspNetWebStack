using System.Runtime.InteropServices;
using System.Security.Permissions;
using System.Security.Principal;
using System.Text;

namespace System.Web;
public abstract class HttpWorkerRequest
{
	public delegate void EndOfSendNotification(HttpWorkerRequest wr, object extraData);

	public const int HeaderCacheControl = 0;

	public const int HeaderConnection = 1;

	public const int HeaderDate = 2;

	public const int HeaderKeepAlive = 3;

	public const int HeaderPragma = 4;

	public const int HeaderTrailer = 5;

	public const int HeaderTransferEncoding = 6;

	public const int HeaderUpgrade = 7;

	public const int HeaderVia = 8;

	public const int HeaderWarning = 9;

	public const int HeaderAllow = 10;

	public const int HeaderContentLength = 11;

	public const int HeaderContentType = 12;

	public const int HeaderContentEncoding = 13;

	public const int HeaderContentLanguage = 14;

	public const int HeaderContentLocation = 15;

	public const int HeaderContentMd5 = 16;

	public const int HeaderContentRange = 17;

	public const int HeaderExpires = 18;

	public const int HeaderLastModified = 19;

	public const int HeaderAccept = 20;

	public const int HeaderAcceptCharset = 21;

	public const int HeaderAcceptEncoding = 22;

	public const int HeaderAcceptLanguage = 23;

	public const int HeaderAuthorization = 24;

	public const int HeaderCookie = 25;

	public const int HeaderExpect = 26;

	public const int HeaderFrom = 27;

	public const int HeaderHost = 28;

	public const int HeaderIfMatch = 29;

	public const int HeaderIfModifiedSince = 30;

	public const int HeaderIfNoneMatch = 31;

	public const int HeaderIfRange = 32;

	public const int HeaderIfUnmodifiedSince = 33;

	public const int HeaderMaxForwards = 34;

	public const int HeaderProxyAuthorization = 35;

	public const int HeaderReferer = 36;

	public const int HeaderRange = 37;

	public const int HeaderTe = 38;

	public const int HeaderUserAgent = 39;

	public const int RequestHeaderMaximum = 40;

	public const int HeaderAcceptRanges = 20;

	public const int HeaderAge = 21;

	public const int HeaderEtag = 22;

	public const int HeaderLocation = 23;

	public const int HeaderProxyAuthenticate = 24;

	public const int HeaderRetryAfter = 25;

	public const int HeaderServer = 26;

	public const int HeaderSetCookie = 27;

	public const int HeaderVary = 28;

	public const int HeaderWwwAuthenticate = 29;

	public const int ResponseHeaderMaximum = 30;

	public const int ReasonResponseCacheMiss = 0;

	public const int ReasonFileHandleCacheMiss = 1;

	public const int ReasonCachePolicy = 2;

	public const int ReasonCacheSecurity = 3;

	public const int ReasonClientDisconnect = 4;

	public const int ReasonDefault = 0;

	public virtual bool SupportsAsyncFlush
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}

	public virtual bool SupportsAsyncRead
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}

	public virtual string MachineConfigPath
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}

	public virtual string RootWebConfigPath
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}

	public virtual string MachineInstallDirectory
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}

	public virtual Guid RequestTraceIdentifier
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}

	protected HttpWorkerRequest() { }
	public abstract string GetUriPath();

	public abstract string GetQueryString();

	public abstract string GetRawUrl();

	public abstract string GetHttpVerbName();

	public abstract string GetHttpVersion();

	public abstract string GetRemoteAddress();

	public abstract int GetRemotePort();

	public abstract string GetLocalAddress();

	public abstract int GetLocalPort();

	public virtual byte[] GetQueryStringRawBytes()
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual string GetRemoteName()
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual string GetServerName()
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual long GetConnectionID()
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual long GetUrlContextID()
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual string GetAppPoolID()
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual int GetRequestReason()
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual IntPtr GetUserToken()
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual IntPtr GetVirtualPathToken()
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual bool IsSecure()
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual string GetProtocol()
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual string GetFilePath()
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual string GetFilePathTranslated()
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual string GetPathInfo()
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual string GetAppPath()
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual string GetAppPathTranslated()
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual int GetPreloadedEntityBodyLength()
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual int GetPreloadedEntityBody(byte[] buffer, int offset)
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual byte[] GetPreloadedEntityBody()
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual bool IsEntireEntityBodyIsPreloaded()
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual int GetTotalEntityBodyLength()
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual int ReadEntityBody(byte[] buffer, int size)
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual int ReadEntityBody(byte[] buffer, int offset, int size)
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual IAsyncResult BeginFlush(AsyncCallback callback, object state)
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual void EndFlush(IAsyncResult asyncResult)
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual IAsyncResult BeginRead(byte[] buffer, int offset, int count, AsyncCallback callback, object state)
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual int EndRead(IAsyncResult asyncResult)
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual string GetKnownRequestHeader(int index)
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual string GetUnknownRequestHeader(string name)
{ throw new global::System.PlatformNotSupportedException(); }	public virtual string[][] GetUnknownRequestHeaders()
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual string GetServerVariable(string name)
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual long GetBytesRead()
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual string MapPath(string virtualPath)
{ throw new global::System.PlatformNotSupportedException(); }
	public abstract void SendStatus(int statusCode, string statusDescription);

	public abstract void SendKnownResponseHeader(int index, string value);

	public abstract void SendUnknownResponseHeader(string name, string value);

	public abstract void SendResponseFromMemory(byte[] data, int length);

	public virtual void SendResponseFromMemory(IntPtr data, int length)
{ throw new global::System.PlatformNotSupportedException(); }
	public abstract void SendResponseFromFile(string filename, long offset, long length);

	public abstract void SendResponseFromFile(IntPtr handle, long offset, long length);

	public abstract void FlushResponse(bool finalFlush);

	public abstract void EndOfRequest();

	public virtual void SetEndOfSendNotification(EndOfSendNotification callback, object extraData)
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual void SendCalculatedContentLength(int contentLength)
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual void SendCalculatedContentLength(long contentLength)
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual bool HeadersSent()
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual bool IsClientConnected()
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual void CloseConnection()
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual byte[] GetClientCertificate()
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual DateTime GetClientCertificateValidFrom()
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual DateTime GetClientCertificateValidUntil()
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual byte[] GetClientCertificateBinaryIssuer()
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual int GetClientCertificateEncoding()
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual byte[] GetClientCertificatePublicKey()
{ throw new global::System.PlatformNotSupportedException(); }
	public bool HasEntityBody()
{ throw new global::System.PlatformNotSupportedException(); }
	public static string GetStatusDescription(int code)
{ throw new global::System.PlatformNotSupportedException(); }
	public static int GetKnownRequestHeaderIndex(string header)
{ throw new global::System.PlatformNotSupportedException(); }
	public static string GetKnownRequestHeaderName(int index)
{ throw new global::System.PlatformNotSupportedException(); }
	public static int GetKnownResponseHeaderIndex(string header)
{ throw new global::System.PlatformNotSupportedException(); }
	public static string GetKnownResponseHeaderName(int index)
{ throw new global::System.PlatformNotSupportedException(); }}
