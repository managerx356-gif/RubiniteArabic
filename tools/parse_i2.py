import struct, json, sys
d=open("extract/i2_raw.bin","rb").read()
def u32(p): return struct.unpack_from("<i",d,p)[0]
def rs(p):
    n=u32(p); s=d[p+4:p+4+n].decode("utf-8"); p+=4+n; p=(p+3)&~3; return s,p
p=12+4+12
name,p=rs(p); print("name",name,"pos",p)
print(d[p:p+24])
p0=p+12
n=u32(p0); print("terms",n); q=p0+4

def rs2(q):
    n=u32(q); s=d[q+4:q+4+n].decode("utf-8"); q+=4+n; q=(q+3)&~3; return s,q
def parse_term(q):
    t,q=rs2(q); ty=u32(q); q+=4
    nl=u32(q); q+=4; L=[]
    for _ in range(nl):
        x,q=rs2(q); L.append(x)
    nf=u32(q); q+=4; fl=d[q:q+nf]; q+=nf; q=(q+3)&~3
    nt=u32(q); q+=4; T=[]
    for _ in range(nt):
        x,q=rs2(q); T.append(x)
    return dict(term=t,type=ty,langs=L,flags=list(fl),touch=T),q
terms=[]
for i in range(n):
    t,q=parse_term(q); terms.append(t)
print("parsed",len(terms),"end at",q,"of",len(d))
json.dump(terms,open("extract/i2_terms.json","w",encoding="utf-8"),ensure_ascii=False)
for t in terms[:3]: print(t["term"],t["type"],[x[:30] for x in t["langs"]],t["flags"][:3],len(t["touch"]))
print(d[q:q+300])
