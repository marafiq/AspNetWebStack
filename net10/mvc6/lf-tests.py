# The MVC 5.3 tests were written on Windows, where Environment.NewLine is "\r\n" and both are mixed freely.
# On Linux Environment.NewLine is "\n", so literal "\r\n" in test code becomes "\n" to keep each test self-consistent.
import os,re,sys
n=0
for d,_,fs in os.walk(sys.argv[1]):
    if '/bin' in d or '/obj' in d: continue
    for f in fs:
        if f.endswith('.cs') and 'TestFiles' not in d:
            p=os.path.join(d,f); s=open(p,encoding='utf-8-sig').read()
            t=s.replace('\\r\\n','\\n')
            if t!=s: open(p,'w',encoding='utf-8').write(t); n+=1
print("files changed",n)
