// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections.Specialized;
using System.Diagnostics.CodeAnalysis;
using System.Threading;

namespace System.Web;

[SuppressMessage("Design", "CA1010:Generic interface should also be implemented", Justification = Constants.ApiFromAspNet)]
[SuppressMessage("Design", "CA1001:Types that own disposable fields should be disposable", Justification = "This is internally disposed")]
public sealed partial class HttpApplicationState : NameObjectCollectionBase
{
    private readonly StateLock _lock = new();

    internal HttpApplicationState()
    {
    }

    // The application's one state object, as 4.8's HttpApplicationFactory.ApplicationState. HttpContext.Application reads it
    // directly, without an HttpApplication instance, so module Init code (Glimpse) can use it while the first instance is built.
    internal static HttpApplicationState? Shared { get; set; }

    // 4.8 members: Contents is the collection itself; StaticObjects holds <object runat="server"> tags from global.asax, which .NET 10 has none of.
    public HttpApplicationState Contents => this;

    public HttpStaticObjectsCollection StaticObjects { get; } = new HttpStaticObjectsCollection();

    public override int Count
    {
        get
        {
            _lock.AcquireRead();
            try
            {
                return base.Count;
            }
            finally
            {
                _lock.ReleaseRead();
            }
        }
    }

    /// <summary>
    /// Adds a new state object to the application state collection.
    /// </summary>
    public void Add(string name, object value)
    {
        _lock.AcquireWrite();
        try
        {
            BaseAdd(name, value);
        }
        finally
        {
            _lock.ReleaseWrite();
        }
    }

    /// <summary>
    /// Updates an HttpApplicationState value within the collection.
    /// </summary>
    public void Set(string name, object value)
    {
        _lock.AcquireWrite();
        try
        {
            BaseSet(name, value);
        }
        finally
        {
            _lock.ReleaseWrite();
        }
    }

    /// <summary>
    /// Removes an object from the application state collection by name.
    /// </summary>
    public void Remove(string name)
    {
        _lock.AcquireWrite();
        try
        {
            BaseRemove(name);
        }
        finally
        {
            _lock.ReleaseWrite();
        }
    }

    /// <summary>
    /// Removes an object from the application state collection by name.
    /// </summary>
    public void RemoveAt(int index)
    {
        _lock.AcquireWrite();
        try
        {
            BaseRemoveAt(index);
        }
        finally
        {
            _lock.ReleaseWrite();
        }
    }

    /// <summary>
    /// Removes all objects from the application state collection.
    /// </summary>
    public void Clear()
    {
        _lock.AcquireWrite();
        try
        {
            BaseClear();
        }
        finally
        {
            _lock.ReleaseWrite();
        }
    }

    /// <summary>
    /// Removes all objects from the application state collection.
    /// </summary>
    public void RemoveAll() => Clear();

    /// <summary>
    /// Gets an application state object by name.
    /// </summary>
    public object? Get(string name)
    {
        _lock.AcquireRead();
        try
        {
            return BaseGet(name);
        }
        finally
        {
            _lock.ReleaseRead();
        }
    }


    /// <summary>
    /// Gets or sets a single application state object.</para>
    /// </summary>
    [DisallowNull]
    public object? this[string name]
    {
        get { return Get(name); }
        set { Set(name, value); }
    }

    /// <summary>
    /// Gets a single application state object by index.
    /// </summary>
    public object? Get(int index)
    {
        _lock.AcquireRead();
        try
        {
            return BaseGet(index);
        }
        finally
        {
            _lock.ReleaseRead();
        }
    }

    /// <summary>
    /// Gets an application state object name by index.
    /// </summary>
    public string? GetKey(int index)
    {
        _lock.AcquireRead();
        try
        {
            return BaseGetKey(index);
        }
        finally
        {
            _lock.ReleaseRead();
        }
    }


    /// <summary>
    /// Gets an application state object by index.
    /// </summary>
    public object? this[int index] => Get(index);

    /// <summary>
    /// Gets all application state object names in collection.
    /// </summary>
    [SuppressMessage("Performance", "CA1819:Properties should not return arrays", Justification = Constants.ApiFromAspNet)]
    public string?[]? AllKeys
    {
        get
        {
            _lock.AcquireRead();
            try
            {
                return BaseGetAllKeys();
            }
            finally
            {
                _lock.ReleaseRead();
            }
        }
    }

    /// <summary>
    /// Locks access to all application state variables. Facilitates access synchronization.
    /// </summary>
    public void Lock() => _lock.AcquireWrite();

    /// <summary>
    /// Unocks access to all application state variables. Facilitates access synchronization.
    /// </summary>
    public void UnLock() => _lock.ReleaseWrite();

    // 4.8 released a lock the request still held once the request left the thread (ThreadContext / HttpApplication.EnsureUnLock).
    internal void EnsureUnLock() => _lock.EnsureReleaseWrite();

    // 4.8's HttpApplicationStateLock: a reader/writer lock where the writer may re-enter Lock() and may read and write while it
    // holds the lock, and where UnLock() by anyone but the holder does nothing. 4.8 tied the holder to the thread; requests here
    // can move between threads across awaits, so the holder is the request (or the thread outside a request).
    private sealed class StateLock
    {
        private readonly object _gate = new();
        private object? _owner;
        private int _recursion;
        private int _readers;

        private static object CurrentOwner()
            => (object?)Hosting.HostingEnvironmentAccessor.HttpContextAccessor.HttpContext ?? Thread.CurrentThread;

        public void AcquireRead()
        {
            var me = CurrentOwner();
            lock (_gate)
            {
                if (ReferenceEquals(_owner, me)) return;
                while (_owner is not null) Monitor.Wait(_gate);
                _readers++;
            }
        }

        public void ReleaseRead()
        {
            var me = CurrentOwner();
            lock (_gate)
            {
                if (ReferenceEquals(_owner, me)) return;
                if (_readers > 0 && --_readers == 0) Monitor.PulseAll(_gate);
            }
        }

        public void AcquireWrite()
        {
            var me = CurrentOwner();
            lock (_gate)
            {
                if (ReferenceEquals(_owner, me)) { _recursion++; return; }
                while (_owner is not null || _readers > 0) Monitor.Wait(_gate);
                _owner = me;
                _recursion = 1;
            }
        }

        public void ReleaseWrite()
        {
            var me = CurrentOwner();
            lock (_gate)
            {
                if (!ReferenceEquals(_owner, me)) return;
                if (--_recursion == 0) { _owner = null; Monitor.PulseAll(_gate); }
            }
        }

        public void EnsureReleaseWrite()
        {
            var me = CurrentOwner();
            lock (_gate)
            {
                if (!ReferenceEquals(_owner, me)) return;
                _owner = null; _recursion = 0; Monitor.PulseAll(_gate);
            }
        }
    }

    /// <summary>
    /// HttpApplication does not implement IDisposable since that wouldn't work for a .NET Standard build
    /// </summary>
    internal void Dispose()
    {
        // Nothing to release: the lock holds no OS handles.
    }
}
