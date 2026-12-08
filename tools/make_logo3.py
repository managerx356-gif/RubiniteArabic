"""Arabic logo from Noto Kufi Arabic (OFL): condensed + high-contrast (thin horizontals) + sharpened, nun dot aligned to the game's flare centre."""
import sys, numpy as np
import uharfbuzz as hb
from fontTools.ttLib import TTFont
from fontTools.varLib import instancer
from fontTools.pens.basePen import BasePen
from PIL import Image, ImageDraw, ImageChops, ImageFilter
wght = float(sys.argv[1]) if len(sys.argv) > 1 else 700
ERODE_Y = int(sys.argv[2]) if len(sys.argv) > 2 else 5       # px at 2048 width: thins horizontal strokes (contrast)
SX = float(sys.argv[3]) if len(sys.argv) > 3 else 0.92       # horizontal squeeze
TARGET_H = float(sys.argv[4]) if len(sys.argv) > 4 else 470  # alif top -> descender bottom in px
W, H = 2048, 682; FX, FY = 1025, 338; SS = 3
vf = TTFont("logo/NotoKufiArabic-VF.ttf"); f = instancer.instantiateVariableFont(vf, {"wght": wght}); f.save("logo/_kufi_static.ttf")
blob = hb.Blob.from_file_path("logo/_kufi_static.ttf"); face = hb.Face(blob); font = hb.Font(face)
order = f.getGlyphOrder(); gs = f.getGlyphSet(); upm = f["head"].unitsPerEm
class Flat(BasePen):
    def __init__(s, gs): super().__init__(gs); s.cs = []; s.cur = None
    def _moveTo(s, p): s.cur = [p]
    def _lineTo(s, p): s.cur.append(p)
    def _curveToOne(s, a, b, c):
        p0 = s.cur[-1]
        for i in range(1, 13):
            t = i / 12; s.cur.append(((1-t)**3*p0[0]+3*(1-t)**2*t*a[0]+3*(1-t)*t*t*b[0]+t**3*c[0], (1-t)**3*p0[1]+3*(1-t)**2*t*a[1]+3*(1-t)*t*t*b[1]+t**3*c[1]))
    def _qCurveToOne(s, a, c):
        p0 = s.cur[-1]
        for i in range(1, 9):
            t = i / 8; s.cur.append(((1-t)**2*p0[0]+2*(1-t)*t*a[0]+t*t*c[0], (1-t)**2*p0[1]+2*(1-t)*t*a[1]+t*t*c[1]))
    def _closePath(s): s.cs.append(s.cur); s.cur = None
    _endPath = _closePath
def build(k):
    bf = hb.Buffer(); bf.add_str("روبينايـ" + "ـ" * k + "ت"); bf.guess_segment_properties(); bf.direction = "rtl"; hb.shape(font, bf, {"kern": True, "liga": True})
    cons = []; dot = None; dot_gi = -1; xx = 0
    for gi, (info, pos) in enumerate(zip(bf.glyph_infos, bf.glyph_positions)):
        gn = order[info.codepoint]; p = Flat(gs); gs[gn].draw(p)
        for c in p.cs:
            pts = [(px + xx + pos.x_offset, py + pos.y_offset) for px, py in c]
            if gn == "dotabovear": dot = pts; dot_gi = gi      # the single dot above = the nun's dot
            else: cons.append((gi, pts))
        xx += pos.x_advance
    return cons, dot, dot_gi
KASH = sys.argv[6] if len(sys.argv) > 6 else "auto"
def centre(pts): return sum(a for a, b in pts) / len(pts), sum(b for a, b in pts) / len(pts)
if KASH == "auto":
    best = None
    for k in range(0, 16):
        cons, dot, _g = build(k); dcx, _ = centre(dot); xs = [a for g, c in cons for a, b in c]
        diff = abs((dcx - min(xs)) - (max(xs) - dcx))
        if best is None or diff < best[0]: best = (diff, k)
    KASH = best[1]; print("auto kashida count:", KASH)
