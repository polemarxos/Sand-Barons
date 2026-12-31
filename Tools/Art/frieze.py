"""The painted band of the tombs: a procession that brings sand to the great worm. Writes Resources/Tex/frieze_diff.png (4096 x 512, repeats sideways)."""
import math, random, os; from PIL import Image, ImageDraw, ImageFilter, ImageChops
S = 2; W, H = 4096 * S, 512 * S; R = random.Random(7); im = Image.new('RGB', (W, H), (206, 176, 128)); d = ImageDraw.Draw(im)
RED, OCH, BLU, GRN, BLK, WHT, GLD, SKN, SKF = (142, 58, 36), (196, 138, 58), (44, 92, 120), (74, 108, 74), (44, 32, 26), (226, 210, 178), (214, 160, 58), (134, 72, 44), (176, 118, 76)
def P(pts, c, o=BLK, w=3): d.polygon(pts, fill=c); d.line(list(pts) + [pts[0]], fill=o, width=w * S, joint='curve')
def E(x, y, rx, ry, c, o=BLK, w=3): d.ellipse((x - rx, y - ry, x + rx, y + ry), fill=c, outline=o, width=w * S)
def L(pts, c, w): d.line(pts, fill=c, width=int(w * S), joint='curve'); [d.ellipse((x - w * S / 2, y - w * S / 2, x + w * S / 2, y + w * S / 2), fill=c) for x, y in (pts[0], pts[-1])]
def person(x, s, load, woman=False):
    """Walks to the right, seen from the side, shoulders from the front, as they were painted. s = size of the head to the feet."""
    b = H - 62 * S; u = s / 100; T = lambda a, h: (x + a * u, b - h * u); skin = SKF if woman else SKN
    for a, f in ((-9, 0), (11, 1)): L([T(1, 46), T(a * .7, 24), T(a, 3)], BLK, 7.6 * u / S); L([T(1, 46), T(a * .7, 24), T(a, 3)], skin, 6 * u / S); P([T(a - 3, 4), T(a + 9, 1), T(a + 9, 0), T(a - 4, 0)], skin, w=2)
    P([T(-8, 74), T(-7, 26), T(12, 26), T(8, 74)] if woman else [T(-7, 52), T(-9, 30), T(14, 27), T(7, 52)], WHT if not woman else R.choice((WHT, BLU, RED)), w=2); L([T(-7, 50), T(7, 50)], R.choice((RED, GLD, BLU)), 3 * u / S)
    P([T(-13, 78), T(13, 78), T(6, 51), T(-6, 51)], skin if not woman else R.choice((OCH, WHT)), w=2); L([T(-8, 77), T(0, 72), T(8, 77)], GLD, 3.2 * u / S)
    P([T(-3, 78), T(3, 78), T(3, 83), T(-3, 83)], skin, w=1); E(*T(1, 89), 7.2 * u, 7.6 * u, skin, w=2); P([T(7, 90), T(11, 87), T(7, 86)], skin, w=1); d.pieslice((T(-8, 99)[0], T(0, 99)[1], T(9, 99)[0], T(0, 82)[1]), 120, 320, fill=BLK); P([T(-8, 92), T(-2, 92), T(-3, 78), T(-10, 79)], BLK, w=1); E(*T(4, 90), 1.7 * u, 1.0 * u, WHT, w=1); E(*T(4.4, 90), .8 * u, .8 * u, BLK, w=0)
    def arm(p): L([T(*q) for q in p], BLK, 5.6 * u / S); L([T(*q) for q in p], skin, 4.2 * u / S)
    if load == 'jar': arm([(12, 77), (17, 90), (8, 101)]); arm([(-12, 77), (-17, 64), (-9, 54)]); c = T(1, 112); E(c[0], c[1], 9 * u, 11 * u, R.choice((RED, OCH, BLU)), w=2); P([T(-3, 121), T(5, 121), T(7, 126), T(-5, 126)], OCH, w=2); L([T(-7, 113), T(9, 113)], WHT, 2.4 * u / S)
    elif load == 'spoon': arm([(12, 77), (22, 68), (28, 78)]); arm([(-12, 77), (-4, 62), (14, 60)]); L([T(12, 48), T(34, 104)], BLK, 5 * u / S); L([T(12, 48), T(34, 104)], GLD, 3 * u / S); c = T(37, 111); E(c[0], c[1], 6 * u, 9 * u, GLD, w=2)
    elif load == 'tray': arm([(12, 77), (22, 66), (34, 72)]); arm([(-12, 77), (6, 62), (28, 68)]); P([T(18, 74), T(48, 74), T(44, 69), T(22, 69)], OCH, w=2); P([T(21, 74), T(33, 90), T(45, 74)], GLD, w=2)
    elif load == 'pray': arm([(12, 77), (24, 82), (30, 98)]); arm([(-12, 77), (4, 80), (24, 92)])
    else: arm([(12, 77), (22, 66), (36, 68)]); arm([(-12, 77), (-20, 62), (-22, 48)]); L([T(36, 68), T(58, 80)], BLK, 1.8 * u / S)
