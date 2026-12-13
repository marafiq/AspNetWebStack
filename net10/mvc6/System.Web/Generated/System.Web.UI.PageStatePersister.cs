namespace System.Web.UI;

public abstract class PageStatePersister
{
	public object ControlState
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		set
{ throw new global::System.PlatformNotSupportedException(); }	}

	protected IStateFormatter StateFormatter
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}

	protected Page Page
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		set
{ throw new global::System.PlatformNotSupportedException(); }	}

	public object ViewState
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		set
{ throw new global::System.PlatformNotSupportedException(); }	}

	protected PageStatePersister(Page page) { }
	public abstract void Load();

	public abstract void Save();
internal PageStatePersister() { throw new global::System.PlatformNotSupportedException(); }}
