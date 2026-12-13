using System.ComponentModel;
using System.ComponentModel.Design;
using System.ComponentModel.Design.Serialization;
using System.Web.Caching;
using System.Web.ModelBinding;
using System.Web.SessionState;

namespace System.Web.UI;
public class UserControl : TemplateControl, IAttributeAccessor, INamingContainer, IUserControlDesignerAccessor
{
	public AttributeCollection Attributes
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}
	public HttpApplicationState Application
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}
	public TraceContext Trace
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}
	public HttpRequest Request
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}
	public HttpResponse Response
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}
	public HttpServerUtility Server
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}
	public Cache Cache
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}
	public ControlCachePolicy CachePolicy
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}
	public bool IsPostBack
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}
	public HttpSessionState Session
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}

	string IUserControlDesignerAccessor.TagName
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		set
{ throw new global::System.PlatformNotSupportedException(); }	}

	string IUserControlDesignerAccessor.InnerText
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		set
{ throw new global::System.PlatformNotSupportedException(); }	}
	public void DesignerInitialize()
{ throw new global::System.PlatformNotSupportedException(); }
	protected internal override void OnInit(EventArgs e)
{ throw new global::System.PlatformNotSupportedException(); }	public void InitializeAsUserControl(Page page)
{ throw new global::System.PlatformNotSupportedException(); }
	protected override void LoadViewState(object savedState)
{ throw new global::System.PlatformNotSupportedException(); }
	protected override object SaveViewState()
{ throw new global::System.PlatformNotSupportedException(); }
	string IAttributeAccessor.GetAttribute(string name)
{ throw new global::System.PlatformNotSupportedException(); }
	void IAttributeAccessor.SetAttribute(string name, string value)
{ throw new global::System.PlatformNotSupportedException(); }
	public string MapPath(string virtualPath)
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual void UpdateModel<TModel>(TModel model) where TModel : class
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual void UpdateModel<TModel>(TModel model, IValueProvider valueProvider) where TModel : class
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual bool TryUpdateModel<TModel>(TModel model) where TModel : class
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual bool TryUpdateModel<TModel>(TModel model, IValueProvider valueProvider) where TModel : class
{ throw new global::System.PlatformNotSupportedException(); }
	public UserControl() { }}