def camel(x, s):
    b = H - 62 * S; u = s / 100; T = lambda a, h: (x + a * u, b - h * u); c = (188, 134, 78)
    for a in (-32, -24, 18, 27): L([T(a, 44), T(a + 3, 22), T(a, 1)], BLK, 7 * u / S); L([T(a, 44), T(a + 3, 22), T(a, 1)], c, 5.2 * u / S)
    body = [T(-40, 58)] + [T(a, 58 + 9 * math.sin((a + 40) / 76 * math.pi) + 21 * math.exp(-((a + 2) / 11) ** 2)) for a in range(-38, 36, 3)] + [T(36, 62), T(46, 52), T(54, 60), T(58, 86), T(56, 94), T(66, 96), T(78, 90), T(79, 85), T(68, 83), T(64, 60), T(56, 44), T(40, 40), T(0, 34), T(-34, 40)]; P(body, c, w=3); E(*T(62, 92), 1.4 * u, 1.2 * u, BLK, w=0); L([T(-40, 56), T(-46, 34)], BLK, 2.6 * u / S); P([T(-18, 66), T(14, 66), T(17, 44), T(-20, 44)], RED, w=3); [L([T(a, 64), T(a + .5, 46)], GLD, 2 * u / S) for a in (-12, -4, 4, 11)]; P([T(-14, 46), T(10, 46), T(7, 26), T(-11, 26)], OCH, w=3)
def worm(x, s):
    b = H - 62 * S; u = s / 100; T = lambda a, h: (x + a * u, b - h * u); pts = [(-150 + k * 3.2, 26 + 20 * math.sin(k * .115) * (1 - k / 150) + max(0, (k - 62)) ** 1.32 * .62) for k in range(96)]
    for k, (a, h) in enumerate(pts): r = 7 + 15 * min(1, k / 26); E(*T(a, h), r * u, r * u, BLK, w=0)
    for k, (a, h) in enumerate(pts): r = 5 + 15 * min(1, k / 26); E(*T(a, h), r * u, r * u, (166, 98, 58) if k % 7 else RED, w=0)
    a, h = pts[-1]; E(*T(a + 2, h + 2), 23 * u, 21 * u, BLK, w=0); E(*T(a + 3, h + 3), 19 * u, 17 * u, RED, w=0); E(*T(a + 4, h + 4), 10 * u, 9 * u, BLK, w=0)
    for k in range(14): q = k * 2 * math.pi / 14; P([T(a + 3 + 19 * math.cos(q - .13), h + 3 + 17 * math.sin(q - .13)), T(a + 3 + 19 * math.cos(q + .13), h + 3 + 17 * math.sin(q + .13)), T(a + 4 + 10 * math.cos(q), h + 4 + 9 * math.sin(q))], WHT, w=1)
def sun(x, y, r):
    for k in range(18): q = k * math.pi / 9; L([(x + math.cos(q) * r * 1.25, y + math.sin(q) * r * 1.25), (x + math.cos(q) * r * (1.9 if k % 2 else 1.6), y + math.sin(q) * r * (1.9 if k % 2 else 1.6))], OCH, 4)
    E(x, y, r, r, GLD, RED, 5); E(x, y, r * .55, r * .55, OCH, RED, 3)
