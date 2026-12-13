using System.Collections;
using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Diagnostics;
using System.IO;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Security.Permissions;
using System.Threading.Tasks;
using System.Web.Caching;
using System.Web.Configuration;
using System.Web.Routing;
using System.Web.UI.Adapters;
using System.Web.Util;

namespace System.Web.UI;
public class Control : IComponent, IDisposable, IParserAccessor, IUrlResolutionService, IDataBindingsAccessor, IControlBuilderAccessor, IControlDesignerAccessor, IExpressionsAccessor
{
	internal string _net10Id;
	public virtual ClientIDMode ClientIDMode
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		set
{ throw new global::System.PlatformNotSupportedException(); }	}
	public virtual string ClientID
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}

	protected char ClientIDSeparator
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}
	protected internal virtual HttpContext Context
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}

	protected ControlAdapter Adapter
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}

	protected internal bool DesignMode
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}

	protected EventHandlerList Events
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}
	public virtual string ID
	{
		get { return _net10Id; } set { _net10Id = value; }
	}
	public virtual bool EnableTheming
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		set
{ throw new global::System.PlatformNotSupportedException(); }	}

	protected internal bool IsChildControlStateCleared
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}
	public virtual string SkinID
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		set
{ throw new global::System.PlatformNotSupportedException(); }	}
	public virtual bool EnableViewState
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		set
{ throw new global::System.PlatformNotSupportedException(); }	}
	public virtual ViewStateMode ViewStateMode
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		set
{ throw new global::System.PlatformNotSupportedException(); }	}

	protected internal bool IsViewStateEnabled
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}
	public virtual Control NamingContainer
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}
	public Control BindingContainer
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}
	public Control DataItemContainer
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}
	public Control DataKeysContainer
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}

	protected char IdSeparator
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}

	protected bool LoadViewStateByID
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}
	public virtual Page Page
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		set
{ throw new global::System.PlatformNotSupportedException(); }	}
	public virtual Version RenderingCompatibility
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		set
{ throw new global::System.PlatformNotSupportedException(); }	}
	public TemplateControl TemplateControl
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		set
{ throw new global::System.PlatformNotSupportedException(); }	}
	public virtual Control Parent
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}
	public virtual string TemplateSourceDirectory
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}
	public string AppRelativeTemplateSourceDirectory
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		set
{ throw new global::System.PlatformNotSupportedException(); }	}
	public ISite Site
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		set
{ throw new global::System.PlatformNotSupportedException(); }	}
	public virtual bool Visible
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		set
{ throw new global::System.PlatformNotSupportedException(); }	}
	public virtual string UniqueID
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}

	protected bool HasChildViewState
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}
	public virtual ControlCollection Controls
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}
	public virtual ValidateRequestMode ValidateRequestMode
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		set
{ throw new global::System.PlatformNotSupportedException(); }	}
	protected virtual StateBag ViewState
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}
	protected virtual bool ViewStateIgnoresCase
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}

	protected bool ChildControlsCreated
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }		set
{ throw new global::System.PlatformNotSupportedException(); }	}

	protected bool IsTrackingViewState
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}

	bool IDataBindingsAccessor.HasDataBindings
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}

	DataBindingCollection IDataBindingsAccessor.DataBindings
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}

	IDictionary IControlDesignerAccessor.UserData
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}
	ControlBuilder IControlBuilderAccessor.ControlBuilder
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}

	bool IExpressionsAccessor.HasExpressions
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}

	ExpressionBindingCollection IExpressionsAccessor.Expressions
	{
		get
{ throw new global::System.PlatformNotSupportedException(); }	}
	public event EventHandler Disposed
	{
		add
{ throw new global::System.PlatformNotSupportedException(); }		remove
{ throw new global::System.PlatformNotSupportedException(); }	}
	public event EventHandler DataBinding
	{
		add
{ throw new global::System.PlatformNotSupportedException(); }		remove
{ throw new global::System.PlatformNotSupportedException(); }	}
	public event EventHandler Init
	{
		add
{ throw new global::System.PlatformNotSupportedException(); }		remove
{ throw new global::System.PlatformNotSupportedException(); }	}
	public event EventHandler Load
	{
		add
{ throw new global::System.PlatformNotSupportedException(); }		remove
{ throw new global::System.PlatformNotSupportedException(); }	}
	public event EventHandler PreRender
	{
		add
{ throw new global::System.PlatformNotSupportedException(); }		remove
{ throw new global::System.PlatformNotSupportedException(); }	}
	public event EventHandler Unload
	{
		add
{ throw new global::System.PlatformNotSupportedException(); }		remove
{ throw new global::System.PlatformNotSupportedException(); }	}

	public Control() { }
	protected virtual ControlAdapter ResolveAdapter()
{ throw new global::System.PlatformNotSupportedException(); }
	protected bool HasEvents()
{ throw new global::System.PlatformNotSupportedException(); }
	public string GetRouteUrl(object routeParameters)
{ throw new global::System.PlatformNotSupportedException(); }
	public string GetRouteUrl(string routeName, object routeParameters)
{ throw new global::System.PlatformNotSupportedException(); }
	public string GetRouteUrl(RouteValueDictionary routeParameters)
{ throw new global::System.PlatformNotSupportedException(); }
	public string GetRouteUrl(string routeName, RouteValueDictionary routeParameters)
{ throw new global::System.PlatformNotSupportedException(); }
	public string GetUniqueIDRelativeTo(Control control)
{ throw new global::System.PlatformNotSupportedException(); }	public virtual void ApplyStyleSheetSkin(Page page)
{ throw new global::System.PlatformNotSupportedException(); }
	protected virtual void OnDataBinding(EventArgs e)
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual void DataBind()
{ throw new global::System.PlatformNotSupportedException(); }
	protected virtual void DataBind(bool raiseOnDataBinding)
{ throw new global::System.PlatformNotSupportedException(); }
	protected virtual void DataBindChildren()
{ throw new global::System.PlatformNotSupportedException(); }
	protected virtual void AddParsedSubObject(object obj)
{ throw new global::System.PlatformNotSupportedException(); }
	protected void EnsureID()
{ throw new global::System.PlatformNotSupportedException(); }
	protected internal virtual void OnInit(EventArgs e)
{ throw new global::System.PlatformNotSupportedException(); }
	protected void ClearChildState()
{ throw new global::System.PlatformNotSupportedException(); }
	protected void ClearChildControlState()
{ throw new global::System.PlatformNotSupportedException(); }
	protected void ClearChildViewState()
{ throw new global::System.PlatformNotSupportedException(); }
	protected void ClearEffectiveClientIDMode()
{ throw new global::System.PlatformNotSupportedException(); }
	protected void ClearCachedClientID()
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual void Focus()
{ throw new global::System.PlatformNotSupportedException(); }
	protected internal virtual void LoadControlState(object savedState)
{ throw new global::System.PlatformNotSupportedException(); }
	protected virtual void LoadViewState(object savedState)
{ throw new global::System.PlatformNotSupportedException(); }
	protected internal string MapPathSecure(string virtualPath)
{ throw new global::System.PlatformNotSupportedException(); }
	protected internal Stream OpenFile(string path)
{ throw new global::System.PlatformNotSupportedException(); }
	protected internal virtual void OnLoad(EventArgs e)
{ throw new global::System.PlatformNotSupportedException(); }
	protected internal virtual void OnPreRender(EventArgs e)
{ throw new global::System.PlatformNotSupportedException(); }
	protected void BuildProfileTree(string parentId, bool calcViewState)
{ throw new global::System.PlatformNotSupportedException(); }
	protected internal virtual object SaveControlState()
{ throw new global::System.PlatformNotSupportedException(); }
	protected virtual object SaveViewState()
{ throw new global::System.PlatformNotSupportedException(); }
	protected internal virtual void Render(HtmlTextWriter writer)
{ throw new global::System.PlatformNotSupportedException(); }
	protected internal virtual void RenderChildren(HtmlTextWriter writer)
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual void RenderControl(HtmlTextWriter writer)
{ throw new global::System.PlatformNotSupportedException(); }
	protected void RenderControl(HtmlTextWriter writer, ControlAdapter adapter)
{ throw new global::System.PlatformNotSupportedException(); }
	protected internal virtual void OnUnload(EventArgs e)
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual void Dispose()
{  }
	protected void RaiseBubbleEvent(object source, EventArgs args)
{ throw new global::System.PlatformNotSupportedException(); }
	protected virtual bool OnBubbleEvent(object source, EventArgs args)
{ throw new global::System.PlatformNotSupportedException(); }
	protected internal virtual void AddedControl(Control control, int index)
{ throw new global::System.PlatformNotSupportedException(); }
	protected virtual ControlCollection CreateControlCollection()
{ throw new global::System.PlatformNotSupportedException(); }
	protected internal virtual void CreateChildControls()
{ throw new global::System.PlatformNotSupportedException(); }
	public string ResolveUrl(string relativeUrl)
{ throw new global::System.PlatformNotSupportedException(); }
	public string ResolveClientUrl(string relativeUrl)
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual Control FindControl(string id)
{ throw new global::System.PlatformNotSupportedException(); }
	protected virtual Control FindControl(string id, int pathOffset)
{ throw new global::System.PlatformNotSupportedException(); }
	protected virtual IDictionary GetDesignModeState()
{ throw new global::System.PlatformNotSupportedException(); }
	public virtual bool HasControls()
{ throw new global::System.PlatformNotSupportedException(); }
	protected bool IsLiteralContent()
{ throw new global::System.PlatformNotSupportedException(); }
	protected virtual void TrackViewState()
{ throw new global::System.PlatformNotSupportedException(); }
	protected virtual void EnsureChildControls()
{ throw new global::System.PlatformNotSupportedException(); }
	protected internal virtual void RemovedControl(Control control)
{ throw new global::System.PlatformNotSupportedException(); }
	protected virtual void SetDesignModeState(IDictionary data)
{ throw new global::System.PlatformNotSupportedException(); }	public void SetRenderMethodDelegate(RenderMethod renderMethod)
{ throw new global::System.PlatformNotSupportedException(); }
	void IParserAccessor.AddParsedSubObject(object obj)
{ throw new global::System.PlatformNotSupportedException(); }	protected void BeginRenderTracing(TextWriter writer, object traceObject)
{ throw new global::System.PlatformNotSupportedException(); }	protected void EndRenderTracing(TextWriter writer, object traceObject)
{ throw new global::System.PlatformNotSupportedException(); }	public void SetTraceData(object traceDataKey, object traceDataValue)
{ throw new global::System.PlatformNotSupportedException(); }	public void SetTraceData(object tracedObject, object traceDataKey, object traceDataValue)
{ throw new global::System.PlatformNotSupportedException(); }
	IDictionary IControlDesignerAccessor.GetDesignModeState()
{ throw new global::System.PlatformNotSupportedException(); }
	void IControlDesignerAccessor.SetDesignModeState(IDictionary data)
{ throw new global::System.PlatformNotSupportedException(); }
	void IControlDesignerAccessor.SetOwnerControl(Control owner)
{ throw new global::System.PlatformNotSupportedException(); }}
