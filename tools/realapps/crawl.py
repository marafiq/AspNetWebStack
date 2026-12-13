#!/usr/bin/env python3
# Starts one upgraded app (dotnet bin/Release/net10.0/<app>.dll, from the app folder), crawls it from / (links, scripts, styles, images, GET forms), and reports
# every URL that failed: 5xx, or a page showing the error screen. Database-unreachable errors are reported separately.
import sys, os, re, time, subprocess, urllib.request, urllib.error, urllib.parse, html, json
app = sys.argv[1]; port = int(sys.argv[2]) if len(sys.argv) > 2 else 5090
limit = int(sys.argv[3]) if len(sys.argv) > 3 else 80
base = f'http://127.0.0.1:{port}'
import hashlib
from html.parser import HTMLParser
class Forms(HTMLParser):
    # Collects POST forms with their fields, so the crawl can submit each one once.
    def __init__(self): super().__init__(); self.forms = []; self.cur = None; self.sel = None; self.ta = None
    def handle_starttag(self, tag, a):
        a = dict(a)
        if tag == 'form':
            self.cur = {'action': a.get('action') or '', 'method': (a.get('method') or 'get').lower(), 'fields': []} ; self.forms.append(self.cur)
        elif self.cur is None: return
        elif tag == 'button' and a.get('name') and (a.get('type') or 'submit').lower() == 'submit':
            # The first named submit button is the one a user would press: browsers send its name and value.
            if not self.cur.get('submitter'): self.cur['submitter'] = True; self.cur['fields'].append((a['name'], 'submit', a.get('value', '')))
        elif tag == 'input' and a.get('name'):
            t = (a.get('type') or 'text').lower()
            if t in ('submit', 'image'):
                if not self.cur.get('submitter'): self.cur['submitter'] = True; self.cur['fields'].append((a['name'], 'submit', a.get('value', '')))
                return
            if t in ('button', 'reset', 'file'): return
            if t in ('checkbox', 'radio') and any(f[0] == a['name'] for f in self.cur['fields']): return
            self.cur['fields'].append((a['name'], t, a.get('value')))
        elif tag == 'select' and a.get('name'): self.sel = [a['name'], 'select', None]; self.cur['fields'].append(self.sel)
        elif tag == 'option' and self.sel is not None and self.sel[2] is None:
            # Browsers send an option's text when it has no value attribute.
            # A user picks a real option, so skip the empty placeholder ("-- choose --").
            if 'value' in a:
                if a['value'] != '': self.sel[2] = a['value']
            else: self.opt = True
        elif tag == 'textarea' and a.get('name'): self.cur['fields'].append((a['name'], 'textarea', None))
    def handle_data(self, data):
        if getattr(self, 'opt', False) and self.sel is not None and self.sel[2] is None and data.strip(): self.sel[2] = data.strip(); self.opt = False
    def handle_endtag(self, tag):
        if tag == 'form': self.cur = None
        elif tag == 'select': self.sel = None
def sample(name, t, v):
    n = name.lower()
    if v not in (None, '') and t in ('hidden', 'checkbox', 'radio', 'select', 'submit'): return v
    if t == 'hidden': return v or ''
    if 'email' in n or t == 'email': return 'ada@example.com'
    if 'password' in n or t == 'password': return 'P@ssw0rd!23'
    if 'date' in n or t == 'date': return '2026-01-15'
    if t in ('number', 'range') or re.search(r'(^|\.)(id|age|price|quantity|count|amount|year)$', n): return '1'
    if t == 'checkbox': return 'true'
    if 'url' in n or t == 'url': return 'http://example.com/'
    return v or 'Test'
LOGDIR = os.path.join(os.environ.get('WORK', '/tmp/mvc6-realapps'), 'logs'); os.makedirs(LOGDIR, exist_ok=True)
import glob
_rc = [f for f in glob.glob(os.path.join(app, 'bin', 'Release', 'net10.0', '*.runtimeconfig.json'))]
DLL = _rc[0][:-len('.runtimeconfig.json')] + '.dll'
LOGF = os.path.join(LOGDIR, app.split('/src/')[-1].replace('/', '_').replace(' ', '') + '.log'); log = open(LOGF, 'w')
p = subprocess.Popen(['dotnet', DLL, '--urls', base], stdout=log, stderr=subprocess.STDOUT, cwd=app)
class NoRedirect(urllib.request.HTTPRedirectHandler):
    def redirect_request(self, *a, **k): return None
opener = urllib.request.build_opener(NoRedirect, urllib.request.HTTPCookieProcessor())
def get(u, data=None):
    try:
        r = opener.open(base + u, data=data, timeout=60); return r.status, r.headers, r.read()
    except urllib.error.HTTPError as e: return e.code, e.headers, e.read()
    except Exception as e: return 0, {}, str(e).encode()
