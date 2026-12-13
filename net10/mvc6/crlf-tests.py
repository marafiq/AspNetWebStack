# Checks out the test sources the way Git does on Windows (core.autocrlf=true): text files get CRLF line endings.
import os,sys
root=sys.argv[1]; n=0
for d,_,fs in os.walk(root):
    if '/bin' in d or '/obj' in d: continue
    for f in fs:
        if os.path.splitext(f)[1].lower() in ('.cs','.cshtml','.vbhtml','.vb','.txt','.html','.htm','.xml','.config','.resx','.json','.js','.css'):
            p=os.path.join(d,f); b=open(p,'rb').read()
            nb=b.replace(b'\r\n',b'\n').replace(b'\n',b'\r\n')
            if nb!=b: open(p,'wb').write(nb); n+=1
print("converted",n)
