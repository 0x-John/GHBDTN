"""Build compact word-membership dictionaries from the bundled Hunspell data.
Derived/compiled data; original notices are in the release dictionary licenses.
Supports exactly the PFX/SFX rules used by these bundled sources. Compounds,
apostrophes and non-letter words are deliberately excluded from membership.
Python 3 standard library only; no network required.
"""
from pathlib import Path
import gzip,re,struct,json,hashlib
root=Path(__file__).resolve().parent
def read(name):
    with gzip.open(root/(name+'.gz'),'rt',encoding='utf-8-sig') as f:return f.read()
def compile_dictionary(stem,language,alphabet):
    aff=read(stem+'.aff');dic=read(stem+'.dic');rules={'SFX':{},'PFX':{}};cross={};words=set()
    for line in aff.splitlines():
        p=line.split()
        if len(p)==4 and p[0] in rules:cross[p[0],p[1]]=p[2]=='Y'
        if len(p)>=5 and p[0] in rules:
            kind,flag,strip,append,condition=p[:5]
            if '/' in append:raise ValueError('Unsupported continuation flags')
            rules[kind].setdefault(flag,[]).append(('' if strip=='0' else strip,'' if append=='0' else append,re.compile(('^' if kind=='PFX' else '')+'(?:'+condition+')'+('$' if kind=='SFX' else ''))))
    def add(word):
        word=word.lower()
        if 2<=len(word)<=32 and all(c in alphabet for c in word):words.add(word)
    def forms(word,flags,kind,onlycross=False):
        for flag in flags:
            if onlycross and not cross.get((kind,flag),False):continue
            for strip,append,condition in rules[kind].get(flag,[]):
                if condition.search(word) and (not strip or (word.endswith(strip) if kind=='SFX' else word.startswith(strip))):
                    base=(word[:-len(strip)] if strip else word) if kind=='SFX' else word[len(strip):]
                    yield (base+append if kind=='SFX' else append+base),flag
    for line in dic.splitlines()[1:]:
        if not line.strip():continue
        parts=line.split()[0].split('/');word=parts[0];flags=parts[1] if len(parts)>1 else ''
        if language=='en' and 'c' in flags:continue # ONLYINCOMPOUND ordinal fragments
        add(word)
        for form,flag in forms(word,flags,'SFX'):
            add(form)
            if cross.get(('SFX',flag),False):
                for combined,_ in forms(form,flags,'PFX',True):add(combined)
        for form,_ in forms(word,flags,'PFX'):add(form)
    class Node:
        def __init__(self):self.final=False;self.edges={};self.id=None
    start=Node();previous='';path=[start];registry={};nodes=[]
    def minimize(common):
        for depth in range(len(path)-1,common,-1):
            node=path.pop();signature=(node.final,tuple(sorted((c,n.id) for c,n in node.edges.items())))
            existing=registry.get(signature)
            if existing is None:node.id=len(nodes);nodes.append(node);registry[signature]=node;existing=node
            path[-1].edges[previous[depth-1]]=existing
    for word in sorted(words):
        common=0
        while common<min(len(word),len(previous)) and word[common]==previous[common]:common+=1
        minimize(common)
        for c in word[common:]:node=Node();path[-1].edges[c]=node;path.append(node)
        path[-1].final=True;previous=word
    minimize(0);start.id=len(nodes);nodes.append(start)
    records=bytearray();edges=bytearray();edgecount=0
    for node in nodes:
        records+=struct.pack('<IB',edgecount,len(node.edges)|(128 if node.final else 0))
        for c,child in sorted(node.edges.items(),key=lambda item:alphabet.index(item[0])):edges+=struct.pack('<BI',alphabet.index(c),child.id);edgecount+=1
    blob=b'LFDAWG01'+struct.pack('<III',len(nodes),edgecount,start.id)+records+edges
    target=root/(language+'-valid.dawg.gz')
    with target.open('wb') as raw:
        with gzip.GzipFile(filename='',mode='wb',fileobj=raw,mtime=0,compresslevel=9) as f:f.write(blob)
    result=dict(language=language,words=len(words),nodes=len(nodes),edges=edgecount,bytes=len(blob),gzip_bytes=target.stat().st_size,source_sha256={stem+'.aff':hashlib.sha256(aff.encode('utf-8')).hexdigest(),stem+'.dic':hashlib.sha256(dic.encode('utf-8')).hexdigest()})
    print(json.dumps(result));return result
if __name__=='__main__':
    results=[compile_dictionary('ru_RU','ru','абвгдеёжзийклмнопрстуфхцчшщъыьэюя'),compile_dictionary('en_US','en','abcdefghijklmnopqrstuvwxyz')]
    (root/'dictionary-build.json').write_text(json.dumps(results,indent=2),encoding='utf-8')
