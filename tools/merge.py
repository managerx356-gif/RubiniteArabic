import json, glob, re, sys, collections
sys.path.insert(0, "tools")
from ar_display import to_display, has_arabic, TAG
T = json.load(open("extract/i2_terms.json", encoding="utf-8"))
tr = {}
for f in sorted(glob.glob("translation/batches/b*.json")):
    for k, v in json.load(open(f, encoding="utf-8")).items():
        if k in tr and tr[k] != v: print("DUP differs", k)
        tr[k] = v
problems = []; logical = {}
LAT = re.compile(r"[A-Za-z]{3,}")
ALLOW = {"Rubinite","RUBINITE","FPS","HCW","Hex","Capture","Watcher","Version","Icon","Enter","CollectionMenu","CriticalStrike","FocusAiming","Shoot","Dash","Attack","UseHPBottle"}
missing = []; fixed_nl = []
for i, t in enumerate(T):
    en = t["langs"][2]
    if not en.strip(): continue
    a = tr.get(str(i))
    if a is None: missing.append(i); continue
    BS = chr(92) + "n"; NL = chr(10)
    # ground truth = English: literal backslash-n vs real newline. Normalise Arabic to match.
    if en.count(BS) > 0 and en.count(NL) == 0 and a.count(BS) == 0 and a.count(NL) > 0:
        a = a.replace(NL, BS); fixed_nl.append(i)
    tags_en = collections.Counter(m for j, m in enumerate(TAG.split(en)) if j % 2 == 1 and m not in ("\n", "\r"))
    tags_ar = collections.Counter(m for j, m in enumerate(TAG.split(a)) if j % 2 == 1 and m not in ("\n", "\r"))
    if tags_en != tags_ar: problems.append((i, "tags", dict(tags_en - tags_ar), dict(tags_ar - tags_en)))
    if en.count(BS) != a.count(BS): problems.append((i, "literal\n", en.count("\n"), a.count("\n")))
    if en.count(NL) != a.count(NL): problems.append((i, "newline", en.count(NL), a.count(NL)))
    if a == en and has_arabic(a) is False and len(en) > 6 and not any(0x300 <= ord(c) <= 0x36F for c in en):
        problems.append((i, "identical-to-English", en[:40]))
    elif not has_arabic(a) and not any(0x300 <= ord(c) <= 0x36F for c in a) and a.strip("-") != "" and a not in ("RUBINITE","Rubinite"):
        problems.append((i, "no-arabic", a[:40]))
    body = TAG.sub(" ", a)
    left = [w for w in LAT.findall(body) if w not in ALLOW]
    if left: problems.append((i, "latin-left", left[:4]))
    logical[t["term"]] = a
print("newline-normalised:", fixed_nl)
print("translated", len(tr), "missing idx:", missing)
print("problems:", len(problems))
for p in problems: print(p)
logical["@@LanguageLabel"] = "العربية"
json.dump(logical, open("translation/ar_logical.json", "w", encoding="utf-8"), ensure_ascii=False, indent=1)
disp = {k: to_display(v) for k, v in logical.items()}
json.dump(disp, open("translation/ar_display.json", "w", encoding="utf-8"), ensure_ascii=False)
print("terms", len(logical))
