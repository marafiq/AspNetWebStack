import re,collections,html,sys,glob
c=collections.Counter(); ex={}
for f in sys.argv[1:]:
    t=open(f).read()
    for name,m,st in re.findall(r'<UnitTestResult [^>]*testName="([^"]+)"[^>]*outcome="Failed".*?<Message>(.*?)</Message>\s*(?:<StackTrace>(.*?)</StackTrace>)?',t,re.S):
        frames=[l.strip() for l in html.unescape(st or '').split('\n') if l.strip().startswith('at ') and 'TestCommon' not in l and 'Xunit' not in l]
        msg=html.unescape(m).strip().split('\n')[0][:120]
        fr=frames[0].split(' in ')[0][3:110] if frames else ''
        key=msg+' @ '+fr
        c[key]+=1; ex.setdefault(key,[]).append(name.split('.')[-1])
for k,v in c.most_common(int(__import__('os').environ.get('N','30'))): print(v,k,'\n     e.g.',ex[k][:2])
