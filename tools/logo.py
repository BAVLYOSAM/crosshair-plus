"""Draws the logo: a sight with a plus where the dot would be.  usage: python tools/logo.py [preview.png]      writes src/logo.ico and src/logo.png"""
import os, sys
import numpy as np
from PIL import Image, ImageDraw
M = 2048; LIGHT = (255, 203, 74); DEEP = (242, 157, 18); INK = (14, 19, 28)

def draw(small):
    y, x = np.mgrid[0:M, 0:M] / M; t = np.clip((y + x * .35) / 1.35, 0, 1)[..., None]
    img = Image.fromarray((np.array(LIGHT) * (1 - t) + np.array(DEEP) * t).astype('uint8')).convert('RGBA'); d = ImageDraw.Draw(img)
    def bar(cx, cy, w, h, r=.014): d.rounded_rectangle([M * v for v in (cx - w / 2, cy - h / 2, cx + w / 2, cy + h / 2)], M * r, fill=INK)
    thick, inner, outer, span = (.13, .27, .42, .34) if small else (.092, .222, .415, .255)      # the small one has no ring: at that size it only blurs
    if not small:
        for k in range(4): d.arc([M * (.5 - .318), M * (.5 - .318), M * (.5 + .318), M * (.5 + .318)], k * 90 + 18, k * 90 + 72, fill=INK, width=int(M * .058))
    mid, long = (inner + outer) / 2, outer - inner
    for s in (1, -1): bar(.5 + s * mid, .5, long, thick); bar(.5, .5 + s * mid, thick, long)
    bar(.5, .5, span, thick * .92); bar(.5, .5, thick * .92, span)
    edge = .0 if small else .025; cut = Image.new('L', (M, M), 0); ImageDraw.Draw(cut).rounded_rectangle([M * edge, M * edge, M * (1 - edge) - 1, M * (1 - edge) - 1], M * (.2 if small else .225), fill=255)
    out = Image.new('RGBA', (M, M)); out.paste(img, (0, 0), cut); return out

def tiny():      # 16 px is placed dot by dot
    i = draw(True).resize((16, 16), Image.LANCZOS); a = np.asarray(i).copy(); plain = np.asarray(Image.fromarray(np.uint8([[LIGHT], [DEEP]])).resize((1, 16), Image.BILINEAR))
    for y in range(2, 14):
        for x in range(2, 14): a[y, x] = (*plain[y, 0], 255)
    for x, y, w, h in ((7, 2, 2, 3), (7, 11, 2, 3), (2, 7, 3, 2), (11, 7, 3, 2), (6, 7, 4, 2), (7, 6, 2, 4)): a[y:y + h, x:x + w] = (*INK, 255)
    return Image.fromarray(a)

big, small = draw(False), draw(True); at = lambda s: tiny() if s == 16 else (small if s <= 24 else big).resize((s, s), Image.LANCZOS)
src = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'src'); sizes = [256, 128, 64, 48, 40, 32, 24, 20, 16]
at(256).save(os.path.join(src, 'logo.ico'), sizes=[(s, s) for s in sizes], append_images=[at(s) for s in sizes[1:]]); at(256).save(os.path.join(src, 'logo.png'))
if len(sys.argv) > 1:
    sh = Image.new('RGB', (1180, 420), (24, 24, 26)); ImageDraw.Draw(sh).rectangle([0, 330, 1180, 420], fill=(236, 238, 242)); b = at(256); sh.paste(b, (16, 30), b); px = 300
    for s in (48, 32, 24, 20, 16):
        z = at(s); sh.paste(z, (px, 20), z); sh.paste(z, (px, 345), z); q = z.resize((160, 160), Image.NEAREST); sh.paste(q, (300 + (48, 32, 24, 20, 16).index(s) * 172, 120), q); px += s + 14
    sh.save(sys.argv[1])
