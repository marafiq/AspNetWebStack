# Runs MVC 5.3's tests the way they run on Windows: files checked out with CRLF (git autocrlf),
# and the tests' own Environment.NewLine / StringWriter newlines pinned to "\r\n". Product code is not touched.
import os,sys,re
root=sys.argv[1]; n=0
for d,_,fs in os.walk(root):
    if '/bin' in d or '/obj' in d: continue
    for f in fs:
        p=os.path.join(d,f); ext=os.path.splitext(f)[1].lower()
        if ext in ('.cs','.cshtml','.vbhtml','.vb','.txt','.html','.htm','.xml','.config','.json','.js','.css','.aspx','.ascx','.master','.cshtml_'):
            b=open(p,'rb').read(); nb=b.replace(b'\r\n',b'\n').replace(b'\n',b'\r\n')
            if ext=='.cs' and 'TestFiles' not in d:
                t=nb.decode('utf-8-sig')
                t=t.replace('Environment.NewLine','"\\r\\n"')
                NL=' { NewLine = "\\r\\n" }'
                t=re.sub(r'new StringWriter\(\)', lambda m: m.group(0)+NL, t)
                t=re.sub(r'new StringWriter\(([a-zA-Z_][\w.]*)\)', lambda m: m.group(0)+NL, t)
                nb=t.encode('utf-8')
            if nb!=b: open(p,'wb').write(nb); n+=1
print("files",n)
