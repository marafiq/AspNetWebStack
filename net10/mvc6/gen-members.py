#!/usr/bin/env python3
# Closes member gaps on the *Base and *Wrapper types from the member-level contract diff (/tmp/mmissing+.txt, made by contract-diff.sh).
# Base members are virtual and throw NotImplementedException, exactly as in 4.8. Wrapper members forward to the wrapped object.
# Output: adapters/Core/Generated48/<Type>.g.cs; the classes are made partial. Prints what it could not generate.
import re, os, sys, glob, collections
ROOT = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(ROOT, 'adapters/Core/Generated48')
os.makedirs(OUT, exist_ok=True)
ours = set(l.rstrip('\n') for l in open('/tmp/mours.txt'))

# Members the concrete 4.8 type implements explicitly (the 4.8 wrapper casts).
EXPLICIT_ICOLLECTION = {('HttpFileCollectionWrapper', 'IsSynchronized'), ('HttpFileCollectionWrapper', 'SyncRoot')}
STATIC_ON_CONCRETE = {('HttpResponseWrapper', 'RemoveOutputCacheItem'),
                      ('HttpContextWrapper', 'GetGlobalResourceObject'), ('HttpContextWrapper', 'GetLocalResourceObject')}
# Wrapper bodies that 4.8 writes differently from a plain forward (format: {f} is the wrapped field, {a} the call arguments).
WRAPPER_BODY = {
    ('HttpSessionStateWrapper', 'Contents'): 'this',
    ('HttpApplicationStateWrapper', 'Contents'): 'this',
    ('HttpSessionStateWrapper', 'StaticObjects'): 'new global::System.Web.HttpStaticObjectsCollectionWrapper({f}.StaticObjects)',
    ('HttpApplicationStateWrapper', 'StaticObjects'): 'new global::System.Web.HttpStaticObjectsCollectionWrapper({f}.StaticObjects)',
    ('HttpBrowserCapabilitiesWrapper', 'CompareFilters'): '{f}.CompareFiltersCore({a})',
    ('HttpBrowserCapabilitiesWrapper', 'EvaluateFilter'): '{f}.EvaluateFilterCore({a})',
}

def cs(t):
    if t == 'System.Void': return 'void'
    t = t.replace('+', '.')
    t = re.sub(r'`\d+', '', t)
    m = re.match(r'^(System\.(Void|Boolean|Byte|SByte|Char|Int16|UInt16|Int32|UInt32|Int64|UInt64|Single|Double|Object|String))(\[\])?$', t)
    if m: return 'global::' + t
    return 'global::' + re.sub(r'([<,])\s*', lambda x: x.group(1) + 'global::', t) if not t.startswith('!') else t

def split_params(s):
    out, depth, cur = [], 0, ''
    for ch in s:
        if ch == '<': depth += 1
        if ch == '>': depth -= 1
        if ch == ',' and depth == 0: out.append(cur); cur = ''
        else: cur += ch
    if cur: out.append(cur)
    return out

rx = re.compile(r'^(?P<type>[^:]+)::(?P<static>static )?(?P<name>[^(]+)\((?P<params>.*)\):(?P<ret>[^\t]*)\t(?P<names>[^\t]*)\t?(?P<flags>.*)$')
by_type = collections.defaultdict(list)
for line in open('/tmp/mmissing+.txt'):
    line = line.rstrip('\n')
    m = rx.match(line)
    if m: by_type[m['type']].append(m)

def source_of(short):
    for f in glob.glob(os.path.join(ROOT, 'adapters/Core/**/*.cs'), recursive=True):
        if '/Generated' in f or '/obj/' in f or '/bin/' in f: continue
        s = open(f).read()
        if re.search(r'\bclass ' + short + r'\b', s): return f
    return None

def wrapped_field(src):
    m = re.search(r'private readonly (\w+) (_\w+);', open(src).read())
    return m.group(2) if m else None