up = False
for i in range(120):
    time.sleep(0.5)
    if p.poll() is not None: break
    s, _, _ = get('/__ping')
    if s: up = True; break
res = {'log': LOGF, 'app': app, 'started': up, 'pages': 0, 'posts': 0, 'fail': [], 'db': [], 'codes': {}}
def classify(u, s, text):
    if s >= 500 or s == 0:
        t = re.search(r'<title>(.*?)</title>', text, re.S)
        msg = html.unescape(t.group(1).strip()) if t else text[:300]
        exd = re.search(r'Exception Details:</b>\s*([^<]*)', text)
        if exd: msg = html.unescape(exd.group(1).strip())[:400]
        (res['db'] if re.search(r'SqlException|establishing a connection to SQL Server|LocalDB|provider did not return a ProviderManifestToken|Login failed|attachdbfilename|ADO.NET provider with invariant name \S{0,8}System.Data.SqlClient|needs a SQL Server data provider', text) else res['fail']).append((u, s, msg))
if not up:
    log.flush(); res['fail'].append(('startup', open(LOGF).read()[-1500:]))
else:
    seen = set(['/']); queue = ['/']; postseen = set(); forms = []
    # Seed every parameterless public action found in the app's controllers (GET), so small apps with few links are covered.
    for root, _, files in os.walk(app):
        if '/bin' in root or '/obj' in root: continue
        for fn in files:
            if not fn.endswith('Controller.cs'): continue
            src = open(os.path.join(root, fn), encoding='utf-8', errors='replace').read()
            ctrl = fn[:-len('Controller.cs')]
            area = re.search(r'/Areas/([^/]+)/', os.path.join(root, fn))
            for m in re.finditer(r'(\[[^\]]*\]\s*)*public\s+(?:async\s+)?(?:virtual\s+)?[\w<>\.]+\s+(\w+)\s*\(\s*\)', src):
                attrs = m.group(0)
                if 'HttpPost' in attrs or 'NonAction' in attrs or 'ChildActionOnly' in attrs: continue
                name = m.group(2)
                if name in ('Dispose', 'ToString', 'GetHashCode'): continue
                u = ('/' + area.group(1) if area else '') + f'/{ctrl}/{name}'
                if u not in seen: seen.add(u); queue.append(u)
    while queue and res['pages'] < limit:
        u = queue.pop(0); s, h, b = get(u); res['pages'] += 1
        res['codes'][str(s)] = res['codes'].get(str(s), 0) + 1
        text = b.decode('utf-8', 'replace')
        classify(u, s, text)
        if 'html' in (h.get('Content-Type') or ''):
            fp = Forms()
            try: fp.feed(text)
            except Exception: pass
            for f in fp.forms:
                if f['method'] != 'post': continue
                act = urllib.parse.urljoin(base + u, html.unescape(f['action']) or u)
                if not act.startswith(base): continue
                key = act + '|' + ','.join(sorted(x[0] for x in f['fields']))
                if key not in postseen: postseen.add(key); forms.append((u, act[len(base):] or '/', f['fields']))
        if s in (301, 302, 303, 307, 308) and h.get('Location'):
            links = [h.get('Location')]
        elif 'html' in (h.get('Content-Type') or ''):
            links = re.findall(r'(?:href|src)\s*=\s*["\']([^"\'#]+)', text)
            # GET forms are followed as links; POST forms are submitted once each, below.
            links += [m.group(1) for m in re.finditer(r'<form[^>]*action\s*=\s*["\']([^"\']+)["\'][^>]*>', text, re.I) if not re.search(r'method\s*=\s*["\']?post', m.group(0), re.I)]
        else: links = []
        for l in links:
            l = html.unescape(l)
            full = urllib.parse.urljoin(base + u, l)
            if not full.startswith(base): continue
            path = full[len(base):] or '/'
            if path not in seen: seen.add(path); queue.append(path)
    # Submit each POST form once, from a fresh GET of its page so the anti-forgery token and cookie are current.
    for page, act, fields in forms[:60]:
        s0, h0, b0 = get(page); fp = Forms()
        try: fp.feed(b0.decode('utf-8', 'replace'))
        except Exception: pass
        fresh = {x[0]: x[2] for f in fp.forms for x in f['fields'] if x[1] == 'hidden'}
        data = urllib.parse.urlencode([(n, fresh.get(n) if t == 'hidden' and n in fresh else sample(n, t, v)) for n, t, v in fields]).encode()
        s, h, b = get(act, data); res['posts'] += 1
        res['codes']['POST ' + str(s)] = res['codes'].get('POST ' + str(s), 0) + 1
        classify('POST ' + act, s, b.decode('utf-8', 'replace'))
p.terminate()
try: p.wait(10)
except Exception: p.kill()
print(json.dumps(res))