else: KASH = int(KASH)
contours, dot, dot_gi = build(KASH); dcx, dcy = centre(dot); dot_i = -1
nun_gi = dot_gi + 1                                   # visual order: mark first, then its base glyph
TOOTH = max(b for g, c in contours if g == nun_gi for a, b in c)      # top of the nun's tooth (font units)
GAP = float(sys.argv[7]) if len(sys.argv) > 7 else 24   # px the flare line cuts into the tooth tops
BOTTOM = float(sys.argv[8]) if len(sys.argv) > 8 else 592
allx = [a for g, c in contours for a, b in c]; ally = [b for g, c in contours for a, b in c]
ymin, ymax = min(ally), max(ally)
xmin, xmax = min(allx), max(allx)
sx = min(950 / (xmax - dcx), 950 / (dcx - xmin))          # fit horizontally around the nun dot
sy = min(sx / SX, (BOTTOM - (FY - GAP)) / (TOOTH - ymin), (FY - GAP - 12) / (ymax - TOOTH))
sx = sy * SX if sy * SX < sx else sx
def tr(px, py): return ((px - dcx) * sx + FX, (FY - GAP) - (py - TOOTH) * sy)   # nun tooth top sits GAP px above the flare line; nun centred on the jewel
img = Image.new("1", (W * SS, H * SS), 0)
for i, (g, c) in enumerate(contours):
    pts = [(a * SS, b * SS) for a, b in (tr(px, py) for px, py in c)]
    layer = Image.new("1", img.size, 0); ImageDraw.Draw(layer).polygon(pts, fill=1)
    img = ImageChops.logical_xor(img, layer)
m = np.array(img.convert("L").resize((W, H), Image.LANCZOS)).astype(np.float32) / 255
if ERODE_Y > 0:                                         # thin horizontal strokes -> high contrast (thick stems, hairline horizontals)
    e = m.copy()
    for d in range(1, ERODE_Y + 1):
        e = np.minimum(e, np.minimum(np.roll(m, d, 0), np.roll(m, -d, 0)))
    m = e
m = np.clip((m - 0.30) / 0.35, 0, 1)                    # crisp edges
ys, xs = np.where(m > 0.5); print("bbox x", xs.min(), xs.max(), "y", ys.min(), ys.max())
rgba = np.zeros((H, W, 4), np.uint8); rgba[..., :3] = 255; rgba[..., 3] = (m * 255).astype(np.uint8)
base = Image.fromarray(rgba)
import arabic_reshaper
from PIL import ImageFont
cap = arabic_reshaper.ArabicReshaper(configuration={'delete_harakat': True, 'support_ligatures': True, 'ARABIC LIGATURE ALLAH': False}).reshape("تعريب")[::-1]  # credit drawn as "LojiEXE :" + Arabic (see 1.0.28)
cf = ImageFont.truetype("logo/_cap.ttf", int(sys.argv[9]) if len(sys.argv) > 9 else 64)
dr = ImageDraw.Draw(base); bb = dr.textbbox((0, 0), cap, font=cf); cw = bb[2] - bb[0]
dr.text((FX - cw / 2 - bb[0], BOTTOM + 22 - bb[1]), cap, font=cf, fill=(255, 255, 255, 235))
atlas = Image.new("RGBA", (2048, 1363), (0, 0, 0, 0)); atlas.alpha_composite(base, (0, 0)); atlas.save(sys.argv[5] if len(sys.argv) > 5 else "logo/logo_kufi.png")
o = np.array(Image.open("reports/logo_LOGO_v2.png").convert("RGBA").crop((0, 0, 2048, 682)))
red = (o[..., 0] > 150) & (o[..., 1] < 90) & (o[..., 2] < 120); fl = np.zeros_like(o); fl[red] = o[red]
bg = Image.new("RGBA", (W, H), (20, 18, 24, 255)); bg.alpha_composite(base); bg.alpha_composite(Image.fromarray(fl))
bg.convert("RGB").resize((1024, 341)).save("reports/logo_kufi_preview.png")
