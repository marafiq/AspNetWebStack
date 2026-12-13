using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Util;

namespace System.Web.UI;

public sealed class PageAsyncTask
{
	public BeginEventHandler BeginHandler
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		private set
{ throw new global::System.PlatformNotSupportedException(); }	}

	public EndEventHandler EndHandler
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		private set
{ throw new global::System.PlatformNotSupportedException(); }	}

	public bool ExecuteInParallel
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		private set
{ throw new global::System.PlatformNotSupportedException(); }	}

	public object State
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		private set
{ throw new global::System.PlatformNotSupportedException(); }	}

	public EndEventHandler TimeoutHandler
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		private set
{ throw new global::System.PlatformNotSupportedException(); }	}

	public PageAsyncTask(BeginEventHandler beginHandler, EndEventHandler endHandler, EndEventHandler timeoutHandler, object state) { }
	public PageAsyncTask(BeginEventHandler beginHandler, EndEventHandler endHandler, EndEventHandler timeoutHandler, object state, bool executeInParallel) { }
	public PageAsyncTask(Func<Task> handler) { }
	public PageAsyncTask(Func<CancellationToken, Task> handler) { }internal PageAsyncTask() { throw new global::System.PlatformNotSupportedException(); }}
