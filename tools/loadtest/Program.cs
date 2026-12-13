// Load and concurrency checks for the MVC 6 host: many virtual users at once, each with its own cookies, and every
// response checked for correctness (session isolation and locking, forms auth, output cache, deterministic pages).
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;

string B = args.Length > 0 ? args[0] : "http://127.0.0.1:5080";
int users = args.Length > 1 ? int.Parse(args[1]) : 200;
int rounds = args.Length > 2 ? int.Parse(args[2]) : 20;
var failures = new ConcurrentBag<string>();
long requests = 0;
var latencies = new ConcurrentBag<double>();
var byUrl = new ConcurrentDictionary<string, ConcurrentBag<double>>();
var cachedBodies = new ConcurrentDictionary<string, byte>();

HttpClient NewClient(CookieContainer jar, bool follow = false) =>
  new(new SocketsHttpHandler { CookieContainer = jar, AllowAutoRedirect = follow, MaxConnectionsPerServer = 64, PooledConnectionLifetime = TimeSpan.FromMinutes(5) }) { BaseAddress = new Uri(B), Timeout = TimeSpan.FromSeconds(60) };

async Task<(HttpStatusCode, string, HttpResponseMessage)> Get(HttpClient c, string url, HttpContent post = null) {
  var sw = Stopwatch.StartNew();
  HttpResponseMessage r = post == null ? await c.GetAsync(url) : await c.PostAsync(url, post);
  string body = await r.Content.ReadAsStringAsync();
  latencies.Add(sw.Elapsed.TotalMilliseconds);
  byUrl.GetOrAdd(url.Split('?')[0], _ => new()).Add(sw.Elapsed.TotalMilliseconds);
  Interlocked.Increment(ref requests);
  return (r.StatusCode, body, r);
}
void Fail(string what) { if (failures.Count < 200) failures.Add(what); }

// Baselines for pages whose output doesn't change between requests.
string[] stable = { "/", "/products/42", "/Home/Data?count=2", "/Home/Crumbs", "/Home/Resource?culture=fr-CA", "/Platform/Config", "/Content/site.css", "/Home/Search?q=%3Cb%3E" };
var baseline = new Dictionary<string, (HttpStatusCode, string)>();
using (var c = NewClient(new CookieContainer())) {
  foreach (var u in stable) {
    var a = await Get(c, u); var b = await Get(c, u);
    if (a.Item2 == b.Item2) baseline[u] = (a.Item1, a.Item2);
    else Console.WriteLine($"not deterministic, status only: {u}");
  }
}
string cachedOnce;
using (var c = NewClient(new CookieContainer())) cachedOnce = (await Get(c, "/Home/Cached?id=7")).Item2;

async Task User(int id) {
  var jar = new CookieContainer();
  using var c = NewClient(jar);
  bool signedIn = id % 3 == 0;
  if (signedIn) {
    var (st, _, resp) = await Get(c, "/Account/Login", new FormUrlEncodedContent(new Dictionary<string, string> { ["userName"] = "ada", ["password"] = "lovelace" }));
    if (st != HttpStatusCode.Found) Fail($"user {id}: login gave {(int)st}");
  }
  int expected = 0;
  var rnd = new Random(id);
  for (int r = 0; r < rounds; r++) {
    // Session: strictly increasing per user, never another user's value.
    var (s1, b1, _) = await Get(c, "/Platform/Counter");
    expected++;
    if (b1 != $"count {expected} list {expected}") Fail($"user {id} round {r}: session gave '{b1}', expected count {expected}");
    // Auth.
    var (s2, b2, r2) = await Get(c, "/Home/Secret");
    if (signedIn ? b2 != "Secret for ada (Forms)" : s2 != HttpStatusCode.Found) Fail($"user {id}: Secret gave {(int)s2} '{Trim(b2)}'");
    // Output cache: one cached body for everyone.
    var (_, b3, _) = await Get(c, "/Home/Cached?id=7");
    // The entry lives 60 s (Duration=60), so the body may change once per minute, never per request.
    if (!b3.StartsWith("Cached 7 at ")) Fail($"user {id}: output cache gave '{b3}'"); else cachedBodies.TryAdd(b3, 0);
    // A random stable page.
    var u = stable[rnd.Next(stable.Length)];
    var (s4, b4, _) = await Get(c, u);
    if (baseline.TryGetValue(u, out var bl) ? (s4 != bl.Item1 || b4 != bl.Item2) : s4 != HttpStatusCode.OK) Fail($"user {id}: {u} gave {(int)s4}, body differs from baseline");
  }
  // Same session, parallel requests: 4.8 locks a read/write session per request, so ten at once must still count 1..10 in some order.
  var parallel = await Task.WhenAll(Enumerable.Range(0, 10).Select(_ => Get(c, "/Platform/Counter")));
  var counts = parallel.Select(p => p.Item2).OrderBy(x => int.Parse(x.Split(' ')[1])).ToArray();
  for (int k = 0; k < 10; k++) if (counts[k] != $"count {expected + k + 1} list {expected + k + 1}") { Fail($"user {id}: parallel same-session counts {string.Join(", ", counts)}"); break; }
}
static string Trim(string s) => s.Length > 80 ? s[..80] : s;

var total = Stopwatch.StartNew();
await Task.WhenAll(Enumerable.Range(1, users).Select(User));
total.Stop();
var lat = latencies.OrderBy(x => x).ToArray();
double P(double q) => lat[(int)Math.Min(lat.Length - 1, q * lat.Length)];
Console.WriteLine($"{users} users x {rounds} rounds: {requests} requests in {total.Elapsed.TotalSeconds:F1} s ({requests / total.Elapsed.TotalSeconds:F0}/s); p50 {P(0.5):F1} ms, p95 {P(0.95):F1} ms, p99 {P(0.99):F1} ms");
var allowed = (int)Math.Ceiling(total.Elapsed.TotalSeconds / 60) + 1;
if (cachedBodies.Count > allowed) Fail($"output cache produced {cachedBodies.Count} bodies in {total.Elapsed.TotalSeconds:F0} s (at most {allowed} expected)");
Console.WriteLine($"output cache: {cachedBodies.Count} distinct bodies in {total.Elapsed.TotalSeconds:F0} s");
foreach (var (u, l) in byUrl.OrderByDescending(kv => kv.Value.Max())) { var a = l.OrderBy(x => x).ToArray(); Console.WriteLine($"  {u}: n={a.Length} p50 {a[a.Length / 2]:F0} ms p95 {a[(int)(a.Length * 0.95)]:F0} ms max {a[^1]:F0} ms"); }
Console.WriteLine($"failures: {failures.Count}");
foreach (var f in failures.Take(30)) Console.WriteLine("  " + f);
return failures.IsEmpty ? 0 : 1;
