"""Arabic title logo (روبينايت) in the style of the game's logo: sharp white lettering + red horizontal flare."""
import sys, numpy as np
from PIL import Image, ImageFont, ImageDraw, ImageFilter
import arabic_reshaper
W, H = 2048, 682
orig = Image.open("reports/logo_LOGO_v2.png").convert("RGBA").crop((0, 0, 2048, 682))
a = np.array(orig)
red = (a[..., 0] > 150) & (a[..., 1] < 90) & (a[..., 2] < 120) & (a[..., 3] > 20)     # flare pixels of the original
flare = np.zeros_like(a); flare[red] = a[red]
fl_img = Image.fromarray(flare)
ys, xs = np.where(red); cx0, cy0 = int(np.median(xs)), int(ys[(abs(xs - np.median(xs)) < 25)].mean())
text = "روبينايت"
cfg = arabic_reshaper.ArabicReshaper(configuration={'delete_harakat': True, 'support_ligatures': True})
vis = cfg.reshape(text)[::-1]
font = ImageFont.truetype("logo/Amiri-Regular.ttf", 900)
tmp = Image.new("L", (4000, 1600), 0); ImageDraw.Draw(tmp).text((100, 100), vis, font=font, fill=255)
bb = tmp.getbbox(); glyphs = tmp.crop(bb)
TW, TH = int(sys.argv[1]) if len(sys.argv) > 1 else 1650, int(sys.argv[2]) if len(sys.argv) > 2 else 420
glyphs = glyphs.resize((TW, TH), Image.LANCZOS)
ER = int(sys.argv[3]) if len(sys.argv) > 3 else 9
if ER > 1: glyphs = glyphs.filter(ImageFilter.MinFilter(ER))
glyphs = glyphs.filter(ImageFilter.GaussianBlur(1.2))
g = np.array(glyphs).astype(np.float32) / 255.0
# sharpen: push the antialiased edge toward a crisp, slightly eroded shape (blade-like terminals)
g = np.clip((g - 0.38) / 0.24, 0, 1)
canvas = np.zeros((H, W, 4), np.uint8)
x0 = (W - TW) // 2; y0 = 70
canvas[y0:y0 + TH, x0:x0 + TW, :3] = 255
canvas[y0:y0 + TH, x0:x0 + TW, 3] = (g * 255).astype(np.uint8)
base = Image.fromarray(canvas)
# flare: shift so its centre sits on the middle of the lettering
dy = (y0 + int(TH * 0.55)) - cy0; dx = (W // 2) - cx0
fl_shift = Image.new("RGBA", (W, H), (0, 0, 0, 0)); fl_shift.paste(fl_img, (dx, dy), fl_img)
if len(sys.argv) > 4 and sys.argv[4] == 'flare': base.alpha_composite(fl_shift)   # the game draws its own flare layer
# same atlas layout as the game's LOGO_v2 texture (2048x1363): our logo in the top half, so the game's flare mask lines up
atlas = Image.new("RGBA", (2048, 1363), (0, 0, 0, 0)); atlas.alpha_composite(base, (0, 0))
atlas.save("logo/logo_ar.png")
bg = Image.new("RGBA", (W, H), (20, 18, 24, 255)); bg.alpha_composite(base)
bg.convert("RGB").resize((1024, 341)).save("reports/logo_ar_preview.png")
print("flare centre orig", cx0, cy0, "shift", dx, dy)
