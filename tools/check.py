# Static checks (the sandbox has no .NET compiler): missing usings, unknown namespaces, interface parity, DI constructor check
import os, re, sys, collections
ROOT=sys.argv[1] if len(sys.argv)>1 else '.'
GLOBAL={'System','System.Collections.Generic','System.IO','System.Linq','System.Net.Http','System.Threading','System.Threading.Tasks'}
def strip(code):
    code=re.sub(r'/\*.*?\*/','',code,flags=re.S)
    code=re.sub(r'//[^\n]*','',code)
    code=re.sub(r'\$?@?"(?:\\.|[^"\\])*"','""',code)
    code=re.sub(r"'(?:\\.|[^'\\])'","''",code)
    return code
files={}
for d,_,fs in os.walk(ROOT):
    if '/obj' in d or '/bin' in d or '/tools' in d: continue
    for f in fs:
        if f.endswith('.cs'):
            p=os.path.join(d,f); files[p]=open(p).read()
info={}; types=collections.defaultdict(set); declared={}
for p,src in files.items():
    code=strip(src)
    ns=re.search(r'^\s*namespace\s+([\w.]+)\s*;',code,re.M)
    ns=ns.group(1) if ns else ''
    usings=set(re.findall(r'^\s*using\s+(?:static\s+)?([\w.]+)\s*;',code,re.M))
    decl=re.findall(r'\b(?:class|interface|record|enum|struct)\s+([A-Z]\w*)',code)
    info[p]=(ns,usings,decl,code)
    for t in decl: types[t].add(ns)
    declared[p]=set(decl)
all_ns=set(v[0] for v in info.values())
problems=[]
# 1) usings of solution namespaces must exist
for p,(ns,us,decl,code) in info.items():
    for u in us:
        if u.startswith('TaskFlow') and not any(n==u for n in all_ns):
            problems.append(f'{p}: using {u} (no such namespace)')
# 2) a solution type used without being visible
def parents(ns):
    parts=ns.split('.'); return {'.'.join(parts[:i]) for i in range(1,len(parts)+1)}
for p,(ns,us,decl,code) in info.items():
    vis=parents(ns)|us|GLOBAL
    toks=set(re.findall(r'\b([A-Z][A-Za-z0-9_]*)\b',code))
    for t in toks:
        if t in types and t not in declared[p]:
            if not (types[t]&vis):
                # member access like Foo.Bar where Foo is a property is not detectable; report for review
                problems.append(f'{p}: type {t} used but none of {sorted(types[t])} is visible')
# 3) duplicated type names
for t,nss in types.items():
    if len(nss)>1: problems.append(f'duplicate type name {t} in {sorted(nss)}')
# 4) interface parity
def methods(code, name, kind):
    m=re.search(r'\b'+kind+r'\s+'+name+r'\b[^{]*\{',code)
    if not m: return None
    i=m.end(); depth=1; j=i
    while j<len(code) and depth:
        depth+= (code[j]=='{') - (code[j]=='}'); j+=1
    body=code[i:j-1]
    res=set()
    for mm in re.finditer(r'\b(?:Task(?:<[^;(){}]*>)?|void|bool|string\??|int\??|IReadOnlyCollection<[^>]*>|IReadOnlyList<[^>]*>|List<[^;(){}]*>)\s+([A-Z]\w*)\s*\(([^)]*)\)',body):
        params=mm.group(2).strip()
        n=0 if not params else len(re.split(r',(?![^<]*>)',params))
        res.add((mm.group(1),n))
    return res
iface={}
for p,(ns,us,decl,code) in info.items():
    for t in decl:
        if re.search(r'\binterface\s+'+t+r'\b',code) and t.startswith('I') and 'Interfaces' in ns:
            iface[t]=methods(code,t,'interface')
for p,(ns,us,decl,code) in info.items():
    for t in decl:
        m=re.search(r'\bclass\s+'+t+r'\b[^{]*:\s*([^{]*)\{',code)
        if not m: continue
        for base in [b.strip() for b in m.group(1).split(',')]:
            base=re.sub(r'<.*','',base)
            if base in iface and iface[base]:
                got=methods(code,t,'class') or set()
                for need in iface[base]:
                    if need not in got: problems.append(f'{p}: {t} does not implement {base}.{need[0]}({need[1]} params)')
# 5) DI: constructor parameters of registered services
reg={}
for p,(ns,us,decl,code) in info.items():
    for m in re.finditer(r'\.Add(?:Scoped|Singleton|Transient)<\s*([\w<>, ]+?)\s*(?:,\s*(\w+))?\s*>\(',code):
        reg[m.group(1).strip()]=m.group(2) or m.group(1).strip()
KNOWN={'IUnitOfWork','IUserDirectory','IFileStorage'}
registered=set(reg.keys())
for iface_t,impl in reg.items():
    for p,(ns,us,decl,code) in info.items():
        if impl in decl:
            m=re.search(r'public\s+'+impl+r'\s*\(([^)]*)\)',code)
            if not m: continue
            for prm in re.split(r',(?![^<]*>)',m.group(1)):
                prm=prm.strip()
                if not prm: continue
                t=re.sub(r'\s+\w+$','',prm).strip()
                if t not in registered and t not in KNOWN:
                    problems.append(f'DI: {impl} needs {t}, which is not registered')
print('files:',len(files),'types:',len(types),'interfaces:',len(iface),'registrations:',len(reg))
for pr in sorted(set(problems)): print('PROBLEM',pr)
print('problems:',len(set(problems)))
