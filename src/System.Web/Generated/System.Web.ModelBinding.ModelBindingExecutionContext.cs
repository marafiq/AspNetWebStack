namespace System.Web.ModelBinding;

public class ModelBindingExecutionContext
{
	public virtual HttpContextBase HttpContext
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}

	public virtual ModelStateDictionary ModelState
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}

	public ModelBindingExecutionContext(HttpContextBase httpContext, ModelStateDictionary modelState) { }
	public virtual void PublishService<TService>(TService service)
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual TService GetService<TService>()
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual TService TryGetService<TService>()
{ throw new global::System.PlatformNotSupportedException(); }internal ModelBindingExecutionContext() { throw new global::System.PlatformNotSupportedException(); }}