def signs(x, w):
    """A column of picture writing of our own making."""
    d.rectangle((x, 66 * S, x + w, H - 66 * S), fill=(222, 196, 150), outline=BLK, width=3 * S); y = 92 * S; cx = x + w / 2; q = w * .30
    while y < H - 100 * S:
        k = R.randrange(9); c = R.choice((RED, BLU, BLK, GRN, OCH))
        if k == 0: [L([(cx - q + j * q / 2, y - 7 * S if j % 2 else y + 7 * S) for j in range(5)], c, 5) for _ in (0,)]
        elif k == 1: E(cx, y, q * .7, q * .7, c, w=2)
        elif k == 2: P([(cx - q, y + q * .5), (cx + q, y + q * .5), (cx, y - q * .6)], c, w=2)
        elif k == 3: E(cx, y, q, q * .45, WHT, w=3); E(cx, y, q * .3, q * .3, c, w=1)
        elif k == 4: L([(cx, y - q * .7), (cx, y + q * .7)], c, 6); E(cx, y - q * .7, q * .45, q * .35, c, w=2)
        elif k == 5: P([(cx - q, y - q * .3), (cx + q, y - q * .3), (cx + q * .7, y + q * .5), (cx - q * .7, y + q * .5)], c, w=2)
        elif k == 6: [L([(cx - q, y + j * 9 * S), (cx + q, y + j * 9 * S)], c, 4) for j in (-1, 0, 1)]
        elif k == 7: L([(cx - q, y + q * .4), (cx - q * .3, y - q * .3), (cx + q * .3, y + q * .3), (cx + q, y - q * .4)], c, 9)
        else: P([(cx - q * .8, y + q * .5), (cx - q * .2, y - q * .6), (cx + q * .9, y - q * .2), (cx + q * .1, y + q * .1), (cx + q * .2, y + q * .5)], c, w=2)
        y += q * 1.7 + 14 * S
# ground line, borders
d.rectangle((0, H - 62 * S, W, H - 56 * S), fill=RED); d.rectangle((0, 0, W, 14 * S), fill=BLU); d.rectangle((0, 14 * S, W, 20 * S), fill=GLD); d.rectangle((0, H - 44 * S, W, H), fill=OCH); d.rectangle((0, H - 50 * S, W, H - 44 * S), fill=BLK)
for k in range(128): x = k * W / 128; P([(x, H), (x + W / 256, H - 42 * S), (x + W / 128, H)], RED if k % 2 else BLU, w=2); d.rectangle((x + 4 * S, 24 * S, x + W / 128 - 4 * S, 48 * S), fill=(RED, BLU, WHT, GRN)[k % 4], outline=BLK, width=2 * S)
u = S; x = 120 * u; worm(3560 * u, 300 * u); signs(3020 * u, 110 * u); signs(20 * u, 96 * u); sun(3230 * u, 190 * u, 54 * u); person(2880 * u, 300 * u, 'pray', True)
seq = [('jar', 1), ('spoon', 0), ('camel', 0), ('tray', 1), ('jar', 0), ('signs', 0), ('spoon', 0), ('jar', 1), ('camel', 0), ('tray', 0), ('signs', 0), ('jar', 1), ('spoon', 0)]; x = 210
for k, (w, f) in enumerate(seq):
    if w == 'camel': camel((x + 110) * u, 250 * u); x += 338
    elif w == 'signs': signs((x - 10) * u, 92 * u); x += 150
    else: person((x + 20) * u, (296 + R.randint(-10, 10)) * u, w, f == 1); x += 178
im = im.resize((4096, 512), Image.LANCZOS)
# old plaster: stains, faded paint, cracks
n = Image.effect_noise((160, 20), 60).resize((4096, 512), Image.BICUBIC).filter(ImageFilter.GaussianBlur(3)); m = Image.effect_noise((4096, 512), 40); im = Image.blend(im, Image.new('RGB', im.size, (196, 164, 116)), .16); im = ImageChops.multiply(im, Image.merge('RGB', [n.point(lambda v: min(255, 196 + v // 3))] * 3)); im = ImageChops.multiply(im, Image.merge('RGB', [m.point(lambda v: min(255, 206 + v // 5))] * 3)); d = ImageDraw.Draw(im)
for k in range(26):
    x, y = R.randrange(4096), R.randrange(512); a = R.random() * 6.28; q = [(x, y)]
    for _ in range(R.randrange(8, 26)): a += R.uniform(-.6, .6); x += math.cos(a) * 14; y += math.sin(a) * 14; q.append((x, y))
    d.line(q, fill=(92, 70, 48), width=R.choice((1, 2)))
o = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../Assets/SandBarons/Resources/Tex/frieze_diff.jpg'); im.save(o, quality=90); print(o, im.size)
