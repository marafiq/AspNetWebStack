using System.Collections;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.ComponentModel;
using System.ComponentModel.Design;
using System.ComponentModel.Design.Serialization;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Security.Permissions;
using System.Security.Principal;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Caching;
using System.Web.Configuration;
using System.Web.ModelBinding;
using System.Web.Routing;
using System.Web.SessionState;
using System.Web.UI.Adapters;
using System.Web.UI.HtmlControls;
using System.Web.Util;

namespace System.Web.UI;
public class Page : TemplateControl, IHttpHandler
{
	internal HttpContext _net10Context;
	public const string postEventSourceID = "__EVENTTARGET";
	public const string postEventArgumentID = "__EVENTARGUMENT";

	public ModelStateDictionary ModelState
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}

	public ModelBindingExecutionContext ModelBindingExecutionContext
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}
	public UnobtrusiveValidationMode UnobtrusiveValidationMode
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		set
{ throw new global::System.PlatformNotSupportedException(); }	}
	public HttpApplicationState Application
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}

	protected internal override HttpContext Context
	{
		get { return _net10Context ?? HttpContext.Current; }
	}

	public ClientScriptManager ClientScript
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}
	public string ClientTarget
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		set
{ throw new global::System.PlatformNotSupportedException(); }	}

	public string ClientQueryString
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}
	public string ErrorPage
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		set
{ throw new global::System.PlatformNotSupportedException(); }	}
	public bool IsCallback
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}
	public bool IsReusable
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}

	protected internal virtual string UniqueFilePathSuffix
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}

	public Control AutoPostBackControl
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		set
{ throw new global::System.PlatformNotSupportedException(); }	}
	public HtmlHead Header
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}
	public new virtual char IdSeparator
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}
	public bool MaintainScrollPositionOnPostBack
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		set
{ throw new global::System.PlatformNotSupportedException(); }	}
	public MasterPage Master
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}
	public virtual string MasterPageFile
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		set
{ throw new global::System.PlatformNotSupportedException(); }	}
	public int MaxPageStateFieldLength
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		set
{ throw new global::System.PlatformNotSupportedException(); }	}

	protected virtual PageStatePersister PageStatePersister
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}
	public TraceContext Trace
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}
	public HttpRequest Request
	{
		get { return Context.Request; }
	}
	public HttpResponse Response
	{
		get { return Context.Response; }
	}
	public RouteData RouteData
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
	public virtual HttpSessionState Session
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}
	public string Title
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		set
{ throw new global::System.PlatformNotSupportedException(); }	}
	public string MetaDescription
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		set
{ throw new global::System.PlatformNotSupportedException(); }	}
	public string MetaKeywords
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		set
{ throw new global::System.PlatformNotSupportedException(); }	}
	public virtual string Theme
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		set
{ throw new global::System.PlatformNotSupportedException(); }	}
	public virtual string StyleSheetTheme
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		set
{ throw new global::System.PlatformNotSupportedException(); }	}
	public IPrincipal User
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}
	public bool IsCrossPagePostBack
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}
	public bool IsPostBack
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}
	public virtual bool EnableEventValidation
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		set
{ throw new global::System.PlatformNotSupportedException(); }	}
	public override bool EnableViewState
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		set
{ throw new global::System.PlatformNotSupportedException(); }	}
	public ViewStateEncryptionMode ViewStateEncryptionMode
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		set
{ throw new global::System.PlatformNotSupportedException(); }	}
	public string ViewStateUserKey
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		set
{ throw new global::System.PlatformNotSupportedException(); }	}
	public override string ID
	{
		get { return base.ID; } set { base.ID = value; }
	}
	public override ValidateRequestMode ValidateRequestMode
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		set
{ throw new global::System.PlatformNotSupportedException(); }	}
	public bool SkipFormActionValidation
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		set
{ throw new global::System.PlatformNotSupportedException(); }	}
	public override bool Visible
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		set
{ throw new global::System.PlatformNotSupportedException(); }	}

	public bool IsPostBackEventControlRegistered
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}
	public bool IsValid
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}
	public ValidatorCollection Validators
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}
	public Page PreviousPage
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}
	[Obsolete("The recommended alternative is HttpResponse.AddFileDependencies. http://go.microsoft.com/fwlink/?linkid=14202")]
	protected ArrayList FileDependencies
	{
		set
{ throw new global::System.PlatformNotSupportedException(); }	}
	public bool Buffer
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		set
{ throw new global::System.PlatformNotSupportedException(); }	}
	public string ContentType
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		set
{ throw new global::System.PlatformNotSupportedException(); }	}
	public int CodePage
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		set
{ throw new global::System.PlatformNotSupportedException(); }	}
	public string ResponseEncoding
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		set
{ throw new global::System.PlatformNotSupportedException(); }	}
	public string Culture
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		set
{ throw new global::System.PlatformNotSupportedException(); }	}
	public int LCID
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		set
{ throw new global::System.PlatformNotSupportedException(); }	}
	public string UICulture
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		set
{ throw new global::System.PlatformNotSupportedException(); }	}
	public TimeSpan AsyncTimeout
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		set
{ throw new global::System.PlatformNotSupportedException(); }	}
	protected int TransactionMode
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		set
{ throw new global::System.PlatformNotSupportedException(); }	}
	protected bool AspCompatMode
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		set
{ throw new global::System.PlatformNotSupportedException(); }	}
	protected bool AsyncMode
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		set
{ throw new global::System.PlatformNotSupportedException(); }	}
	public bool TraceEnabled
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		set
{ throw new global::System.PlatformNotSupportedException(); }	}
	public TraceMode TraceModeValue
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		set
{ throw new global::System.PlatformNotSupportedException(); }	}
	public bool EnableViewStateMac
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		set
{ throw new global::System.PlatformNotSupportedException(); }	}
	[Obsolete("The recommended alternative is Page.SetFocus and Page.MaintainScrollPositionOnPostBack. http://go.microsoft.com/fwlink/?linkid=14202")]
	public bool SmartNavigation
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		set
{ throw new global::System.PlatformNotSupportedException(); }	}

	public bool IsAsync
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}

	public HtmlForm Form
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}

	public PageAdapter PageAdapter
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}
	public IDictionary Items
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}
	public event EventHandler LoadComplete
	{
		add
{ throw new global::System.PlatformNotSupportedException(); }		remove
{ throw new global::System.PlatformNotSupportedException(); }	}

	public event EventHandler PreInit
	{
		add
{ throw new global::System.PlatformNotSupportedException(); }		remove
{ throw new global::System.PlatformNotSupportedException(); }	}
	public event EventHandler PreLoad
	{
		add
{ throw new global::System.PlatformNotSupportedException(); }		remove
{ throw new global::System.PlatformNotSupportedException(); }	}
	public event EventHandler PreRenderComplete
	{
		add
{ throw new global::System.PlatformNotSupportedException(); }		remove
{ throw new global::System.PlatformNotSupportedException(); }	}
	public event EventHandler InitComplete
	{
		add
{ throw new global::System.PlatformNotSupportedException(); }		remove
{ throw new global::System.PlatformNotSupportedException(); }	}
	public event EventHandler SaveStateComplete
	{
		add
{ throw new global::System.PlatformNotSupportedException(); }		remove
{ throw new global::System.PlatformNotSupportedException(); }	}

	public Page() { }
	public virtual bool TryUpdateModel<TModel>(TModel model) where TModel : class
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual bool TryUpdateModel<TModel>(TModel model, IValueProvider valueProvider) where TModel : class
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual void UpdateModel<TModel>(TModel model) where TModel : class
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual void UpdateModel<TModel>(TModel model, IValueProvider valueProvider) where TModel : class
{ throw new global::System.PlatformNotSupportedException(); }	protected internal virtual HtmlTextWriter CreateHtmlTextWriter(TextWriter tw)
{ throw new global::System.PlatformNotSupportedException(); }
	public static HtmlTextWriter CreateHtmlTextWriterFromType(TextWriter tw, Type writerType)
{ throw new global::System.PlatformNotSupportedException(); }
	public override Control FindControl(string id)
{ throw new global::System.PlatformNotSupportedException(); }	public virtual int GetTypeHashCode()
{ throw new global::System.PlatformNotSupportedException(); }	public void DesignerInitialize()
{ throw new global::System.PlatformNotSupportedException(); }	protected internal virtual NameValueCollection DeterminePostBackMode()
{ throw new global::System.PlatformNotSupportedException(); }	protected internal virtual NameValueCollection DeterminePostBackModeUnvalidated()
{ throw new global::System.PlatformNotSupportedException(); }	protected internal virtual object LoadPageStateFromPersistenceMedium()
{ throw new global::System.PlatformNotSupportedException(); }
	public void SetFocus(Control control)
{ throw new global::System.PlatformNotSupportedException(); }
	public void SetFocus(string clientID)
{ throw new global::System.PlatformNotSupportedException(); }	[Obsolete("The recommended alternative is ClientScript.GetPostBackEventReference. http://go.microsoft.com/fwlink/?linkid=14202")]
	public string GetPostBackEventReference(Control control)
{ throw new global::System.PlatformNotSupportedException(); }	[Obsolete("The recommended alternative is ClientScript.GetPostBackEventReference. http://go.microsoft.com/fwlink/?linkid=14202")]
	public string GetPostBackEventReference(Control control, string argument)
{ throw new global::System.PlatformNotSupportedException(); }	[Obsolete("The recommended alternative is ClientScript.GetPostBackEventReference. http://go.microsoft.com/fwlink/?linkid=14202")]
	public string GetPostBackClientEvent(Control control, string argument)
{ throw new global::System.PlatformNotSupportedException(); }	[Obsolete("The recommended alternative is ClientScript.GetPostBackClientHyperlink. http://go.microsoft.com/fwlink/?linkid=14202")]
	public string GetPostBackClientHyperlink(Control control, string argument)
{ throw new global::System.PlatformNotSupportedException(); }	protected internal void AddContentTemplate(string templateName, ITemplate template)
{ throw new global::System.PlatformNotSupportedException(); }
	[Obsolete("The recommended alternative is ClientScript.IsClientScriptBlockRegistered(string key). http://go.microsoft.com/fwlink/?linkid=14202")]
	public bool IsClientScriptBlockRegistered(string key)
{ throw new global::System.PlatformNotSupportedException(); }
	[Obsolete("The recommended alternative is ClientScript.IsStartupScriptRegistered(string key). http://go.microsoft.com/fwlink/?linkid=14202")]
	public bool IsStartupScriptRegistered(string key)
{ throw new global::System.PlatformNotSupportedException(); }	[Obsolete("The recommended alternative is ClientScript.RegisterArrayDeclaration(string arrayName, string arrayValue). http://go.microsoft.com/fwlink/?linkid=14202")]
	public void RegisterArrayDeclaration(string arrayName, string arrayValue)
{ throw new global::System.PlatformNotSupportedException(); }	[Obsolete("The recommended alternative is ClientScript.RegisterHiddenField(string hiddenFieldName, string hiddenFieldInitialValue). http://go.microsoft.com/fwlink/?linkid=14202")]
	public virtual void RegisterHiddenField(string hiddenFieldName, string hiddenFieldInitialValue)
{ throw new global::System.PlatformNotSupportedException(); }
	[Obsolete("The recommended alternative is ClientScript.RegisterClientScriptBlock(Type type, string key, string script). http://go.microsoft.com/fwlink/?linkid=14202")]
	public virtual void RegisterClientScriptBlock(string key, string script)
{ throw new global::System.PlatformNotSupportedException(); }
	[Obsolete("The recommended alternative is ClientScript.RegisterStartupScript(Type type, string key, string script). http://go.microsoft.com/fwlink/?linkid=14202")]
	public virtual void RegisterStartupScript(string key, string script)
{ throw new global::System.PlatformNotSupportedException(); }
	[Obsolete("The recommended alternative is ClientScript.RegisterOnSubmitStatement(Type type, string key, string script). http://go.microsoft.com/fwlink/?linkid=14202")]
	public void RegisterOnSubmitStatement(string key, string script)
{ throw new global::System.PlatformNotSupportedException(); }	public void RegisterRequiresControlState(Control control)
{ throw new global::System.PlatformNotSupportedException(); }
	public bool RequiresControlState(Control control)
{ throw new global::System.PlatformNotSupportedException(); }	public void UnregisterRequiresControlState(Control control)
{ throw new global::System.PlatformNotSupportedException(); }	public void RegisterRequiresPostBack(Control control)
{ throw new global::System.PlatformNotSupportedException(); }	protected virtual void RaisePostBackEvent(IPostBackEventHandler sourceControl, string eventArgument)
{ throw new global::System.PlatformNotSupportedException(); }	public virtual void RegisterRequiresRaiseEvent(IPostBackEventHandler control)
{ throw new global::System.PlatformNotSupportedException(); }
	public string MapPath(string virtualPath)
{ throw new global::System.PlatformNotSupportedException(); }	protected virtual void InitOutputCache(int duration, string varyByHeader, string varyByCustom, OutputCacheLocation location, string varyByParam)
{ InitOutputCache(duration, null, varyByHeader, varyByCustom, location, varyByParam); }	protected virtual void InitOutputCache(int duration, string varyByContentEncoding, string varyByHeader, string varyByCustom, OutputCacheLocation location, string varyByParam)
{ InitOutputCache(new OutputCacheParameters { Duration = duration, VaryByContentEncoding = varyByContentEncoding, VaryByHeader = varyByHeader, VaryByCustom = varyByCustom, Location = location, VaryByParam = varyByParam }); }	protected internal virtual void InitOutputCache(OutputCacheParameters cacheSettings)
{ global::System.Web.Net10.OutputCacheSupport.Apply(Context, cacheSettings); }	protected object GetWrappedFileDependencies(string[] virtualFileDependencies)
{ throw new global::System.PlatformNotSupportedException(); }	protected internal void AddWrappedFileDependencies(object virtualFileDependencies)
{ throw new global::System.PlatformNotSupportedException(); }
	protected virtual void OnLoadComplete(EventArgs e)
{ throw new global::System.PlatformNotSupportedException(); }
	protected virtual void OnPreRenderComplete(EventArgs e)
{ throw new global::System.PlatformNotSupportedException(); }
	protected override void FrameworkInitialize()
{ base.FrameworkInitialize(); }
	protected virtual void InitializeCulture()
{ throw new global::System.PlatformNotSupportedException(); }
	protected internal override void OnInit(EventArgs e)
{ throw new global::System.PlatformNotSupportedException(); }
	protected virtual void OnPreInit(EventArgs e)
{ throw new global::System.PlatformNotSupportedException(); }
	protected virtual void OnInitComplete(EventArgs e)
{ throw new global::System.PlatformNotSupportedException(); }
	protected virtual void OnPreLoad(EventArgs e)
{ throw new global::System.PlatformNotSupportedException(); }
	public void RegisterRequiresViewStateEncryption()
{ throw new global::System.PlatformNotSupportedException(); }
	protected virtual void OnSaveStateComplete(EventArgs e)
{ throw new global::System.PlatformNotSupportedException(); }	public virtual void ProcessRequest(HttpContext context)
{ _net10Context = context; FrameworkInitialize(); }
	protected internal override void Render(HtmlTextWriter writer)
{ throw new global::System.PlatformNotSupportedException(); }	public void RegisterViewStateHandler()
{ throw new global::System.PlatformNotSupportedException(); }	protected internal virtual void SavePageStateToPersistenceMedium(object state)
{ throw new global::System.PlatformNotSupportedException(); }	protected IAsyncResult AspCompatBeginProcessRequest(HttpContext context, AsyncCallback cb, object extraData)
{ throw new global::System.PlatformNotSupportedException(); }	protected void AspCompatEndProcessRequest(IAsyncResult result)
{ throw new global::System.PlatformNotSupportedException(); }
	public void ExecuteRegisteredAsyncTasks()
{ throw new global::System.PlatformNotSupportedException(); }
	public void RegisterAsyncTask(PageAsyncTask task)
{ throw new global::System.PlatformNotSupportedException(); }	protected IAsyncResult AsyncPageBeginProcessRequest(HttpContext context, AsyncCallback callback, object extraData)
{ throw new global::System.PlatformNotSupportedException(); }	protected void AsyncPageEndProcessRequest(IAsyncResult result)
{ throw new global::System.PlatformNotSupportedException(); }
	public void AddOnPreRenderCompleteAsync(BeginEventHandler beginHandler, EndEventHandler endHandler)
{ throw new global::System.PlatformNotSupportedException(); }
	public void AddOnPreRenderCompleteAsync(BeginEventHandler beginHandler, EndEventHandler endHandler, object state)
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual void Validate()
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual void Validate(string validationGroup)
{ throw new global::System.PlatformNotSupportedException(); }
	public ValidatorCollection GetValidators(string validationGroup)
{ throw new global::System.PlatformNotSupportedException(); }	public virtual void VerifyRenderingInServerForm(Control control)
{ throw new global::System.PlatformNotSupportedException(); }
	public object GetDataItem()
{ throw new global::System.PlatformNotSupportedException(); }}
