// 4.8's default <sessionState mode="InProc">: live objects kept in memory per session (no serialization, so any type works),
// an exclusive lock per session for writing requests, sliding expiry after Timeout minutes, the ASP.NET_SessionId cookie, and
// Session_End when a session expires or is abandoned.
#pragma warning disable SYSWEB0001
#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using System.Web;
using System.Web.SessionState;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.SystemWebAdapters.Features;
using Microsoft.Extensions.Caching.Memory;

namespace Microsoft.AspNetCore.SystemWebAdapters.SessionState.InProc;

internal sealed class InProcSessionManager : ISessionManager, IDisposable
{
    private readonly MemoryCache _cache = new(new MemoryCacheOptions { ExpirationScanFrequency = TimeSpan.FromSeconds(30) });
    private (string CookieName, int Timeout)? _settings;

    private (string CookieName, int Timeout) Current => _settings ??= SessionStateHooks.InProcSettings?.Invoke() ?? ("ASP.NET_SessionId", 20);

    public async Task<ISessionState> CreateAsync(HttpContextCore context, SessionAttribute metadata)
    {
        var (cookieName, timeout) = Current;
        var id = context.Request.Cookies[cookieName];
        Item? item = null;
        var isNew = false;

        if (id is not null && IsValidId(id))
        {
            _cache.TryGetValue(id, out item);
        }

        if (item is null)
        {
            // 4.8 reuses a valid id the client sent (regenerateExpiredSessionId=false is the default only for cookieless; for cookies the
            // id is reused) and otherwise creates a 24-character id.
            id = id is not null && IsValidId(id) ? id : CreateId();
            item = new Item(id, timeout);
            isNew = true;
        }

        if (!metadata.IsReadOnly)
        {
            await item.Lock.WaitAsync(context.RequestAborted);
        }

        var state = new State(this, item, metadata.IsReadOnly, isNew, !metadata.IsReadOnly);

        if (isNew)
        {
            var cookieId = id;
            context.Response.OnStarting(() =>
            {
                if (state.ShouldIssueCookie)
                {
                    context.Response.Cookies.Append(cookieName, cookieId, new CookieOptions { HttpOnly = true, Path = "/", SameSite = Microsoft.AspNetCore.Http.SameSiteMode.Lax });
                }

                return Task.CompletedTask;
            });
        }

        return state;
    }

    private void Store(Item item)
        => _cache.Set(item.Id, item, new MemoryCacheEntryOptions { SlidingExpiration = TimeSpan.FromMinutes(Math.Max(1, item.Timeout)) }
            .RegisterPostEvictionCallback((_, value, reason, _) =>
            {
                if (reason is EvictionReason.Expired or EvictionReason.Capacity)
                {
                    End((Item)value!);
                }
            }));

    private void Abandon(Item item)
    {
        _cache.Remove(item.Id);
        End(item);
    }

    private static void End(Item item)
    {
        try
        {
            var feature = new EndFeature();
            feature.State = new State(null, item, isReadOnly: true, isNew: false, holdsLock: false);
            HttpApplication.EndSession(new HttpSessionState(feature));
        }
        catch
        {
            // Session_End errors were swallowed by 4.8 too (logged to the event log).
        }
    }

    private static string CreateId()
    {
        // 4.8's SessionIDManager: 15 random bytes as 24 lower-case base32 characters.
        const string chars = "abcdefghijklmnopqrstuvwxyz012345";
        Span<byte> bytes = stackalloc byte[15];
        RandomNumberGenerator.Fill(bytes);
        var result = new char[24];
        int bit = 0;
        for (int i = 0; i < 24; i++)
        {
            int value = 0;
            for (int b = 0; b < 5; b++, bit++)
            {
                value = (value << 1) | ((bytes[bit / 8] >> (7 - bit % 8)) & 1);
            }
            result[i] = chars[value];
        }
        return new string(result);
    }

    private static bool IsValidId(string id) => id.Length == 24 && id.All(c => c is (>= 'a' and <= 'z') or (>= '0' and <= '5'));

    public void Dispose() => _cache.Dispose();

    private sealed class Item
    {
        public Item(string id, int timeout)
        {
            Id = id;
            Timeout = timeout;
        }

        public string Id { get; }

        public int Timeout { get; set; }

        public bool Stored { get; set; }

        public SemaphoreSlim Lock { get; } = new(1, 1);

        // 4.8's SessionStateItemCollection keeps insertion order and compares keys case-insensitively.
        public List<KeyValuePair<string, object?>> Values { get; } = new();
    }

    private sealed class EndFeature : ISessionStateFeature
    {
        public SessionStateBehavior Behavior { get; set; } = SessionStateBehavior.ReadOnly;

        public bool IsPreLoad => true;

        public HttpSessionState? Session => State is null ? null : new HttpSessionState(this);

        public ISessionState? State { get; set; }
    }

    private sealed class State : ISessionState
    {
        private readonly InProcSessionManager? _owner;
        private readonly Item _item;
        private bool _holdsLock;

        public State(InProcSessionManager? owner, Item item, bool isReadOnly, bool isNew, bool holdsLock)
        {
            _owner = owner;
            _item = item;
            IsReadOnly = isReadOnly;
            IsNewSession = isNew;
            _holdsLock = holdsLock;
        }

        public bool ShouldIssueCookie => !IsAbandoned && (_item.Stored || _item.Values.Count > 0);

        public string SessionID => _item.Id;

        public bool IsReadOnly { get; }

        public int Timeout
        {
            get => _item.Timeout;
            set => _item.Timeout = value;
        }

        public bool IsNewSession { get; }

        public int Count => _item.Values.Count;

        public bool IsSynchronized => false;

        public object SyncRoot => _item;

        public bool IsAbandoned { get; set; }

        public object? this[string key]
        {
            get
            {
                var i = IndexOf(key);
                return i < 0 ? null : _item.Values[i].Value;
            }
            set
            {
                var i = IndexOf(key);
                if (i < 0)
                {
                    _item.Values.Add(new(key, value));
                }
                else
                {
                    _item.Values[i] = new(_item.Values[i].Key, value);
                }
            }
        }

        private int IndexOf(string key) => _item.Values.FindIndex(p => string.Equals(p.Key, key, StringComparison.OrdinalIgnoreCase));

        public void Remove(string key)
        {
            var i = IndexOf(key);
            if (i >= 0)
            {
                _item.Values.RemoveAt(i);
            }
        }

        public void Clear() => _item.Values.Clear();

        public IEnumerable<string> Keys => _item.Values.Select(p => p.Key).ToList();

        public Task CommitAsync(CancellationToken token)
        {
            if (_owner is null)
            {
                return Task.CompletedTask;
            }

            if (IsAbandoned)
            {
                if (_item.Stored)
                {
                    _item.Stored = false;
                    _owner.Abandon(_item);
                }
            }
            else if (_item.Stored || _item.Values.Count > 0)
            {
                // 4.8 InProc stores a new session only once it holds something (or Session_Start ran), then refreshes its expiry.
                _item.Stored = true;
                _owner.Store(_item);
            }

            return Task.CompletedTask;
        }

        public void Dispose()
        {
            if (_holdsLock)
            {
                _holdsLock = false;
                _item.Lock.Release();
            }
        }
    }
}
