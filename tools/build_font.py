# Build a static Handjet instance and add Arabic Presentation Forms cmap entries
# (derived from the font's own GSUB shaping via HarfBuzz). OFL-1.1 derivative.
import sys, unicodedata, uharfbuzz as hb
from fontTools.ttLib import TTFont
from fontTools.varLib import instancer
src, out, wght, elgr, elsh = sys.argv[1], sys.argv[2], float(sys.argv[3]), float(sys.argv[4]), float(sys.argv[5])
BOLD = len(sys.argv) > 6 and sys.argv[6] == "bold"
vf = TTFont(src)
f = instancer.instantiateVariableFont(vf, {"wght": wght, "ELGR": elgr, "ELSH": elsh}, inplace=False)
tmp = out + ".tmp.ttf"; f.save(tmp)
blob = hb.Blob.from_file_path(tmp); face = hb.Face(blob); font = hb.Font(face)
order = f.getGlyphOrder(); cmap = f.getBestCmap()
def shape(s):
    buf = hb.Buffer(); buf.add_str(s); buf.guess_segment_properties()
    buf.direction = "rtl"; buf.script = "Arab"; buf.language = "ar"
    hb.shape(font, buf, {"kern": False, "liga": True, "calt": True})
    return [(i.codepoint, i.cluster) for i in buf.glyph_infos]
JOIN_BEFORE = "ب"   # dual-joining letter (beh)
added = {}
for cp in list(range(0xFB50, 0xFDFF + 1)) + list(range(0xFE70, 0xFEFC + 1)):
    ch = chr(cp); dec = unicodedata.decomposition(ch)
    if not dec.startswith("<"): continue
    form, *rest = dec.split(" "); form = form.strip("<>")
    if form not in ("isolated", "initial", "medial", "final"): continue
    base = "".join(chr(int(x, 16)) for x in rest)
    if base.startswith(" ") or any(0x64B <= ord(c) <= 0x652 for c in base): continue
    if cp in cmap: continue
    L, R = JOIN_BEFORE, JOIN_BEFORE
    # visual form needed: prev joins into it (final/medial) / it joins next (initial/medial)
    s = {"isolated": base, "initial": base + R, "medial": L + base + R, "final": L + base}[form]
    # logical order: prev char first. initial: base then next. final: prev then base.
    gl = shape(s)
    # pick the glyph(s) belonging to the base text cluster
    idx = {"isolated": None, "initial": s.index(base), "medial": len(L), "final": len(L)}[form]
    start = 0 if idx is None else idx
    sel = [g for g, c in gl if start <= c < start + len(base)]
    if len(sel) != 1: continue
    added[cp] = order[sel[0]]
# Make joined letters touch even after downscaling: letters that connect to the NEXT glyph (init/medi) get a smaller advance,
# so the following glyph overlaps their connecting stroke (TextMeshPro has no cursive-attachment shaping).
OVERLAP = int(__import__('os').environ.get('RA_OVERLAP', '0'))   # 0 = original glyph spacing
hmtx = f["hmtx"]
nfix = 0
for gn in order:
    if gn.endswith(".init") or gn.endswith(".medi"):
        adv, lsb = hmtx[gn]; hmtx[gn] = (max(adv - OVERLAP, 1), lsb); nfix += 1
print("overlap applied to", nfix, "joining glyphs")
for t in f["cmap"].tables:
    if t.isUnicode(): 
        for cp, gn in added.items(): t.cmap[cp] = gn
fam = "RubiniteArabic Handjet" + (" Bold" if BOLD else "")
f["name"].setName(fam, 1, 3, 1, 0x409)
f["name"].setName("Regular", 2, 3, 1, 0x409)
f["name"].setName(fam + " Regular", 4, 3, 1, 0x409)
f["name"].setName(fam.replace(" ", "") + "-Regular", 6, 3, 1, 0x409)
f.save(out)
import os; os.remove(tmp)
print("added presentation forms:", len(added), "->", out)
