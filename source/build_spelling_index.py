"""Build a bounded two-edit candidate index from bundled Russian dictionaries.
Only deletion signatures are stored, not typo-to-answer pairs. Python stdlib only.
The runtime verifies every hash hit with the weighted edit-distance function.
"""
from pathlib import Path
from itertools import combinations
import gzip,struct,re,json,hashlib
root=Path(__file__).resolve().parent
alphabet='абвгдеёжзийклмнопрстуфхцчшщъыьэюя'
graph=gzip.decompress((root/'ru-valid.dawg.gz').read_bytes())
nodes,_,start=struct.unpack_from('<III',graph,8);edges=20+nodes*5
def core(word):
    node=start
    for c in word:
        if c not in alphabet:return False
        wanted=alphabet.index(c);first,count=struct.unpack_from('<IB',graph,20+node*5);nextnode=None
        for i in range(count&127):
            letter,child=struct.unpack_from('<BI',graph,edges+5*(first+i))
            if letter==wanted:nextnode=child;break
        if nextnode is None:return False
        node=nextnode
    return bool(graph[20+node*5+4]&128)
def valid(word):return core(word) or len(word)>4 and word.endswith('но') and core(word[:-1]+'ый')
def signature(word):
    value=14695981039346656037
    for c in word:value=((value^ord(c))*1099511628211)&0xffffffffffffffff
    return value
def deletions(word):
    yield word
    for i in range(len(word)):yield word[:i]+word[i+1:]
    for i,j in combinations(range(len(word)),2):yield word[:i]+word[i+1:j]+word[j+1:]
def build():
    frequency={}
    for line in gzip.open(root/'ru.txt.gz','rt',encoding='utf-8'):
        w,n=line.rsplit(' ',1)
        if 6<=len(w)<=24 and re.fullmatch('[а-яё]+',w) and int(n)>=1000 and valid(w):frequency[w]=int(n)
    words=sorted(frequency);entries=[]
    for wordid,word in enumerate(words):
        entries.extend((h,wordid) for h in {signature(s) for s in deletions(word)})
    entries.sort()
    blob=bytearray(b'LFTWO001'+struct.pack('<II',len(words),len(entries)))
    for word in words:
        encoded=word.encode('utf-8');blob+=struct.pack('<H',len(encoded))+encoded
    for h,wordid in entries:blob+=struct.pack('<QI',h,wordid)
    target=root/'ru-two-edit.idx.gz'
    with target.open('wb') as raw:
        with gzip.GzipFile(filename='',mode='wb',fileobj=raw,mtime=0,compresslevel=9) as f:f.write(blob)
    meta=dict(minimum_frequency=1000,minimum_length=6,maximum_length=24,words=len(words),signatures=len(entries),raw_bytes=len(blob),gzip_bytes=target.stat().st_size,sha256=hashlib.sha256(blob).hexdigest(),sources=['ru.txt.gz','ru-valid.dawg.gz'])
    (root/'two-edit-index.json').write_text(json.dumps(meta,ensure_ascii=False,indent=2),encoding='utf-8')
    print(json.dumps(meta))
if __name__=='__main__':build()
