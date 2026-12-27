"""Bent belts next to each other: the same sums as sb_belt in Shaders/SB.cginc. python3 belts.py out.jpg"""
import preview as P, bpy, math, sys
from mathutils import Vector
P.scene()
def belt(x, y, rot, h0, h1, k=0, m0=0, m1=0, hide=('gapL', 'gapR', 'start', 'stop')):
    n = set(bpy.data.objects); P.load('belt', (x + .5, y + .5, (h0 + h1) / 2), -rot * math.pi / 2); r = [o for o in bpy.data.objects if o not in n and o.type == 'EMPTY'][0]; c = (h0 + h1) / 2
    for o in r.children: o.data = o.data.copy()
    for o in list(r.children):
        if P.names[o] in hide: bpy.data.objects.remove(o); continue
        for v in o.data.vertices:
            X, Z, Y = v.co; s = Z + .5; t = min(1, max(0, s))
            if k == 0 or s >= 1: p = (X, s - .5)
            else: a = t * math.pi / 2; d = .5 - X * k; p = (k * (.5 - d * math.sin(a) - (s if s < 0 else 0)), .5 - d * math.cos(a))
            h = (h0 - c) * (2 * t ** 3 - 3 * t * t + 1) + m0 * (t ** 3 - 2 * t * t + t) + (h1 - c) * (3 * t * t - 2 * t ** 3) + m1 * (t ** 3 - t * t); v.co = (p[0], p[1], Y + h)
N = ('gapL', 'gapR', 'start', 'stop')
belt(-3, 0, 1, 0, 0, hide=N[:2] + N[3:]); belt(-2, 0, 1, 0, 0); belt(-1, 0, 0, 0, .2, k=-1, m1=.4); belt(-1, 1, 0, .2, .75, m0=.5, m1=.5); belt(-1, 2, 1, .75, .9, k=1 * -1 * -1, m0=.4)
belt(0, 2, 1, .9, .6, m1=-.5); belt(1, 2, 1, .6, .1, m0=-.5, m1=-.3); belt(2, 2, 1, .1, 0, m0=-.3, hide=('railR', 'gapL', 'start', 'stop')); belt(3, 2, 1, 0, 0, hide=N[:3]); belt(2, 1, 0, 0, 0); belt(2, 0, 0, 0, 0, k=1); belt(3, 0, 3, 0, 0, hide=N[:2] + N[3:])
belt(4, 0, 1, 0, 0, hide=N[:2] + N[3:]); belt(5, 0, 1, 0, 0); P.load('inlet', (6, .5, 0), -math.pi / 2); P.load('hopper', (7, 3, 0), math.pi)
P.shoot((1.5, -6.5, 4.6), (1.4, 1.2, .2), 34, sys.argv[1], 1600, 900, 24)
