"""The chosen icon (the user's picture): clean corners, livelier light, and a close-up without the title for small sizes."""
import cv2, numpy as np, sys, os
from PIL import Image, ImageDraw, ImageFilter
src, out = sys.argv[1:3]; os.makedirs(out, exist_ok=True)
I = Image.open(src).convert('RGB'); N = I.width; print(I.size)
def pop(im, sat, con, sharp):
    a = cv2.cvtColor(np.array(im), cv2.COLOR_RGB2LAB); l = a[..., 0]; b = cv2.GaussianBlur(l, (0, 0), N / 40); l2 = cv2.addWeighted(l, 1 + con, b, -con, 0); a[..., 0] = l2
    h = cv2.cvtColor(cv2.cvtColor(a, cv2.COLOR_LAB2RGB), cv2.COLOR_RGB2HSV); h[..., 1] = cv2.LUT(h[..., 1], np.clip(np.arange(256) * sat, 0, 255).astype(np.uint8)); r = cv2.cvtColor(h, cv2.COLOR_HSV2RGB)
    if sharp: r = cv2.addWeighted(r, 1 + sharp, cv2.GaussianBlur(r, (0, 0), 1.6), -sharp, 0)
    return Image.fromarray(r)
def rounded(im, r, frame=0):
    s = im.width; m = Image.new('L', (s * 4, s * 4), 0); ImageDraw.Draw(m).rounded_rectangle((0, 0, s * 4 - 1, s * 4 - 1), r * s * 4, fill=255); m = m.resize((s, s), Image.LANCZOS)
    if frame:   # gold edge with a dark red line inside it, as on the title
        g = Image.new('RGB', (s, s)); y = np.linspace(0, 1, s)[:, None, None]; g = Image.fromarray((np.array([255, 224, 130]) * (1 - y) + np.array([176, 112, 28]) * y).repeat(s, 1).astype(np.uint8))
        for col, inset in ((Image.new('RGB', (s, s), (96, 14, 22)), frame), (None, frame * 1.45)):
            q = Image.new('L', (s * 4, s * 4), 0); e = inset * s * 4; ImageDraw.Draw(q).rounded_rectangle((e, e, s * 4 - e, s * 4 - e), (r - inset) * s * 4, fill=255); g.paste(col or im, (0, 0), q.resize((s, s), Image.LANCZOS))
        im = g
    o = im.convert('RGBA'); o.putalpha(m); return o
# the white corners: crop just inside the round edge of the picture, so no white is left when it is cut round again
k = int(N * .022); big = I.crop((k, k, N - k, N - k)).resize((1024, 1024), Image.LANCZOS); full = rounded(pop(big, 1.10, .22, .35), .215)
c = [int(v * N / 1024) for v in (258, 36, 830, 608)]; near = rounded(pop(I.crop(c).resize((1024, 1024), Image.LANCZOS), 1.16, .30, .5), .20, .03)
full.save(f'{out}/AppIcon.png'); near.save(f'{out}/AppIconSmall.png')
def at(im, s): r = im.resize((s, s), Image.LANCZOS); return r if s > 64 else r.filter(ImageFilter.UnsharpMask(.6, 70, 0))
W = Image.new('RGB', (1500, 760), (38, 42, 50)); d = ImageDraw.Draw(W); d.rectangle((750, 0, 1500, 760), fill=(226, 229, 234))
for j, x0 in enumerate((0, 750)):
    for im, p, s in ((full, (30, 40), 420), (near, (470, 40), 250)): r = at(im, s); W.paste(r, (x0 + p[0], p[1]), r)
    x = x0 + 30
    for s in (128, 64, 48, 32, 16): r = at(near if s < 100 else full, s); W.paste(r, (x, 640 - s // 2), r); x += s + 34
W.save(f'{out}/preview.jpg', quality=92)
if len(sys.argv) > 3: at(full, 256).save(sys.argv[3], format='ICO', append_images=[at(full, 128)] + [at(near, s) for s in (64, 48, 32, 24, 16)], sizes=[(s, s) for s in (256, 128, 64, 48, 32, 24, 16)])
