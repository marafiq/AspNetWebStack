import json, collections, os
ok=fail=db=0; pages=0; posts=0
for l in open(os.path.join(os.environ.get('WORK', '/tmp/mvc6-realapps'), 'crawl.jsonl')):
    r=json.loads(l); name=r['app'].split('/src/')[1]; pages+=r['pages']; posts+=r.get('posts',0)
    if r['fail']: fail+=1; print('FAIL', name, r['pages'], r['codes']); [print('    ',str(x)[:260]) for x in r['fail'][:6]]
    elif r['db']: db+=1; print('DB  ', name, r['pages'], r['codes'])
    else: ok+=1
print(ok,'clean',fail,'with failures',db,'need a database only; GET pages', pages, 'POST forms', posts)
