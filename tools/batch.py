import json, sys, os, re
T = json.load(open("extract/i2_terms.json", encoding="utf-8"))
def src(i): return T[i]["langs"][2]
def export(a, b):
    for i in range(a, min(b, len(T))):
        t = T[i]; en = src(i)
        if not en.strip(): continue
        sp = t["langs"][0]
        print(f"{i}|{t['term'].split('/')[-1][-34:]}|{sp}|{en.replace(chr(10), '⏎')}")
if __name__ == "__main__":
    export(int(sys.argv[1]), int(sys.argv[2]))
