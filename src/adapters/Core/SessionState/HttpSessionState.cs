// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections;
using Microsoft.AspNetCore.SystemWebAdapters.Features;
using Microsoft.AspNetCore.SystemWebAdapters.SessionState;

namespace System.Web.SessionState;

[Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1010:Generic interface should also be implemented", Justification = Constants.ApiFromAspNet)]
[Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1710:Identifiers should have correct suffix", Justification = Constants.ApiFromAspNet)]
public partial class HttpSessionState : ICollection
{
    private readonly ISessionStateFeature? _feature;

    // Set when a session state module supplies the session (4.8's internal HttpSessionState(IHttpSessionState) constructor, used by
    // SessionStateUtility.AddHttpSessionStateToContext); the adapters' own session (InProc and the rest) goes through _feature.
    private readonly IHttpSessionState? _container;
    private readonly ContainerSessionState? _containerState;

    internal HttpSessionState(ISessionStateFeature feature)
    {
        _feature = feature;
    }

    internal HttpSessionState(IHttpSessionState container)
    {
        _container = container;
        _containerState = new ContainerSessionState(container);
    }

    internal ISessionState State => _containerState ?? _feature?.State ?? throw new InvalidOperationException("Session state is no longer available");

    // 4.8's HttpSessionState.Container: what SessionStateUtility.GetHttpSessionStateFromContext returns.
    internal IHttpSessionState Container => _container ?? (_featureContainer ??= new FeatureSessionContainer(this));

    private IHttpSessionState? _featureContainer;

    public string SessionID => _container is { } c ? c.SessionID : State.SessionID;

    public int Count => _container is { } c ? c.Count : State.Count;

    public bool IsReadOnly => _container is { } c ? c.IsReadOnly : State.IsReadOnly;

    public bool IsNewSession => _container is { } c ? c.IsNewSession : State.IsNewSession;

    public int Timeout
    {
        get => _container is { } c ? c.Timeout : State.Timeout;
        set
        {
            if (_container is { } c)
            {
                c.Timeout = value;
            }
            else
            {
                State.Timeout = value;
            }
        }
    }

    public bool IsSynchronized => _container is { } c ? c.IsSynchronized : State.IsSynchronized;

    public object SyncRoot => _container is { } c ? c.SyncRoot : State.SyncRoot;

    public SessionStateMode Mode => _container is { } c ? c.Mode : SessionStateMode.Custom;

    public void Abandon()
    {
        if (_container is { } c)
        {
            c.Abandon();
        }
        else
        {
            State.IsAbandoned = true;
        }
    }

    public object? this[string name]
    {
        get => _container is { } c ? c[name] : State[name];
        set
        {
            if (_container is { } c)
            {
                c[name] = value;
            }
            else
            {
                State[name] = value;
            }
        }
    }

    public void Add(string name, object value)
    {
        if (_container is { } c)
        {
            c.Add(name, value);
        }
        else
        {
            State[name] = value;
        }
    }

    public void Remove(string name)
    {
        if (_container is { } c)
        {
            c.Remove(name);
        }
        else
        {
            State.Remove(name);
        }
    }

    public void RemoveAll()
    {
        if (_container is { } c)
        {
            c.RemoveAll();
        }
        else
        {
            State.Clear();
        }
    }

    public void Clear()
    {
        if (_container is { } c)
        {
            c.Clear();
        }
        else
        {
            State.Clear();
        }
    }

    public void CopyTo(Array array, int index)
    {
        if (_container is { } c)
        {
            c.CopyTo(array, index);
            return;
        }

        ArgumentNullException.ThrowIfNull(array);

        foreach (var key in State.Keys)
        {
            array.SetValue(State[key], index++);
        }
    }

    public IEnumerator GetEnumerator() => _container is { } c ? c.GetEnumerator() : State.Keys.GetEnumerator();
}
