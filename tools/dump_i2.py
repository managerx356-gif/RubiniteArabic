import UnityPy, sys, os, json
from UnityPy.helpers.TypeTreeGenerator import TypeTreeGenerator
G=sys.argv[1]
env=UnityPy.load(os.path.join(G,"Rubinite_Data","resources.assets"))
gen=TypeTreeGenerator("6000.3.23f1"); gen.load_local_game(G)
env.typetree_generator=gen
o=env.assets[0].objects[54925]
t=o.read_typetree()
json.dump(t,open("extract/i2_raw.json","w",encoding="utf-8"),ensure_ascii=False)
print(list(t.keys()))
sd=t.get("mSource",t)
print({k:(type(v).__name__, len(v) if hasattr(v,'__len__') else v) for k,v in sd.items()})
