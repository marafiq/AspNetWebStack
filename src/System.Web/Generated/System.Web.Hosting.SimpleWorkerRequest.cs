using System.IO;
using System.Runtime.InteropServices;

namespace System.Web.Hosting;
public class SimpleWorkerRequest : HttpWorkerRequest
{
	public override string MachineConfigPath
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}

	public override string RootWebConfigPath
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}

	public override string MachineInstallDirectory
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}

	public override string GetUriPath()
{ throw new global::System.PlatformNotSupportedException(); }
	public override string GetQueryString()
{ throw new global::System.PlatformNotSupportedException(); }
	public override string GetRawUrl()
{ throw new global::System.PlatformNotSupportedException(); }
	public override string GetHttpVerbName()
{ throw new global::System.PlatformNotSupportedException(); }
	public override string GetHttpVersion()
{ throw new global::System.PlatformNotSupportedException(); }
	public override string GetRemoteAddress()
{ throw new global::System.PlatformNotSupportedException(); }
	public override int GetRemotePort()
{ throw new global::System.PlatformNotSupportedException(); }
	public override string GetLocalAddress()
{ throw new global::System.PlatformNotSupportedException(); }
	public override int GetLocalPort()
{ throw new global::System.PlatformNotSupportedException(); }
	public override IntPtr GetUserToken()
{ throw new global::System.PlatformNotSupportedException(); }
	public override string GetFilePath()
{ throw new global::System.PlatformNotSupportedException(); }
	public override string GetFilePathTranslated()
{ throw new global::System.PlatformNotSupportedException(); }
	public override string GetPathInfo()
{ throw new global::System.PlatformNotSupportedException(); }
	public override string GetAppPath()
{ throw new global::System.PlatformNotSupportedException(); }
	public override string GetAppPathTranslated()
{ throw new global::System.PlatformNotSupportedException(); }
	public override string GetServerVariable(string name)
{ throw new global::System.PlatformNotSupportedException(); }
	public override string MapPath(string path)
{ throw new global::System.PlatformNotSupportedException(); }
	public override void SendStatus(int statusCode, string statusDescription)
{ throw new global::System.PlatformNotSupportedException(); }
	public override void SendKnownResponseHeader(int index, string value)
{ throw new global::System.PlatformNotSupportedException(); }
	public override void SendUnknownResponseHeader(string name, string value)
{ throw new global::System.PlatformNotSupportedException(); }
	public override void SendResponseFromMemory(byte[] data, int length)
{ throw new global::System.PlatformNotSupportedException(); }
	public override void SendResponseFromFile(string filename, long offset, long length)
{ throw new global::System.PlatformNotSupportedException(); }
	public override void SendResponseFromFile(IntPtr handle, long offset, long length)
{ throw new global::System.PlatformNotSupportedException(); }
	public override void FlushResponse(bool finalFlush)
{ throw new global::System.PlatformNotSupportedException(); }
	public override void EndOfRequest()
{ throw new global::System.PlatformNotSupportedException(); }
	public SimpleWorkerRequest(string page, string query, TextWriter output) { }
	public SimpleWorkerRequest(string appVirtualDir, string appPhysicalDir, string page, string query, TextWriter output) { }internal SimpleWorkerRequest() { throw new global::System.PlatformNotSupportedException(); }}