manual = []
# types that live in System.Web (Web Forms, web sockets, page instrumentation): members using them are added there by hand
UNAVAILABLE = re.compile(r'System\.Web\.(UI|WebSockets|Instrumentation)\.')
for typ, members in sorted(by_type.items()):
    short = typ.split('.')[-1]
    if typ in ('System.Web.Configuration.HttpCapabilitiesBase', 'System.Web.Hosting.VirtualFileBase'): continue  # real classes in 4.8, done by hand
    kind = 'base' if short.endswith('Base') else 'wrapper' if short.endswith('Wrapper') else None
    if not kind: continue
    src = source_of(short)
    if not src: manual.append(f'{typ}: source not found'); continue
    s = open(src).read()
    if not re.search(r'partial class ' + short + r'\b', s):
        s = re.sub(r'\b((?:public|internal)(?: abstract| sealed)?) class ' + short + r'\b', r'\1 partial class ' + short, s, count=1)
        open(src, 'w').write(s)
    field = wrapped_field(src) if kind == 'wrapper' else None
    props = collections.OrderedDict(); events = collections.OrderedDict(); methods = []
    for m in members:
        name, static = m['name'], bool(m['static'])
        if name == '.ctor' or static: manual.append(f'{typ}::{"static " if static else ""}{name}'); continue
        ps = split_params(m['params']); ns = m['names'].split(',') if m['names'] else []
        if UNAVAILABLE.search(m['params'] + ' ' + m['ret']): manual.append(f'{typ}::{name} uses a type outside this assembly'); continue
        if name.startswith('get_') or name.startswith('set_'):
            pn = name[4:]; key = (pn, tuple(ps if name.startswith('get_') else ps[:-1]))
            p = props.setdefault(key, {'type': None, 'get': False, 'set': False, 'idx': (ps if name.startswith('get_') else ps[:-1]), 'names': (ns if name.startswith('get_') else ns[:-1])})
            p['type'] = m['ret'] if name.startswith('get_') else ps[-1]
            p['get' if name.startswith('get_') else 'set'] = True
        elif name.startswith('add_') or name.startswith('remove_'):
            events[name.split('_', 1)[1]] = ps[0]
        else:
            methods.append((name, ps, ns, m['ret']))
    body = []
    def thr(): return 'throw new global::System.NotImplementedException()'
    for (pn, _), p in props.items():
        # a property whose other accessor already exists cannot be completed from a partial file
        other = ('set_' if p['get'] else 'get_') + pn
        if not (p['get'] and p['set']) and any(l.startswith(f'{typ}::{other}(') for l in ours):
            manual.append(f'{typ}::{pn} needs its {"getter" if p["get"] else "setter"} added by hand'); continue
        t = cs(p['type'])
        if pn == 'Item' and p['idx']:
            sig = 'this[' + ', '.join(f'{cs(a)} {n}' for a, n in zip(p['idx'], p['names'])) + ']'
            target = f'{field}[' + ', '.join(p['names']) + ']'
        else:
            sig = pn; target = f'{field}.{pn}'
        mod = 'public virtual' if kind == 'base' else 'public override'
        acc = []
        if kind != 'base' and (short, pn) in EXPLICIT_ICOLLECTION: target = f'((global::System.Collections.ICollection){field}).{pn}'
        if kind != 'base' and (short, pn) in WRAPPER_BODY: target = WRAPPER_BODY[(short, pn)].format(f=field, a='')
        if p['get']: acc.append('get => ' + (thr() if kind == 'base' else target) + ';')
        if p['set']: acc.append('set => ' + (thr() if kind == 'base' else f'{target} = value') + ';')
        body.append(f'    {mod} {t} {sig} {{ {" ".join(acc)} }}')
    for en, et in events.items():
        mod = 'public virtual' if kind == 'base' else 'public override'
        acc = f'add => {thr()}; remove => {thr()};' if kind == 'base' else f'add => {field}.{en} += value; remove => {field}.{en} -= value;'
        body.append(f'    {mod} event {cs(et)} {en} {{ {acc} }}')
    for name, ps, ns, ret in methods:
        args = []
        for a, n in zip(ps, ns):
            if a.endswith('&'): args.append((('out ' if n.startswith('out ') else 'ref ') + cs(a[:-1]), n.replace('out ', '')))
            else: args.append((cs(a), n))
        decl = ', '.join(f'{a} {n}' for a, n in args)
        call = ', '.join((a.split(' ')[0] + ' ' if a.startswith(('out ', 'ref ')) else '') + n for a, n in args)
        mod = 'public virtual' if kind == 'base' else 'public override'
        if kind == 'base': b = thr()
        else:
            # 4.8 wrappers adapt Action<HttpContextBase> callbacks to the concrete Action<HttpContext> (HttpContextWrapper.WrapCallback).
            call = ', '.join(f'__c => {n}(new global::System.Web.HttpContextWrapper(__c))' if a == 'global::System.Action<global::System.Web.HttpContextBase>' else
                             ((a.split(' ')[0] + ' ' if a.startswith(('out ', 'ref ')) else '') + n) for a, n in args)
            # Members that are static on the concrete type but instance on the Base type.
            target = f'global::{typ.replace("Wrapper", "")}' if (short, name) in STATIC_ON_CONCRETE else field
            b = f'{target}.{name}({call})'
            if (short, name) in WRAPPER_BODY: b = WRAPPER_BODY[(short, name)].format(f=field, a=call)
        body.append(f'    {mod} {cs(ret)} {name}({decl}) => {b};')
    ns_ = typ.rsplit('.', 1)[0]
    with open(os.path.join(OUT, short + '.g.cs'), 'w') as f:
        f.write(f'// Generated by gen-members.py from the .NET Framework 4.8 reference assemblies. Do not edit.\n#nullable disable\nnamespace {ns_};\n\npublic partial class {short}\n{{\n' + '\n'.join(body) + '\n}\n')
    print(f'{typ}: {len(body)} members')
for x in manual: print('MANUAL', x)
