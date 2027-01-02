"""All machines, tools and props. python3 models.py [name ...] writes Assets/SandBarons/Resources/Models/<name>.bytes
Coordinates: x right, y forward (the side things come out), z up, metres. Unity gets (x, z, y).
A model is parts (moving pieces, each with its own pivot) of triangles grouped by material; vertex colour r = open sky, g = worn edge."""
import bpy, bmesh, math, random, struct, sys, os
from math import pi, sin, cos, atan2, radians
from mathutils import Vector, Matrix, Euler
from mathutils.bvhtree import BVHTree
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../Assets/SandBarons/Resources/Models')
cur = None; LEAN = False; LEANS = {'digger', 'pump', 'silo', 'turbine', 'garage', 'truck', 'sweeper', 'airship', 'pyramid'}; SHINES = {'glow', 'lamp', 'floodlamp', 'heat', 'sign', 'green2', 'relicglow', 'cleanglow', 'eye', 'red'}
def lean():
    """Small things on the body go into parts of their own, which are not drawn from afar: fine1 bolts, fine2 handles."""
    bpy.context.view_layer.update(); new = {}
    for p in [q for q in parts if q['name'] == 'body']:
        keep = []
        for o, mat in p['objs']:
            c = [v.co for v in o.data.vertices]; d = (Vector([max(v[i] for v in c) for i in range(3)]) - Vector([min(v[i] for v in c) for i in range(3)])).length if c else 9
            if mat in SHINES or d > .5: keep.append((o, mat))
            else: new.setdefault('fine1' if d < .16 else 'fine2', []).append((o, mat))
        p['objs'] = keep
    for n in sorted(new): parts.append({'name': n, 'pivot': Vector((0, 0, 0)), 'objs': new[n]})
def part(name, pivot=(0, 0, 0)):
    global cur; cur = {'name': name, 'pivot': Vector(pivot), 'objs': []}; parts.append(cur); return cur
def add(bm, mat, bevel=0.0, smooth=False, seg=2, cut=False):
    if cut:  # big flat faces need points inside them to carry the baked shade
        for ax in range(3):
            for _ in range(2):
                es = [e for e in bm.edges if e.calc_length() > .55 and abs((e.verts[0].co - e.verts[1].co).normalized()[ax]) > .6]
                if es: bmesh.ops.subdivide_edges(bm, edges=es, cuts=1, use_grid_fill=True)
    me = bpy.data.meshes.new('m'); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(me); bm.free()
    o = bpy.data.objects.new('o', me); bpy.context.scene.collection.objects.link(o)
    for f in me.polygons: f.use_smooth = smooth or bevel > 0
    if bevel > 0:
        b = o.modifiers.new('b', 'BEVEL'); b.width = bevel; b.segments = 1 if LEAN and bevel <= .0101 else seg; b.limit_method = 'ANGLE'; b.angle_limit = .6; b.harden_normals = True
    elif smooth:
        e = o.modifiers.new('e', 'EDGE_SPLIT'); e.split_angle = .7
    cur['objs'].append((o, mat)); return o
def inward(o):
    """A throat is seen from inside: turns an open skin round when it looks away from its axis."""
    me = o.data; me.update(); k = sum((-p.normal.x * p.center.x - p.normal.y * p.center.y) * p.area for p in me.polygons if p.center.z < -.5 or p.center.z > .5)
    if k < 0: me.flip_normals()
    return o
def place(bm, at, rot=(0, 0, 0)): bmesh.ops.transform(bm, matrix=Matrix.Translation(at) @ Euler(rot).to_matrix().to_4x4(), verts=bm.verts)
def box(at, size, mat, bevel=.015, rot=(0, 0, 0)):
    bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1); bmesh.ops.scale(bm, vec=size, verts=bm.verts); place(bm, at, rot); return add(bm, mat, min(bevel, min(size) * .3), cut=min(size) > .1)
def cyl(at, r, h, mat, rot=(0, 0, 0), r2=None, n=24, bevel=.01, caps=True):
    bm = bmesh.new(); bmesh.ops.create_cone(bm, cap_ends=caps, segments=n, radius1=r, radius2=r if r2 is None else r2, depth=h); place(bm, at, rot); return add(bm, mat, bevel if caps else 0, True, 2)
def tube(a, b, r, mat, n=10, bevel=0):
    a, b = Vector(a), Vector(b); d = b - a; return cyl((a + b) / 2, r, d.length, mat, d.to_track_quat('Z', 'Y').to_euler(), n=n, bevel=bevel)
def pipe(pts, r, mat, n=12):
    cu = bpy.data.curves.new('c', 'CURVE'); cu.dimensions = '3D'; cu.bevel_depth = r; cu.bevel_resolution = n // 4; cu.use_fill_caps = True
    s = cu.splines.new('POLY'); s.points.add(len(pts) - 1)
    for q, p in zip(s.points, pts): q.co = (*p, 1)
    o = bpy.data.objects.new('c', cu); bpy.context.scene.collection.objects.link(o); me = bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get())); bpy.data.objects.remove(o)
    bm = bmesh.new(); bm.from_mesh(me); return add(bm, mat, 0, True)
def bend(pts, r=.15, n=6):
    out = [Vector(pts[0])]
    for a, b, c in zip(pts, pts[1:], pts[2:]):
        a, b, c = Vector(a), Vector(b), Vector(c); p, q = b + (a - b).normalized() * r, b + (c - b).normalized() * r
        out += [p.lerp(b, t / n).lerp(b.lerp(q, t / n), t / n) for t in range(n + 1)]
    return out + [Vector(pts[-1])]
def lathe(prof, mat, at=(0, 0, 0), rot=(0, 0, 0), n=32):
    bm = bmesh.new(); rings = []
    for r, z in prof: rings.append([bm.verts.new((r * cos(2 * pi * k / n), r * sin(2 * pi * k / n), z)) for k in range(n)] if r > 1e-4 else [bm.verts.new((0, 0, z))])
    for A, B in zip(rings, rings[1:]):
        for k in range(n):
            q = (k + 1) % n; vs = [A[k % len(A)], A[q % len(A)], B[q % len(B)], B[k % len(B)]]; vs = list(dict.fromkeys(vs))
            if len(vs) > 2: bm.faces.new(vs)
    place(bm, at, rot); return add(bm, mat, 0, True)
def prism(pts, h, mat, at=(0, 0, 0), rot=(0, 0, 0), bevel=.015):
    bm = bmesh.new(); a = [bm.verts.new((x, y, 0)) for x, y in pts]; b = [bm.verts.new((x, y, h)) for x, y in pts]; bm.faces.new(a); bm.faces.new(b)
    for i in range(len(pts)): j = (i + 1) % len(pts); bm.faces.new((a[i], a[j], b[j], b[i]))
    place(bm, at, rot); return add(bm, mat, bevel)
def hull(vs, fs, mat, bevel=.015, smooth=False):
    bm = bmesh.new(); v = [bm.verts.new(p) for p in vs]; [bm.faces.new([v[i] for i in f]) for f in fs]; return add(bm, mat, bevel, smooth)
def frustum(at, a, b, h, mat, bevel=.015, open_=False):
    """square funnel: a = (w,d) at the bottom, b at the top"""
    v = [(at[0] + sx * a[0] / 2, at[1] + sy * a[1] / 2, at[2]) for sx, sy in ((-1, -1), (1, -1), (1, 1), (-1, 1))] + [(at[0] + sx * b[0] / 2, at[1] + sy * b[1] / 2, at[2] + h) for sx, sy in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
    f = [(0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)]
    if open_:
        t = .04; v += [(at[0] + sx * (a[0] / 2 - t), at[1] + sy * (a[1] / 2 - t), at[2]) for sx, sy in ((-1, -1), (1, -1), (1, 1), (-1, 1))] + [(at[0] + sx * (b[0] / 2 - t), at[1] + sy * (b[1] / 2 - t), at[2] + h) for sx, sy in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
        f += [(9, 8, 12, 13), (10, 9, 13, 14), (11, 10, 14, 15), (8, 11, 15, 12)] + [(4 + i, 4 + (i + 1) % 4, 12 + (i + 1) % 4, 12 + i) for i in range(4)] + [(i, 8 + i, 8 + (i + 1) % 4, (i + 1) % 4) for i in range(4)]
    else: f += [(0, 3, 2, 1), (4, 5, 6, 7)]
    return hull(v, f, mat, bevel)
def bolts(pts, r=.022, mat='steel', rot=(0, 0, 0)):
    for p in pts: cyl(p, r, .03, mat, rot, n=6, bevel=.004)
def ladder(x, y, z0, z1, w=.4):
    for s in (-1, 1): box((x + s * w / 2, y, (z0 + z1) / 2), (.04, .04, z1 - z0), 'steel', .006)
    for k in range(int((z1 - z0) / .3)): cyl((x, y, z0 + .15 + k * .3), .016, w, 'steel', (0, pi / 2, 0), n=8, bevel=0)
def rail(pts, h=.95, mat='paint'):
    P = [Vector(p) for p in pts]
    for p in P: cyl(p + Vector((0, 0, h / 2)), .022, h, mat, n=10, bevel=0)
    for a, b in zip(P, P[1:]):
        for t in (1, .55): tube(a + Vector((0, 0, h * t)), b + Vector((0, 0, h * t)), .02, mat)
def feet(xs, ys, z=.18, s=.34):
    for x in xs:
        for y in ys: box((x, y, .04), (s, s, .1), 'steel'); box((x, y, z / 2 + .05), (.13, .13, z), 'dark')
def lamp(at, mat='glow', r=.05): lathe([(r * 1.3, 0), (r * 1.3, .02), (r, .03), (r * .95, .09), (r * .5, .13), (0, .14)], mat, at, n=16)
def motor(at, rot=(0, pi / 2, 0), s=1):
    M = Matrix.Translation(at) @ Euler(rot).to_matrix().to_4x4()
    def L(z): return M @ Vector((0, 0, z * s))
    cyl(L(0), .13 * s, .34 * s, 'dark', rot); cyl(L(.19), .1 * s, .06 * s, 'steel', rot); cyl(L(-.19), .11 * s, .05 * s, 'steel', rot)
    for k in range(5): cyl(L(-.12 + k * .06), .145 * s, .012 * s, 'dark', rot, bevel=0)
def chute(y, z=.42, w=.62):
    """where loads come out, over the belt in front"""
    hull([(-w / 2, y - .55, z + .55), (w / 2, y - .55, z + .55), (w / 2, y - .55, z + .1), (-w / 2, y - .55, z + .1), (-w / 2.4, y - .02, z + .32), (w / 2.4, y - .02, z + .32), (w / 2.4, y - .02, z + .08), (-w / 2.4, y - .02, z + .08)], [(0, 1, 2, 3), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)], 'paint', .02)
    box((0, y - .015, z + .2), (w * .7, .03, .2), 'rubber', .004)
def panel(at, w=.36, h=.5, rot=(0, 0, 0)):
    M = Matrix.Translation(at) @ Euler(rot).to_matrix().to_4x4()
    box(at, (w, .12, h), 'grey', .02, rot); box(M @ Vector((0, -.065, h * .2)), (w * .7, .01, h * .35), 'screen', .002, rot)
    for k in range(3): cyl(M @ Vector((-.09 + k * .09, -.07, -h * .2)), .022, .03, ('red', 'glow', 'green')[k], (rot[0] + pi / 2, rot[1], rot[2]), n=12, bevel=.003)

M = {}
def model(f): M[f.__name__] = f; return f
@model
def belt():
    """Many slices along y, because the game bends it round corners and over dunes (Shaders/SB.cginc). The legs go down into the sand."""
    def long(x, z, w, h, mat, y0=-.5, y1=.5, n=12):
        bm = bmesh.new(); c = .012 if min(w, h) > .03 else .003; pr = [(-w / 2 + c, -h / 2), (w / 2 - c, -h / 2), (w / 2, -h / 2 + c), (w / 2, h / 2 - c), (w / 2 - c, h / 2), (-w / 2 + c, h / 2), (-w / 2, h / 2 - c), (-w / 2, -h / 2 + c)]; rings = [[bm.verts.new((x + a, y0 + (y1 - y0) * k / n, z + b)) for a, b in pr] for k in range(n + 1)]
        for A, B in zip(rings, rings[1:]): [bm.faces.new((A[q], A[(q + 1) % 8], B[(q + 1) % 8], B[q])) for q in range(8)]
        if y0 > -.5 or y1 < .5: bm.faces.new(rings[0]); bm.faces.new(rings[-1])
        return add(bm, mat, 0, False)
    part('body')
    for s in (-1, 1):
        long(s * .37, .27, .05, .09, 'dark'); [box((s * .37, y, -.06), (.06, .06, .62), 'dark', .008) for y in (-.25, .25)]
    [box((0, y, .1), (.7, .035, .05), 'dark', .005) for y in (-.25, .25)]
    part('band'); bm = bmesh.new(); g = [[bm.verts.new((x, -.5 + k / 14, z)) for x, z in ((-.385, .33), (-.385, .355), (0, .355), (.385, .355), (.385, .33))] for k in range(15)]
    for A, B in zip(g, g[1:]): [bm.faces.new((A[q], A[q + 1], B[q + 1], B[q])) for q in range(4)]
    add(bm, 'band', 0, False)
    for s, n in ((-1, 'L'), (1, 'R')):
        part('rail' + n); long(s * .43, .335, .07, .17, 'paint'); long(s * .43, .425, .09, .018, 'steel'); bolts([(s * .468, y, .32) for y in (-.4, -.13, .13, .4)], .018, rot=(0, pi / 2, 0))
        part('gap' + n)  # the same rail with a way in for a line that joins from this side
        for y0, y1 in ((-.5, -.36), (.36, .5)): long(s * .43, .335, .07, .17, 'paint', y0, y1, 2); long(s * .43, .425, .09, .018, 'steel', y0, y1, 2)
        box((s * .435, 0, .335), (.15, .72, .03), 'steel', .006); cyl((s * .47, 0, .335), .022, .7, 'steel', (pi / 2, 0, 0), n=12, bevel=0)
    part('start'); cyl((0, -.5, .30), .055, .76, 'steel', (0, pi / 2, 0), n=20, bevel=.006); [box((s * .43, -.52, .335), (.1, .1, .2), 'dark', .02) for s in (-1, 1)]
    part('stop'); cyl((0, .5, .30), .055, .76, 'steel', (0, pi / 2, 0), n=20, bevel=.006); [box((s * .43, .5, .4), (.1, .1, .32), 'dark', .02) for s in (-1, 1)]; box((0, .5, .47), (.8, .05, .12), 'rubber', .015); [lamp((s * .43, .5, .56), 'red', .03) for s in (-1, 1)]
@model
def inlet():
    """The mouth on the side of a machine, where a belt goes in. y from 0 (the edge) to 1 (stretched to reach the body)."""
    part('body'); W, B, T = .47, .2, .86
    for s in (-1, 1): hull([(s * W, -.16, B), (s * (W - .05), -.16, B), (s * (W - .05), -.16, T), (s * W, -.16, T), (s * W, 1, B), (s * (W - .05), 1, B), (s * (W - .05), 1, T + .16), (s * W, 1, T + .16)], [(0, 1, 2, 3), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)], 'paint', .012)
    hull([(-W, -.16, T), (W, -.16, T), (W, -.16, T + .05), (-W, -.16, T + .05), (-W, 1, T + .16), (W, 1, T + .16), (W, 1, T + .21), (-W, 1, T + .21)], [(0, 1, 2, 3), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)], 'paint', .015)
    box((0, .4, .3), (.84, 1.2, .06), 'dark', .01); [cyl((0, .06 + k * .15, .315), .04, .82, 'steel', (0, pi / 2, 0), n=12, bevel=0) for k in range(4)]; [box((s * (W - .1), .5, .06), (.08, .08, .3), 'dark', .01) for s in (-1, 1)]
    [box((-.36 + k * .12, -.12, .67), (.112, .012, .36), 'rubber', .003, (.05 * (k % 2), 0, 0)) for k in range(7)]; box((0, -.17, T + .02), (.5, .02, .05), 'cleanglow', .004)
@model
def splitter():
    part('body'); box((0, 0, .3), (.96, .96, .2), 'paint', .03); feet((-.35, .35), (-.35, .35), .16, .18)
    box((0, 0, .42), (.8, .8, .04), 'dark', .01); frustum((0, 0, .5), (.78, .78), (.5, .5), .28, 'steel', .02); lamp((0, 0, .78))
    for a in range(4): r = (0, 0, a * pi / 2); M4 = Euler(r).to_matrix(); box(M4 @ Vector((0, .47, .45)), (.6, .05, .2), 'rubber', .006, r)
    part('arm', (0, 0, .47)); box((0, .16, .47), (.07, .5, .07), 'glow', .02)
@model
def digger():
    """Crawler tracks on rollers, a house that turns, an engine one can see into, a cab with a seat, a boom on a cylinder with the bucket wheel. fan and flap move by themselves."""
    part('body'); A = (0, pi / 2, 0)
    for s in (-1, 1):
        x = s * 1.02; y0, y1, R, n = -1.18, 1.18, .285, 34; L = y1 - y0; tot = 2 * L + 2 * pi * R
        for q in range(n):
            d = q * tot / n
            if d < L: c, a = (y0 + d, .315 + R), 0
            elif d < L + pi * R: a = -(d - L) / R; c = (y1 - R * sin(a), .315 + R * cos(a))
            elif d < 2 * L + pi * R: c, a = (y1 - (d - L - pi * R), .315 - R), pi
            else: a = pi - (d - 2 * L - pi * R) / R; c = (y0 - R * sin(a), .315 + R * cos(a))
            box((x, *c), (.44, tot / n * .90, .040), 'dark', .006, (a, 0, 0)); u = Vector((0, -sin(a), cos(a))); box(Vector((x, *c)) + u * .030, (.44, .030, .040), 'dark', .005, (a, 0, 0))
        cyl((x, y0, .315), .215, .14, 'steel', A, n=26, bevel=.01); [box((x, y0 + .235 * cos(a), .315 + .235 * sin(a)), (.08, .05, .045), 'steel', .006, (a, 0, 0)) for a in [2 * pi * m / 12 for m in range(12)]]; cyl((x + s * .13, y0, .315), .12, .16, 'paint', A, n=26, bevel=.015); cyl((x, y1, .315), .235, .18, 'steel', A, n=26, bevel=.015); [cyl((x, y, .165), .095, .30, 'steel', A, n=20, bevel=.01) for y in (-.72, -.36, 0, .36, .72)]; [cyl((x, y, .53), .05, .22, 'steel', A, n=16, bevel=0) for y in (-.45, .45)]
        prism([(-.95, .24), (.95, .24), (1.02, .30), (1.0, .42), (.85, .47), (-.85, .47), (-1.0, .42)], .17, 'paint', (x - .085, 0, 0), (pi / 2, 0, pi / 2), .012); box((s * .72, 0, .42), (.40, 1.5, .16), 'dark', .03)
    box((0, 0, .55), (1.5, 1.9, .26), 'paint', .05); [bolts([(s * .755, y, .55) for y in (-.7, -.35, 0, .35, .7)], .018, 'steel', A) for s in (-1, 1)]; lathe([(.56, .68), (.70, .69), (.70, .76), (.60, .78), (.60, .84), (.52, .84)], 'steel', (0, -.1, 0), n=48); [box((.66 * cos(a), -.1 + .66 * sin(a), .725), (.05, .03, .05), 'dark', .004, (0, 0, a)) for a in [2 * pi * k / 40 for k in range(40)]]; chute(1.5, .32, .7); box((0, .95, .55), (.7, .8, .3), 'paint', .03)
    part('turret', (0, -.1, .84)); box((0, -.28, .90), (1.38, 1.72, .10), 'dark', .02); box((.30, -.52, 1.27), (.78, 1.10, .66), 'paint', .05); box((0, -1.02, 1.24), (1.38, .34, .74), 'paint', .06); box((-.36, -.72, 1.20), (.60, .34, .58), 'paint', .04); [box((.697, -.52 + k * .10 - .30, 1.30), (.014, .05, .40), 'dark', .004, (0, 0, .4)) for k in range(7)]; box((0, -1.195, 1.26), (1.10, .02, .54), 'dark', .006); [box((0, -1.207, 1.03 + k * .065), (1.06, .014, .020), 'steel', .003) for k in range(8)]; [box((x, -1.20, 1.26), (.035, .035, .60), 'paint', .008) for x in (-.56, .56)]; box((.30, -.45, 1.61), (.60, .60, .02), 'dark', .004); [box((.30, -.70 + k * .10, 1.625), (.56, .025, .02), 'steel', .003) for k in range(6)]
    # the cab
    x0, x1, y0, y1 = -.67, -.03, -.52, .16; box(((x0 + x1) / 2, (y0 + y1) / 2, .97), (.64, .68, .04), 'dark', .008); [tube((x, y, .97), (x * .98 - .01, y * .92, 2.04), .024, 'paint', 12) for x in (x0, x1) for y in (y0, y1)]; slab4([(x0, y1, .99), (x0, y0, .99), (x0, y0, 1.34), (x0, y1, 1.34)], 'paint', .02, .005); slab4([(x1, y1, .99), (x0, y1, .99), (x0, y1, 1.26), (x1, y1, 1.26)], 'paint', .02, .005); slab4([(x1, y1, 1.28), (x0, y1, 1.28), (x0 * .99, y1 * .93, 2.02), (x1, y1 * .93, 2.02)], 'glass', .008, 0); slab4([(x0, y1, 1.36), (x0, y0, 1.36), (x0 * .99, y0 * .93, 2.02), (x0 * .99, y1 * .93, 2.02)], 'glass', .008, 0); slab4([(x1, y0, 1.30), (x1, y1, 1.30), (x1, y1 * .93, 2.02), (x1, y0 * .93, 2.02)], 'glass', .008, 0)
    hull([(x0 - .06, y1 + .12, 2.04), (x1 + .05, y1 + .12, 2.04), (x1 + .05, y0 - .04, 2.04), (x0 - .06, y0 - .04, 2.04), (x0, y1 + .02, 2.11), (x1, y1 + .02, 2.11), (x1, y0 + .02, 2.11), (x0, y0 + .02, 2.11)], [(0, 1, 2, 3), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)], 'paint', .015); lamp((-.28, -.28, 2.11)); box((-.36, -.26, 1.12), (.30, .30, .14), 'dark', .02); box((-.36, -.26, 1.22), (.36, .34, .07), 'cloth', .03); box((-.36, -.42, 1.44), (.36, .08, .40), 'cloth', .03, (-.1, 0, 0)); box((-.36, .08, 1.30), (.42, .08, .14), 'dark', .015); [cyl((-.36 + d, .035, 1.31), .035, .012, 'bone', (pi / 2, 0, 0), n=20, bevel=0) for d in (-.10, .02)]; [(tube((-.36 + d, .0, 1.0), (-.36 + d, -.06, 1.34), .008, 'steel', 8), cyl((-.36 + d, -.062, 1.36), .017, .04, 'dark', n=12)) for d in (-.17, .17)]; pipe(bend([(-.71, -.30, 1.0), (-.76, -.30, 1.05), (-.76, -.30, 1.55), (-.70, -.30, 1.60)], .04, 4), .011, 'steel', 8)
    lathe([(.04, 0), (.05, .01), (.05, .26), (.068, .28), (.068, .56), (.045, .60), (.04, .72), (.032, .72), (.032, .58)], 'rust', (.46, -.86, 1.58), n=20); [lathe([(0, -.06), (.04, -.055), (.062, -.01), (.066, .016), (.056, .02), (.056, .008), (0, .008)], 'dark', (x, .30, z), (-pi / 2, 0, 0), 22) for x, z in ((.62, 1.5), (-.62, 1.10))]; [cyl((x, .312, z), .054, .008, 'lamp', (pi / 2, 0, 0), n=22, bevel=0) for x, z in ((.62, 1.5), (-.62, 1.10))]; [box((.62, .20, 1.44), (.05, .14, .05), 'dark', .008), box((-.62, .24, 1.03), (.05, .10, .05), 'dark', .008)]; rail([(.68, -1.16, 1.60), (.68, .0, 1.60)], .22, 'steel')
    box((.30, .10, 1.10), (.42, .26, .34), 'dark', .03); [box((.30 + e * .19, .30, 1.30), (.05, .30, .72), 'paint', .012, (.25, 0, 0)) for e in (-1, 1)]; cyl((.30, .35, 1.25), .06, .48, 'steel', A, n=20); cyl((.30, .26, 1.60), .04, .46, 'steel', A, n=16)
    part('fan', (.30, -.45, 1.585)); cyl((.30, -.45, 1.585), .05, .03, 'steel', n=16); [box((.30 + .13 * cos(a), -.45 + .13 * sin(a), 1.585), (.20, .07, .008), 'grey', .002, (.35, 0, a)) for a in [k * pi / 3 for k in range(6)]]
    part('flap', (.46, -.895, 2.30)); cyl((.46, -.86, 2.305), .042, .007, 'steel', (.15, 0, 0), n=16, bevel=0)
    part('arm', (.3, .35, 1.25)); D = Vector((0, 2.2, -.43)).normalized(); R0 = (atan2(-.43, 2.2), 0, 0); c0 = Vector((.3, .35, 1.25)); U = Vector((0, D.z * -1, D.y))
    for e in (-1, 1): box(c0 + D * 1.08 + Vector((e * .125, 0, 0)), (.030, 2.20, .30), 'paint', .008, R0); [box(c0 + D * (.35 + k * .40) + Vector((e * .143, 0, 0)), (.012, .20, .12), 'dark', .004, R0) for k in range(5)]; bolts([tuple(c0 + D * (.12 + k * .28) + U * q + Vector((e * .143, 0, 0))) for k in range(8) for q in (-.115, .115)], .011, 'steel', A); pipe([tuple(c0 + D * d + U * (.18 + .03 * sin(d * 5)) + Vector((e * .07, 0, 0))) for d in [k * .16 for k in range(14)]], .012, 'rubber', 8)
    [box(c0 + D * d + U * q, (.27, .10, .02), 'paint', .004, R0) for d in (.15, .75, 1.35, 1.95) for q in (-.15, .15)]; cyl(tuple(c0), .10, .30, 'dark', A, n=22); tube((.3, .30, 1.62), tuple(c0 + D * 1.0 + U * .18), .055, 'dark', 16); tube(tuple(c0 + D * .75 + U * .22), tuple(c0 + D * 1.30 + U * .13), .030, 'steel', 14); cyl(tuple(c0 + D * 1.30 + U * .13), .05, .26, 'dark', A, n=16)
    for k, (w, h) in enumerate(((.165, .23), (.125, .18), (.085, .13))):
        part('st%d' % (k + 1), (.3, .35, 1.25)); c = c0 + D * 1.17; box(c, (w, 2.1, h), ('steel', 'paint', 'steel')[k], .008, R0)
        for q in (-1, 1): box(c + D * 1.0 * q, (w + .02, .1, h + .02), 'dark', .006, R0)
    part('wheel', (.3, 2.55, .82)); c = Vector((.3, 2.55, .82)); [lathe([(.10, e * .17 - .012), (.44, e * .10 - .012), (.44, e * .10 + .012), (.10, e * .17 + .012), (.10, e * .17 - .012)], 'dark', tuple(c), A, 36) for e in (-1, 1)]; lathe([(.40, -.10), (.45, -.10), (.45, .10), (.40, .10), (.40, -.10)], 'paint', tuple(c), A, 36); cyl(tuple(c), .11, .40, 'steel', A, n=26); [cyl((.3 + e * .21, 2.55, .82), .075, .04, 'paint', A, n=20) for e in (-1, 1)]; [box(c + Vector((0, .27 * cos(a), .27 * sin(a))), (.05, .30, .04), 'steel', .006, (a, 0, 0)) for a in [k * pi / 4 + .2 for k in range(8)]]
    for k in range(8):
        a = k * pi / 4; e, f = Vector((0, cos(a), sin(a))), Vector((0, -sin(a), cos(a))); o = c + e * .46; q = [o + Vector((x, 0, 0)) + e * r + f * s for x in (-.17, .17) for r, s in ((-.02, -.10), (.20, -.06), (.24, .12), (.0, .02))]; hull([tuple(v) for v in q], [(0, 1, 2, 3), (4, 7, 6, 5), (0, 4, 5, 1), (1, 5, 6, 2), (3, 2, 6, 7), (0, 3, 7, 4)], 'steel', .008); [box(o + Vector((x, 0, 0)) + e * .245 + f * .15, (.045, .035, .11), 'rust', .006, (a, 0, 0)) for x in (-.13, -.045, .045, .13)]
@model
def solar():
    part('body'); box((0, 0, .05), (1.1, 1.1, .1), 'concrete', .02); cyl((0, 0, .6), .08, 1.1, 'steel'); box((.2, -.25, .35), (.3, .22, .4), 'grey', .02); pipe(bend([(.2, -.25, .55), (.2, -.1, .8), (0, 0, .9)], .06), .015, 'rubber')
    part('panel', (0, 0, 1.15)); R = (-.5, 0, 0); RM = Euler(R).to_matrix(); c = Vector((0, 0, 1.22))
    box(c, (1.9, 1.85, .05), 'steel', .01, R); box(c + RM @ Vector((0, 0, .03)), (1.82, 1.77, .02), 'solar', .003, R)
    for x in (-.605, 0, .605): box(c + RM @ Vector((x, 0, .042)), (.018, 1.8, .012), 'white', .002, R)
    for y in (-.6, -.2, .2, .6): box(c + RM @ Vector((0, y, .042)), (1.84, .014, .012), 'white', .002, R)
    box(c + RM @ Vector((0, 0, -.06)), (1.5, .08, .08), 'dark', .01, R); box(c + RM @ Vector((0, 0, -.1)), (.16, .5, .1), 'dark', .01, R)
@model
def turbine():
    """A tower of flanged tubes with a door, a head that looks for the wind, a small wheel that measures it (cups)."""
    part('body'); lathe([(.97, 0), (.97, .16), (.90, .22), (.52, .26), (.50, .30), (.36, .30)], 'concrete', n=40); bolts([(.44 * cos(k * pi / 8), .44 * sin(k * pi / 8), .32) for k in range(16)], .028); lathe([(.42, .30), (.42, .34), (.31, .36), (.292, 2.70), (.315, 2.71), (.315, 2.79), (.290, 2.80), (.245, 5.30), (.268, 5.31), (.268, 5.39), (.243, 5.40), (.178, 8.10), (.215, 8.13), (.215, 8.20)], 'white', n=40); [bolts([(r * cos(a), r * sin(a), z) for a in [k * pi / 8 for k in range(16)]], .012, 'steel') for r, z in ((.318, 2.75), (.271, 5.35))]; [lathe([(r, z), (r + .004, z), (r - .004, z + .34), (r - .008, z + .34)], 'paint', n=40) for r, z in ((.304, 1.9), (.227, 6.9))]
    hull([(-.17, -.36, .36), (.17, -.36, .36), (.17, -.27, .36), (-.17, -.27, .36), (-.17, -.36, 1.42), (.17, -.36, 1.42), (.17, -.25, 1.42), (-.17, -.25, 1.42)], [(0, 1, 2, 3), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)], 'dark', .02); box((0, -.365, .90), (.27, .012, .94), 'paint', .01); [box((0, -.374, 1.10 + k * .05), (.17, .008, .018), 'dark', .003) for k in range(4)]; box((.09, -.38, .86), (.02, .03, .07), 'steel', .004); [box((0, -.52 - k * .13, .28 - k * .09), (.42, .15, .035), 'steel', .006) for k in range(3)]; ladder(.33, 0, 1.6, 8.0, .26)
    box((-.72, .28, .42), (.44, .32, .54), 'grey', .035); [box((-.72 + (k - 2) * .07, .122, .44), (.03, .012, .30), 'dark', .003) for k in range(5)]; pipe(bend([(-.52, .28, .30), (-.36, .18, .27), (-.22, .12, .40)], .08, 5), .028, 'rubber', 10); cyl((-.72, .28, .74), .05, .10, 'copper', n=16)
    part('head', (0, 0, 8.3)); lathe([(.215, 8.20), (.215, 8.26), (.17, 8.28)], 'dark', n=32); hull([(-.27, -1.05, 8.24), (.27, -1.05, 8.24), (.27, .40, 8.20), (-.27, .40, 8.20), (-.25, -1.12, 8.62), (.25, -1.12, 8.62), (.25, .42, 8.68), (-.25, .42, 8.68)], [(0, 1, 2, 3), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)], 'white', .10); [box((s * .268, -.75 + k * .10, 8.44), (.014, .05, .16), 'dark', .004) for s in (-1, 1) for k in range(5)]; box((0, -.35, 8.445), (.565, 1.30, .028), 'paint', .008); [box((s * .13, -.45, 8.70), (.03, .62, .05), 'steel', .006) for s in (-1, 1)]; cyl((0, .46, 8.44), .20, .10, 'dark', (pi / 2, 0, 0), n=28); lamp((0, -.86, 8.70), 'red', .04); tube((-.16, -1.0, 8.62), (-.16, -1.0, 8.98), .012, 'steel', 8); prism([(-1.12, 8.36), (-1.70, 8.30), (-1.80, 8.92), (-1.50, 8.92)], .03, 'paint', (-.015, 0, 0), (pi / 2, 0, pi / 2), .008); tube((0, -1.05, 8.45), (0, -1.45, 8.45), .025, 'steel', 10)
    part('cups', (-.16, -1.0, 8.98)); cyl((-.16, -1.0, 8.98), .022, .05, 'dark', n=12); [(tube((-.16, -1.0, 8.98), (-.16 + .15 * cos(a), -1.0 + .15 * sin(a), 8.98), .006, 'steel', 6), lathe([(0, 0), (.035, .008), (.045, .04), (.040, .04), (0, .012)], 'red', (-.16 + .16 * cos(a), -1.0 + .16 * sin(a), 8.98), (pi / 2, 0, a), 14)) for a in [k * 2 * pi / 3 for k in range(3)]]
    part('rotor', (0, .62, 8.4)); lathe([(.215, 0), (.225, .06), (.215, .16), (.15, .32), (.06, .40), (0, .41)], 'white', (0, .5, 8.4), (-pi / 2, 0, 0), 36); [cyl((.17 * cos(a), .60, 8.4 + .17 * sin(a)), .085, .16, 'dark', (0, pi / 2 - a, 0), n=20) for a in [pi / 2 + k * 2 * pi / 3 for k in range(3)]]; lathe([(.226, .05), (.232, .06), (.226, .08)], 'paint', (0, .5, 8.4), (-pi / 2, 0, 0), 36)
    for k in range(3):
        a = k * 2 * pi / 3; v = []; n = 16; m = 8; prof = ((-.35, 0), (-.18, .085), (.05, .115), (.35, .07), (.65, 0), (.35, -.025), (.05, -.045), (-.18, -.04))
        for i in range(n + 1):
            q = i / n; r = .15 + 3.3 * q; ch = (.14 + .38 * min(1, q * 5) ** 1.5) * (1 - .78 * q); tw = .62 * (1 - q) ** 1.4 + .05
            for px, py in prof: x = px * ch; y = py * ch * (1.5 - .5 * min(1, q * 5)); v.append((x * cos(tw) - y * sin(tw), .62 + x * sin(tw) + y * cos(tw) + .10 * q * q, r))
        f = [(i * m + j, i * m + (j + 1) % m, i * m + m + (j + 1) % m, i * m + m + j) for i in range(n) for j in range(m)] + [tuple(range(m)), tuple(n * m + j for j in range(m))]
        for lo, hi, mt in ((0, 13, 'white'), (13, 15, 'red'), (15, 16, 'white')):
            vv = v[lo * m:(hi + 1) * m]; h = hi - lo; ff = [(i * m + j, i * m + (j + 1) % m, i * m + m + (j + 1) % m, i * m + m + j) for i in range(h) for j in range(m)] + ([tuple(range(m))] if lo == 0 else []) + ([tuple(h * m + j for j in range(m))] if hi == n else []); o = hull(vv, ff, mt, 0, True); o.data.transform(Matrix.Translation((0, 0, 8.4)) @ Matrix.Rotation(a, 4, 'Y'))
@model
def silo():
    """Corrugated steel rings with bolts and stays, a cone, a fan on top, a weight on a cable that shows how full it is (weight), gauge = glowing window."""
    part('body'); cyl((0, 0, .1), 1.42, .2, 'concrete', n=48); prof = [(1.20, .2)] + [(1.20 + .022 * (k % 2), .24 + k * .0625) for k in range(49)] + [(1.20, 3.32)]; lathe(prof + [(1.27, 3.32), (1.27, 3.37), (.34, 3.95), (.30, 4.02), (0, 4.02)], 'white', n=60)
    for z in (.95, 1.70, 2.45, 3.18): lathe([(1.222, z - .05), (1.236, z - .045), (1.236, z + .045), (1.222, z + .05)], 'steel', n=60); bolts([(1.240 * cos(a), 1.240 * sin(a), z + d) for a in [2 * pi * k / 36 for k in range(36)] for d in (-.025, .025)], .011, 'dark')
    lathe([(1.225, 2.62), (1.232, 2.62), (1.232, 2.90), (1.225, 2.90)], 'paint', n=60)
    for k in range(10):
        a = 2 * pi * k / 10 + .31
        if abs(sin(a) - 1) < .12: continue
        box((1.262 * cos(a), 1.262 * sin(a), 1.76), (.05, .085, 3.08), 'steel', .010, (0, 0, a)); box((1.29 * cos(a), 1.29 * sin(a), .25), (.18, .16, .06), 'dark', .012, (0, 0, a)); tube((1.24 * cos(a), 1.24 * sin(a), 3.40), (.40 * cos(a), .40 * sin(a), 3.96), .018, 'steel', 8)
    # way in, chute, ladder with a cage, platform with a rail, the pipe that fills it
    chute(1.5, .3); box((-.62, -1.10, .92), (.10, .62, 1.05), 'dark', .02, (0, 0, .50)); slab4([(-.98, -.83, .46), (-.46, -1.18, .46), (-.46, -1.18, 1.38), (-.98, -.83, 1.38)], 'paint', .03, .006); lathe([(.07, 0), (.09, .01), (.07, .02), (.055, .01), (.07, 0)], 'red', (-.755, -1.065, .92), (pi / 2, 0, -.59), 20); ladder(-1.32, 0, .2, 3.5); [pipe([(-1.36 - .32 * sin(a), .34 * cos(a), z) for a in [pi * k / 10 for k in range(11)]], .012, 'paint', 6) for z in (1.7, 2.15, 2.6, 3.05, 3.5)]; [tube((-1.36 - .32 * sin(a), .34 * cos(a), 1.7), (-1.36 - .32 * sin(a), .34 * cos(a), 3.5), .009, 'paint', 6) for a in (.4, pi / 2, pi - .4)]
    rail([(.96 * cos(a), .96 * sin(a), 3.50) for a in [k * pi / 7 for k in range(15)]], .55); lathe([(.34, 4.0), (.40, 4.02), (.40, 4.10), (0, 4.14)], 'dark', n=32); lamp((.24, 0, 4.12)); pipe(bend([(1.42, -.42, .22), (1.42, -.42, 3.75), (.52, -.15, 4.12), (.22, -.06, 4.06)], .22, 7), .065, 'steel', 14); [box((1.36, -.40, z), (.16, .08, .05), 'dark', .008) for z in (.8, 1.8, 2.8)]; box((1.30, -.62, .62), (.24, .22, .34), 'green', .02); cyl((1.425, -.62, .68), .055, .012, 'bone', (0, pi / 2, 0), n=20, bevel=0)
    box((.55, 1.19, 1.75), (.10, .05, 2.75), 'bone', .006, (0, 0, -.44)); [box((.55 + .008, 1.222, .46 + k * .26), (.07 if k % 2 == 0 else .045, .01, .018), 'dark', .002, (0, 0, -.44)) for k in range(11)]; tube((.52, 1.24, .35), (.52, 1.24, 3.30), .005, 'dark', 6); cyl((.52, 1.24, 3.34), .06, .03, 'steel', (pi / 2, 0, -.44), n=18)
    part('weight', (.52, 1.25, .42)); lathe([(0, -.07), (.04, -.06), (.05, 0), (.035, .06), (0, .07)], 'red', (.52, 1.25, .42), n=18); box((.575, 1.235, .42), (.09, .012, .02), 'red', .003, (0, 0, -.44))
    part('vent', (0, 0, 4.14)); lathe([(.10, 0), (.22, .03), (.24, .10), (.20, .20), (.08, .26), (0, .27)], 'steel', (0, 0, 4.14), n=24); [box((.215 * cos(a), .215 * sin(a), 4.255), (.045, .010, .15), 'grey', .002, (0, 0, a + .7)) for a in [2 * pi * k / 16 for k in range(16)]]
    part('gauge', (0, 0, .5)); box((.93, .8, 1.8), (.02, .1, 2.6), 'glow', .004, (0, 0, .7))
@model
def thumper():
    part('body'); box((0, 0, .1), (1.9, 1.9, .2), 'steel', .03); cyl((0, 0, .24), .62, .12, 'dark', n=32)
    for x in (-.75, .75):
        for y in (-.75, .75): tube((x, y, .15), (x * .35, y * .35, 4.0), .06, 'paint', 12)
    for z, k in ((1.3, .77), (2.5, .57), (3.9, .36)):
        e = .75 * k
        for a, b in (((-e, -e), (e, -e)), ((e, -e), (e, e)), ((e, e), (-e, e)), ((-e, e), (-e, -e))): tube((*a, z), (*b, z), .035, 'paint')
    box((0, 0, 4.05), (.75, .75, .3), 'dark', .04); lamp((0, 0, 4.2), 'red', .07); cyl((.78, 0, .55), .2, .7, 'spice', n=20); cyl((.78, 0, .93), .22, .08, 'steel', n=20); panel((0, -.82, .8), .34, .5)
    part('hammer', (0, 0, 1.0)); cyl((0, 0, 1.0), .42, .9, 'rust', n=28, bevel=.05); cyl((0, 0, 1.0), .44, .12, 'dark', n=28); cyl((0, 0, 2.4), .09, 2.2, 'steel')
@model
def wormdock():
    part('body'); box((0, .6, .16), (5.8, 4.6, .32), 'concrete', .05); pass
    for s in (-1, 1):
        for y in (-1.4, .2, 1.8):  # ribs the worm rests between
            P = [(s * (2.5 - .25 * t * t * 0 - 1.9 * (t ** 3)), y - .9 * (1 - t) * 0, .3 + 3.6 * sin(t * pi / 2)) for t in [k / 10 for k in range(11)]]
            for a, b in zip(P, P[1:]): tube(a, b, .11, 'paint', 12)
            box((s * 2.5, y, .5), (.5, .6, .5), 'dark', .04); lamp((s * .62, y, 3.98))
        tube((s * 2.38, -1.4, 1.6), (s * 2.38, 1.8, 1.6), .06, 'steel'); tube((s * 1.6, -1.4, 3.2), (s * 1.6, 1.8, 3.2), .06, 'steel')
    hull([(-1.9, -2.9, .02), (1.9, -2.9, .02), (1.9, -1.6, .34), (-1.9, -1.6, .34), (-1.9, -2.9, 0), (1.9, -2.9, 0), (1.9, -1.6, 0), (-1.9, -1.6, 0)], [(0, 1, 2, 3), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)], 'steel', .01)
    frustum((0, 1.3, .4), (1.6, 1.0), (3.6, 2.2), 1.0, 'steel', .03, True); box((0, 2.5, .6), (1.4, .9, .6), 'paint', .05); cyl((2.4, 2.45, .95), .32, 1.3, 'spice', n=28); cyl((2.4, 2.45, 1.63), .35, .1, 'steel', n=28); panel((-2.3, 2.5, .9), .5, .7); motor((-1.1, 2.6, 1.0), s=1.2)
    for k in range(5): box((-1.5 + k * .75, -2.2, .2), (.5, .12, .02), 'glow', 0, (.24, 0, 0))
    part('out'); chute(3.0, .3, .8)
    for n, r in (('outR', -pi / 2), ('outL', pi / 2)):   # the worm brings more than one belt can take away
        part(n); chute(3.0, .3, .8); turn(parts[-1], r)
@model
def tradepad():
    part('body'); prism([(2.45 * cos(a + pi / 8) * 1.06, 2.45 * sin(a + pi / 8) * 1.06) for a in [k * pi / 4 for k in range(8)]], .3, 'concrete', bevel=.05); cyl((0, 0, .33), 2.1, .08, 'dark', n=56)
    lathe([(1.75, 0), (1.75, .012), (1.9, .012), (1.9, 0)], 'glow', (0, 0, .37), n=56); lathe([(1.2, 0), (1.2, .012), (1.25, .012), (1.25, 0)], 'white', (0, 0, .37), n=48)
    for a in range(4): r = a * pi / 2; v = Vector((sin(r), cos(r), 0)); box(v * 2.36 + Vector((0, 0, .36)), (.95, .3, .12), 'paint', .02, (0, 0, -r)); box(v * 2.36 + Vector((0, 0, .45)), (.7, .22, .08), 'rubber', .01, (0, 0, -r))
    for a in (pi / 4, 3 * pi / 4, 5 * pi / 4): cyl((2.25 * cos(a), 2.25 * sin(a), .9), .05, 1.2, 'steel'); lamp((2.25 * cos(a), 2.25 * sin(a), 1.5), 'glow', .07)
    box((-1.62, -1.62, 1.3), (.14, .14, 2.0), 'dark', .02); box((-1.62, -1.62, 2.4), (1.5, .16, .85), 'grey', .04, (0, 0, -pi / 4)); box(Vector((-1.62, -1.62, 2.4)) + Vector((-.065, -.065, 0)), (1.36, .04, .7), 'sign', .01, (0, 0, -pi / 4)); box(Vector((-1.62, -1.62, 2.4)) + Vector((.065, .065, 0)), (1.36, .04, .7), 'sign', .01, (0, 0, -pi / 4))
    part('crate', (0, 0, .4)); box((0, 0, .95), (1.5, 2.3, 1.1), 'paint', .03)
    for y in (-1.15, -.4, .4, 1.15): box((0, y, .95), (1.56, .09, 1.16), 'dark', .015)
    for y in (-1, 1):  # doors at both ends
        for x in (-.36, .36):
            box((x, y * 1.2, .95), (.66, .05, .98), 'paint', .012)
            for z in (.62, .95, 1.28): box((x, y * 1.232, z), (.54, .025, .05), 'paint', .008)
        for x in (-.1, .1): cyl((x, y * 1.25, .95), .016, 1.0, 'steel', n=10)
    for x in (-.75, .75): box((x, 0, 1.5), (.09, 2.34, .09), 'dark', .012); box((x, 0, .42), (.09, 2.34, .09), 'dark', .012)
@model
def outpost():
    part('body'); cyl((0, 0, .12), 1.45, .24, 'concrete', n=36); lathe([(1.15, .2), (1.18, .9), (1.12, 1.35), (.92, 1.8), (.55, 2.15), (0, 2.28)], 'white', n=40)
    for k in range(8): a = k * pi / 4 + pi / 8; pipe([(1.17 * cos(a), 1.17 * sin(a), .24)] + [(r * cos(a), r * sin(a), z) for r, z in ((1.2, .9), (1.14, 1.35), (.94, 1.8), (.57, 2.16), (.2, 2.29))], .035, 'grey')
    box((0, 1.15, .85), (.95, .5, 1.3), 'paint', .06); box((0, 1.41, .8), (.7, .03, 1.1), 'dark', .02); box((0, 1.43, 1.1), (.4, .02, .3), 'screen', .01)
    for a in (pi, 0): cyl((1.13 * cos(a), 1.13 * sin(a), 1.1), .24, .12, 'screen', (0, pi / 2, 0), n=24); lathe([(.24, 0), (.32, 0), (.32, .1), (.24, .1)], 'dark', (1.13 * cos(a), 0, 1.1), (0, pi / 2 if a == 0 else -pi / 2, 0), n=24)
    cyl((-.5, -.6, 3.3), .03, 2.6, 'steel'); lamp((-.5, -.6, 4.6), 'red'); cyl((.45, -.5, 2.3), .03, .5, 'steel'); lamp((.35, 1.3, 1.52), 'lamp', .04)
    part('dish', (.45, -.5, 2.5)); lathe([(.0, 0), (.3, .05), (.5, .18), (.52, .2), (.3, .07), (0, .02)], 'white', (.45, -.5, 2.5), (.6, .3, 0), n=28); tube((.45, -.5, 2.5), (.45 + .1, -.5 - .2, 2.8), .012, 'steel'); lamp((.55, -.7, 2.78), 'red', .02)
def sheet(P, nu, nv, mats, th=.03, stripe=1):
    """cloth: P(u, v) for u, v in 0..1; stripes of nu/stripe rows in turn"""
    pt = [[Vector(P(a / nu, b / nv)) for b in range(nv + 1)] for a in range(nu + 1)]; no = [[None] * (nv + 1) for _ in range(nu + 1)]
    for a in range(nu + 1):
        for b in range(nv + 1): d1 = pt[min(nu, a + 1)][b] - pt[max(0, a - 1)][b]; d2 = pt[a][min(nv, b + 1)] - pt[a][max(0, b - 1)]; n = d1.cross(d2); no[a][b] = n.normalized() if n.length > 1e-9 else Vector((0, 0, 1))
    for m, mat in enumerate(mats):
        bm = bmesh.new(); top = {}; bot = {}
        def V(d, a, b, s):
            if (a, b) not in d: d[a, b] = bm.verts.new(pt[a][b] + no[a][b] * th * s)
            return d[a, b]
        for a in range(nu):
            if a // stripe % len(mats) != m: continue
            for b in range(nv):
                q = ((a, b), (a + 1, b), (a + 1, b + 1), (a, b + 1)); bm.faces.new([V(top, *c, .5) for c in q]); bm.faces.new([V(bot, *c, -.5) for c in reversed(q)])
                for (c, d, edge) in ((q[0], q[1], b == 0), (q[2], q[3], b == nv - 1), (q[1], q[2], a == nu - 1), (q[3], q[0], a == 0)):
                    if edge: bm.faces.new((V(top, *d, .5), V(top, *c, .5), V(bot, *c, -.5), V(bot, *d, -.5)))
        me = bpy.data.meshes.new('m'); bm.normal_update(); bm.to_mesh(me); bm.free(); o = bpy.data.objects.new('o', me); bpy.context.scene.collection.objects.link(o)
        for f in me.polygons: f.use_smooth = True
        e = o.modifiers.new('e', 'EDGE_SPLIT'); e.split_angle = 1.0; cur['objs'].append((o, mat))
def tentof(X, Y, R, up):
    """The big tent, X and Y = half its inside. The door keeps its size."""
    PK = 3.83 + up; random.seed(5); part('body')
    def roof(x, y):
        a, b = abs(y) / Y, max(0, abs(x) - R) / (X - R); u = min(1, (a ** 2.4 + b ** 2.4) ** (1 / 2.4)); sag = .16 * max(0, 1 - (x / R) ** 2) * (1 - u) ** 2; e = max(abs(x) / X, abs(y) / Y) ** 14
        return 2.08 + (1.75 + up) * (1 - u) ** 1.35 - sag - e * .07 * (1 - abs(math.sin(x * 1.848 + pi / 2 if abs(y) / Y > abs(x) / X else y * 2.244)))
    sheet(lambda u, v: ((u * 2 - 1) * X, (v * 2 - 1) * Y, roof((u * 2 - 1) * X, (v * 2 - 1) * Y)), 48, 40, ('canvas', 'canvas', 'stripe'), .035, 4)
    # the hanging edge, scalloped
    def rim(t):
        L = 4 * X + 4 * Y; s = t * L
        if s < 2 * X: return (-X + s, Y), (0, 1)
        s -= 2 * X
        if s < 2 * Y: return (X, Y - s), (1, 0)
        s -= 2 * Y
        if s < 2 * X: return (X - s, -Y), (0, -1)
        return (-X, -Y + s - 2 * X), (-1, 0)
    def val(u, v):
        (x, y), (nx, ny) = rim(min(u, .99999)); d = .16 + .15 * abs(math.sin(u * 62 * pi / 2)); return (x + nx * (.02 + .03 * v), y + ny * (.02 + .03 * v), roof(x, y) + .02 - v * d)
    part('edge'); sheet(val, 248, 3, ('stripe',), .025); parts.remove(cur); hang = cur; globals()['cur'] = parts[-1]
    # walls in folds, open in front
    def wall(p, q, k):
        a, b = Vector(p), Vector(q); d = (b - a).normalized(); n = Vector((d.y, -d.x))
        def P(u, v): c = a.lerp(b, u); w = (.05 + .09 * v) * math.sin(u * k * 2 * pi) + .04 * math.sin(u * k * 5.1); o = c + n * (w - .10 + .12 * v); return (o.x, o.y, roof(c.x * .995, c.y * .995) * (1 - v) - .10 * v)
        sheet(P, k * 10, 8, ('canvas',), .03)
    wall((-X, -Y), (X, -Y), 13); wall((-X, Y), (-X, -Y), 11); wall((X, -Y), (X, Y), 11); wall((-1.75, Y), (-X, Y), 4); wall((X, Y), (1.75, Y), 4)
    # curtains tied to the front poles
    for s in (-1, 1):
        part('tied' + ('L' if s < 0 else 'R'))
        def cur_(u, v): w = .10 + .26 * abs(v - .55) ** 1.1 * (1.6 if v < .55 else .7); a = u * 2 * pi; r = 1 + .22 * math.sin(a * 7); return (s * 1.62 + w * r * cos(a) * 1.15, Y - .02 + w * r * sin(a) * .7, 2.06 - v * 2.06)
        sheet(cur_, 56, 14, ('stripe',), .02); lathe([(.135, -.05), (.155, 0), (.135, .05)], 'rug2', (s * 1.62, Y - .02, .93), n=20)
    # the same curtains drawn: pleats from the post to the middle, squeezed together by the game when they open
    for s in (-1, 1):
        part('shut' + ('L' if s < 0 else 'R'), (s * 1.74, Y - .03, 0))
        def pl(u, v): return (s * (1.74 - 1.78 * u), Y - .03 + (.045 + .035 * v) * sin(u * 2 * pi * 11) + .02 * sin(u * 31 + v * 3), 2.07 - 2.05 * v + .012 * sin(u * 2 * pi * 11) * v)
        sheet(pl, 110, 12, ('stripe',), .02)
        for k in range(12): u = (k + .25) / 11.5; lathe([(.017, -.006), (.024, 0), (.017, .006), (.012, 0), (.017, -.006)], 'gold', (s * (1.74 - 1.78 * u), Y - .03, 2.075), (0, pi / 2, 0), 12)
    part('body'); tube((-1.74, Y - .03, 2.095), (1.74, Y - .03, 2.095), .014, 'wood', 10)
    for x, y, h in [(-R, 0, PK + .03), (R, 0, PK + .03)] + [(s * X * .985, t * Y * .985, 2.12) for s in (-1, 1) for t in ((-1, 0, 1) if Y < 3.5 else (-1, -.34, .34, 1))] + [(s * 1.72, Y * .985, 2.12) for s in (-1, 1)]: cyl((x, y, h / 2 - .1), .05 if h > 3 else .038, h + .2, 'wood', n=14, bevel=.006); cyl((x, y, h + .04), .065, .09, 'gold', n=14)
    # a floor of canvas from wall to wall: lengths sewn together, a lip before the door that is pegged down
    part('floor'); rr = random.Random(9); W = [(rr.uniform(-X, X), rr.uniform(-Y, Y), rr.uniform(0, 6.28), rr.uniform(.5, 1.3)) for _ in range(34)]
    def low(x, y): return .030 + sum(.015 * math.exp(-((x - a) * cos(t) + (y - b) * sin(t)) ** 2 / .0042 - ((y - b) * cos(t) - (x - a) * sin(t)) ** 2 / (l * l * .12)) for a, b, t, l in W) + .0015 * sin(x * 3.1) * sin(y * 2.7)
    sheet(lambda u, v: ((u * 2 - 1) * (X - .02), (v * 2 - 1) * (Y - .02), low((u * 2 - 1) * X, (v * 2 - 1) * Y)), 90, 74, ('ground',), .010, 3)
    sheet(lambda u, v: ((u * 2 - 1) * 1.42, Y - .04 + v * .95, .031 - .030 * v ** 2 + .004 * sin(u * 23) * v), 36, 12, ('ground',), .010, 3)
    for k in range(-int((X - .4) / 1.15), int((X - .4) / 1.15) + 1): pipe([(k * 1.15, -Y + .06 + i * .1, low(k * 1.15, -Y + .06 + i * .1) + .009) for i in range(int((2 * Y - .1) / .1))], .0062, 'leather', 6); [box((k * 1.15 + .018 * e, -Y + .1 + i * .085, low(k * 1.15, -Y + .1 + i * .085) + .012), (.005, .040, .006), 'leather', 0) for i in range(int((2 * Y - .2) / .085)) for e in (-1, 1)]
    for s in (-1, 1): lathe([(.012, 0), (.026, 0), (.026, .005), (.012, .005)], 'gold', (s * 1.30, Y + .82, .010), n=18); cyl((s * 1.30, Y + .83, .02), .011, .20, 'wood', (.25, 0, 0), n=8, bevel=.003); lathe([(0, .0), (.020, .0), (.020, .012), (0, .016)], 'wood', (s * 1.30, Y + .80, .115), n=12)
    part('body')
    # rugs
    for x, y, w, d, r in ((0, .1, 2 * X - 2.4, 2 * Y - 2.4, 0), (-X + 1.6, -Y + 1.2, 2.2, 1.5, .12)):
        box((x, y, .053), (w, d, .035), 'rug', .01, (0, 0, r)); q = Euler((0, 0, r)).to_matrix()
        for k, m in ((.09, 'rug2'), (.24, 'canvas')): [box(Vector((x, y, .074)) + q @ Vector(c), z, m, .003, (0, 0, r)) for c, z in (((0, d / 2 - k, 0), (w - 2 * k, .05, .012)), ((0, k - d / 2, 0), (w - 2 * k, .05, .012)), ((w / 2 - k, 0, 0), (.05, d - 2 * k, .012)), ((k - w / 2, 0, 0), (.05, d - 2 * k, .012)))]
        for k in range(int(w / .55)): c = q @ Vector((-w / 2 + .5 + k * .55, 0, 0)); box((x + c.x, y + c.y, .075), (.26, .26, .012), 'rug2', .003, (0, 0, r + pi / 4)); box((x + c.x, y + c.y, .082), (.13, .13, .012), 'canvas', .003, (0, 0, r + pi / 4))
    # seats for the game
    for x, y in ((.8, -1.15), (-.9, -.9)): cyl((x, y, .42), .2, .05, 'leather', n=20, bevel=.02); [tube((x + .17 * cos(a), y + .17 * sin(a), .05), (x - .1 * cos(a), y - .1 * sin(a), .4), .016, 'wood') for a in (0, 2.09, 4.19)]
    # lantern on the ridge
    tube((-R, 0, 3.05 + up * .6), (R, 0, 3.05 + up * .6), .025, 'wood'); tube((0, 0, 3.05 + up * .6), (0, 0, 2.38), .008, 'dark', 6); lathe([(.0, 2.38), (.11, 2.32), (.09, 2.30), (.075, 2.28)], 'copper', n=20); lathe([(.07, 2.28), (.085, 2.2), (.07, 2.1), (.0, 2.1)], 'lamp', n=20); cyl((0, 0, 2.08), .095, .04, 'copper', n=20)
    parts.append(hang); part('ropes')
    for s in (-1, 1):
        for x, y, ex, ey in ((s * X, Y, s * 1.35, 1.35), (s * X, -Y, s * 1.35, -1.35), (s * X, 0, s * 1.7, 0), (s * 1.72, Y, 0, 1.7), (s * 1.5, -Y, 0, -1.7)): tube((x, y, 2.1), (x + ex, y + ey, .08), .011, 'canvas', 6); cyl((x + ex * 1.02, y + ey * 1.02, .06), .025, .34, 'wood', (.3 * -ey, .3 * ex, 0), n=8, bevel=.004)
    tube((-R, 0, 3.8 + up), (-R, 0, 5.0 + up), .02, 'wood', 8)
    part('flag', (-R, 0, 4.72 + up)); sheet(lambda u, v: (-R + .02 + u * .95, .07 * math.sin(u * 7) * u, 4.95 + up - v * .46 - .04 * u), 16, 5, ('stripe',), .012)
@model
def tent(): tentof(3.4, 2.8, 1.45, 0)
@model
def tent1(): tentof(4.2, 3.4, 1.85, .22)
@model
def tent2(): tentof(5.0, 4.0, 2.25, .42)
def berth(z, post=False):
    """A frame with a stretched cloth, a mattress, a pillow at the back and a blanket; z = height of the cloth."""
    for s in (-1, 1): tube((s * .44, -.96, z), (s * .44, .96, z), .024, 'wood', 12); tube((-.44, s * .95, z), (.44, s * .95, z), .020, 'wood', 10)
    sheet(lambda u, v: (-.44 + .88 * u, -.95 + 1.9 * v, z - .035 * sin(pi * u) * sin(pi * v)), 12, 20, ('canvas',), .012, 3); box((0, 0, z + .066), (.84, 1.86, .125), 'cloth', .05); [pipe([(e * .402, -.895, z + h), (e * .402, .895, z + h)], .006, 'canvas', 6) for e in (-1, 1) for h in (.022, .112)]; [cyl((x, y, z + .129), .012, .006, 'canvas', n=10, bevel=.002) for x in (-.22, .22) for y in (-.45, 0, .45, .78)]
    drape([((-.23, y, z + .172), (.23, y, z + .172), r_, r_) for y, r_ in ((-.80, .040), (-.75, .052), (-.69, .058), (-.63, .052), (-.58, .040))], 'white', .014, .012, .10, .35, 1)
    def bl(u, v): x = -.50 + 1.0 * u; e = max(0, abs(x) - .40) / .10; return (x * (1 - .04 * e), -.28 + 1.20 * v, z + .160 + .010 * sin(v * 13 + u * 5) + .008 * sin(u * 17 + v * 4) - .15 * e ** 1.5 + .018 * (1 if v < .06 else 0))
    sheet(bl, 40, 34, ('stripe',), .020, 3)
@model
def tentbed():
    part('body'); berth(.42); [tube((s * .44, y, 0), (-s * .44, y, .42), .018, 'steel', 8) for s in (-1, 1) for y in (-.72, 0, .72)]; [cyl((0, y, .21), .022, .05, 'dark', (pi / 2, 0, 0), n=10) for y in (-.72, 0, .72)]
@model
def tentbunk():
    part('body'); [(tube((s * .46, t * .97, 0), (s * .46, t * .97, 1.78), .030, 'wood', 14), lathe([(0, 0), (.036, 0), (.040, .02), (.022, .05), (0, .055)], 'wood', (s * .46, t * .97, 1.78), n=14)) for s in (-1, 1) for t in (-1, 1)]; berth(.38); part('up'); berth(1.22); part('body')
    for z in (.20, 1.58): tube((-.46, -.97, z), (.46, -.97, z), .018, 'wood', 10)
    [tube((.46, .97 - .30, .0) if 0 else (.46 + .02, .44 + k * .34, .05), (.46 + .02, .44 + k * .34, 1.50), .017, 'wood', 10) for k in (0, 1)]; [tube((.48, .44, .30 + k * .30), (.48, .78, .30 + k * .30), .014, 'wood', 10) for k in range(4)]; tube((-.46, -.9, 1.52), (-.46, .9, 1.52), .016, 'wood', 10)
    for s in (-1, 1):
        for t in (-1, 1): [wrap((s * .46, t * .97, z), .032, .032, 0, .008, 'rope', .1, 14, .002) for z in (.37, .385, 1.21, 1.225)]
@model
def tentchest():
    """Two strong boxes, the upper one open: the sand of the night goes in."""
    part('body')
    for z, r in ((0, .1), (.47, -.06)):
        c, q = cos(r), sin(r); P = lambda a, b, h: (a * c - b * q, a * q + b * c, z + h)
        for e in (-1, 1): [box(P(e * .345, -.20 + k * .134, .24), (.028, .128, .42), 'wood', .006, (0, 0, r)) for k in range(4)]; [box(P(-.27 + k * .135, e * .262, .24), (.130, .028, .42), 'wood', .006, (0, 0, r)) for k in range(5)]
        box(P(0, 0, .05), (.68, .52, .04), 'wood', .006, (0, 0, r)); [(box(P(0, e * .280, h), (.74, .012, .045), 'dark', .004, (0, 0, r)), box(P(e * .363, 0, h), (.012, .57, .045), 'dark', .004, (0, 0, r))) for e in (-1, 1) for h in (.09, .40)]
        bolts([P(a, e * .288, h) for a in (-.33, -.11, .11, .33) for e in (-1, 1) for h in (.09, .40)], .010, 'steel', (pi / 2, 0, r)); [pipe(bend([P(e * .365, -.10, .30), P(e * .395, -.10, .27), P(e * .395, .10, .27), P(e * .365, .10, .30)], .02), .010, 'rope', 8) for e in (-1, 1)]
        if z == 0: [box(P(-.27 + k * .135, 0, .455), (.132, .56, .026), 'wood', .005, (0, 0, r)) for k in range(5)]
@model
def maptable():
    """A heavy table with a shallow tray. The little desert in it is made by the game (Views.Relief): one metre wide, from z .80 up."""
    part('body'); [(box((s * .56, t * .46, .36), (.085, .085, .72), 'wood', .012), box((s * .56, t * .46, .04), (.11, .11, .08), 'dark', .008)) for s in (-1, 1) for t in (-1, 1)]; [box((0, t * .46, .18), (1.05, .05, .07), 'wood', .008) for t in (-1, 1)]; box((0, 0, .18), (.06, .90, .06), 'wood', .008)
    [box((-.52 + k * .208, 0, .745), (.204, 1.14, .045), 'wood', .006) for k in range(6)]; [box((0, t * .535, .80), (1.20, .05, .085), 'wood', .010) for t in (-1, 1)]; [box((s * .575, 0, .80), (.05, 1.12, .085), 'wood', .010) for s in (-1, 1)]; [lathe([(0, 0), (.020, 0), (.016, .010), (0, .013)], 'gold', (s * .575, t * .535, .842), n=14) for s in (-1, 1) for t in (-1, 1)]
    # what lies about: dividers, a rolled map, a small brush
    cyl((.0, .600, .705), .024, .62, 'canvas', (0, pi / 2, 0), n=18, bevel=.004) if 0 else None; [tube((.44, -.40, .775), (.44 + e * .03, -.30, .772), .003, 'gold', 6) for e in (-1, 1)]
    box((0, .564, .795), (.34, .012, .050), 'gold', .004); [box((s * .02, .571, .795), (.012, .004, .030), 'dark', 0) for s in (-4, 0, 4)]
@model
def mappin(): part('body'); tube((0, 0, 0), (0, 0, .060), .0012, 'steel', 6); lathe([(0, -.0085), (.0060, -.0060), (.0085, 0), (.0060, .0060), (0, .0085)], 'red', (0, 0, .064), n=14)
@model
def wardrobe():
    """A trunk of clothes and a tall mirror beside it. The glass itself is drawn by the game, .56 x 1.50 at (.42, .032, 1.00)."""
    part('body'); z = .30
    [box((-.62 + k * .125, e * .235, .25), (.120, .024, .38), 'hide', .006) for k in range(6) for e in (-1, 1)]; [box((-.685 + e, 0, .25), (.024, .48, .38), 'hide', .006) for e in (0, .74)]; box((-.31, 0, .07), (.76, .48, .04), 'wood', .006)
    [(box((-.31, e * .250, h), (.80, .010, .040), 'leather', .003), bolts([(-.66 + k * .14, e * .257, h) for k in range(6)], .009, 'gold', (pi / 2, 0, 0))) for e in (-1, 1) for h in (.10, .41)]
    lid = lambda u, v: (-.70 + .78 * u, -.245 - .055 * sin(v * pi) - .05 * v, .44 + .46 * v); sheet(lid, 8, 12, ('hide',), .030, 3); [box((-.56 + k * .25, -.315, .67), (.030, .010, .44), 'leather', .003, (.10, 0, 0)) for k in range(3)]
    for k, (x, y, m, w_) in enumerate(((-.52, .06, 'wrap', .12), (-.30, -.06, 'cloth', .13), (-.10, .08, 'stripe', .10), (-.34, .12, 'denim' if 0 else 'pants', .11))): drape([((x - w_, y, .40 + .03 * k), (x + w_, y, .42 + .03 * k), .065, .070), ((x + w_ * .6, y + .05, .43 + .03 * k), (x + w_ * .7, y + .20, .36), .05, .045)], m, .010, .014, .06, .35)
    for e in (-1, 1): box((.42 + e * .315, 0, 1.00), (.065, .045, 1.64), 'wood', .012); tube((.42 + e * .315, -.02, 1.70), (.42 + e * .315, -.42, .02), .018, 'wood', 10); lathe([(0, 0), (.026, 0), (.030, .02), (.012, .045), (.018, .065), (0, .085)], 'gold', (.42 + e * .315, 0, 1.82), n=16)
    for h in (.205, 1.795): box((.42, 0, h), (.68, .045, .065), 'wood', .012)
    lathe([(0, 0), (.060, 0), (.066, .012), (.045, .022), (0, .026)], 'gold', (.42, .022, 1.82), (-pi / 2, 0, 0), 20); box((.42, -.012, 1.00), (.60, .016, 1.56), 'wood', .004)
    tube((.42 - .36, 0, 1.55), (.42 - .50, .02, 1.57), .010, 'gold', 8); flesh([((-.10, .03, 1.60), (-.10, .03, 1.56), .05, .05)], 'hide', .012); lathe([(.17, 0), (.18, .008), (.10, .02), (.085, .10), (.05, .115), (0, .11)], 'straw', (-.10, .03, 1.58), (.15, 0, 0), 28)
@model
def tree():
    part('body'); r = random.Random(11); top = []; skin = []
    def limb(p, d, l, w, k):
        a = r.uniform(-.14, .14); m = p + d * l * .5 + Vector((a, r.uniform(-.14, .14), .05)) * l; q = p + d * l + Vector((-a * .5, 0, .02)) * l; skin.append((tuple(p), tuple(m), w, w * .84)); skin.append((tuple(m), tuple(q), w * .84, w * .66))
        if k == 0: top.append(q); return
        for i in range(3 if k == 2 else 2): a = r.random() * 6.28; e = (d * .55 + Vector((cos(a), sin(a), .42 + .2 * r.random())) * .75).normalized(); limb(q, e, l * r.uniform(.62, .82), w * .62, k - 1)
    limb(Vector((0, 0, -.1)), Vector((.12, .05, 1)).normalized(), 1.15, .105, 2)
    for k in range(6): a = k * 1.05 + r.uniform(-.2, .2); skin.append(((.05 * cos(a), .05 * sin(a), .22), (.26 * cos(a), .26 * sin(a), -.08), .062, .030))
    flesh(skin, 'trunk', .016); o = cur['objs'][-1][0]; o.modifiers['d'].ratio = .30
    for q in list(top)[::2]: d = Vector((r.uniform(-1, 1), r.uniform(-1, 1), .5)).normalized(); pipe([tuple(q), tuple(q + d * .22 + Vector((0, 0, .05))), tuple(q + d * .42)], .010, 'trunk', 6)
    v = []; f = []
    for c in top:
        for n in range(210):
            a = r.random() * 6.28; b = r.uniform(-.35, 1); d = r.random() ** .5 * .68; p = c + Vector((cos(a) * d, sin(a) * d, .10 + b * .30 * (1 - d))); g = r.random() * 6.28; u = Vector((cos(g), sin(g), r.uniform(-.45, .35))) * r.uniform(.036, .066); w = Vector((-sin(g), cos(g), r.uniform(-.3, .3))) * r.uniform(.012, .020); i = len(v); v += [p - u, p + w, p + u, p - w]; f += [(i, i + 1, i + 2, i + 3)]
    leaf(v, f)
@model
def blower():
    part('body'); box((0, 0, .08), (1.9, 1.9, .16), 'concrete', .03); box((0, -.25, .42), (1.1, 1.0, .55), 'paint', .06); [box((s * .56, -.25, .42 + k * .09), (.02, .7, .035), 'dark', .003) for s in (-1, 1) for k in range(-2, 3)]; panel((.72, -.82, .75), .3, .4); [tube((s * .5, .1, .6), (s * .62, .2, 1.45), .05, 'steel') for s in (-1, 1)]
    lathe([(.70, -.42), (.78, -.38), (.72, -.1), (.70, .3), (.76, .46), (.70, .48), (.64, .3), (.66, -.1), (.70, -.38)], 'paint', (0, .15, 1.45), (-pi / 2, 0, 0), 48); lathe([(.17, -.36), (.17, .22), (.10, .34), (0, .36)], 'dark', (0, .15, 1.45), (-pi / 2, 0, 0), 28)
    for k in range(3): a = k * 2 * pi / 3; tube((.15 * cos(a), .40, 1.45 + .15 * sin(a)), (.68 * cos(a), .40, 1.45 + .68 * sin(a)), .02, 'steel', 8)
    [lathe([(q, 0), (q + .012, .01), (q, .02)], 'steel', (0, .60, 1.45), (-pi / 2, 0, 0), 40) for q in (.2, .34, .48, .62)]; lamp((0, -.3, .69), 'glow', .05)
    part('fan', (0, .02, 1.45))
    for k in range(7):
        a = k * 2 * pi / 7; c, q = cos(a), sin(a); R = lambda d, t, y: (d * c - t * q, .02 + y, 1.45 + d * q + t * c); hull([R(.16, -.05, -.06), R(.16, .05, .06), R(.62, .13, .08), R(.62, -.13, -.08), R(.16, -.05, -.045), R(.16, .05, .075), R(.62, .13, .095), R(.62, -.13, -.065)], [(0, 1, 2, 3), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)], 'steel', .004)
# ---------------- what lies on the floor of the desert
def star(z0, z1, r0, r1, mat, at, n=16, dip=.07):
    """a fluted shaft"""
    x, y, z = at; m = n * 4; bm = bmesh.new(); rings = []
    for k in range(7):
        t = k / 6; r = r0 + (r1 - r0) * t; rings.append([bm.verts.new((x + r * (1 - dip * (.5 + .5 * cos(i * 2 * pi / 4)) ** .6 * 1.0) * cos(i * 2 * pi / m), y + r * (1 - dip * (.5 + .5 * cos(i * 2 * pi / 4)) ** .6) * sin(i * 2 * pi / m), z + z0 + (z1 - z0) * t)) for i in range(m)])
    for a, b in zip(rings, rings[1:]): [bm.faces.new((a[i], a[(i + 1) % m], b[(i + 1) % m], b[i])) for i in range(m)]
    bm.faces.new(rings[-1]); bm.faces.new(list(reversed(rings[0]))); add(bm, mat, 0, True)
@model
def whale():
    """14 m of bones, half sunk in the floor of the old sea; the head is forward"""
    part('body'); r = random.Random(4); sp = lambda t: Vector((.35 * math.sin(t * 2.2), 3.6 - 10.4 * t, 1.25 + .28 * math.sin(t * 3.0) - 1.15 * t * t))
    for k in range(30):
        t = k / 29; p = sp(t); q = .25 * (1 - .68 * t); d = (sp(min(1, t + .02)) - sp(max(0, t - .02))).to_track_quat('Z', 'Y').to_euler(); lathe([(0, -q * .52), (q * .8, -q * .52), (q * .62, 0), (q * .8, q * .52), (0, q * .52)], 'bone', p, d, 16)
        if t < .8: hull([p + Vector((-.03, -.09, q * .4)), p + Vector((.03, -.09, q * .4)), p + Vector((.03, .09, q * .4)), p + Vector((-.03, .09, q * .4)), p + Vector((-.02, -.28, q * 2.5)), p + Vector((.02, -.28, q * 2.5)), p + Vector((.02, -.12, q * 2.6)), p + Vector((-.02, -.12, q * 2.6))], [(0, 1, 2, 3), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)], 'bone', .01); [tube(p, p + Vector((s * q * 2.2, -.1, -.03)), q * .2, 'bone', 8) for s in (-1, 1)]
    for k in range(12):
        t = .04 + k * .047; p = sp(t); g = 1.0 + .75 * math.sin(pi * min(1, (k + 1.5) / 9)); w = 1.0 + .55 * math.sin(pi * min(1, (k + 2) / 10))
        for s in (-1, 1):
            if (k, s) in ((4, 1), (9, -1)): continue
            cut = .62 if (k, s) in ((7, 1), (2, -1)) else 1; pipe([p + Vector((s * w * math.sin(a * 1.95) * 1.02, -.42 * a, .16 + .42 * math.sin(a * 2.2) - g * 1.15 * a * a)) for a in [q / 12 * cut * 1.28 for q in range(13)]], .062 - .0016 * k, 'bone', 8)
    pipe([(1.15, 1.7, .12), (1.9, 1.3, .16), (2.7, .5, .06)], .07, 'bone', 8)
    # the skull: a long beak, two brows, the jaw bones beside it
    hull([(-.95, 3.7, .35), (.95, 3.7, .35), (.62, 5.2, .25), (-.62, 5.2, .25), (-.62, 3.8, 1.7), (.62, 3.8, 1.7), (.40, 5.1, 1.15), (-.40, 5.1, 1.15)], [(0, 1, 2, 3), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)], 'bone', .16)
    hull([(-.5, 5.0, .3), (.5, 5.0, .3), (.09, 8.0, .10), (-.09, 8.0, .10), (-.34, 5.0, 1.1), (.34, 5.0, 1.1), (.06, 7.9, .34), (-.06, 7.9, .34)], [(0, 1, 2, 3), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)], 'bone', .07)
    for s in (-1, 1): pipe([(s * 1.05, 4.0, .28), (s * 1.35, 5.2, .22), (s * 1.05, 6.8, .16), (s * .32, 8.25, .10)], .115, 'bone', 10); lathe([(.10, -.05), (.30, -.02), (.33, .05), (.22, .10), (.12, .02)], 'bone', (s * .80, 4.25, .95), (0, s * pi / 2, 0), 20)
@model
def ammonite():
    part('body'); P = []; n = 110
    for k in range(n): t = k / (n - 1); a = t * 6.2 * pi; rr = .06 + .52 * t ** 1.6; P.append((Vector((rr * cos(a), rr * sin(a), .02 + .05 * t)), .03 + .135 * t ** 1.5))
    bm = bmesh.new(); rings = []
    for i, (p, w) in enumerate(P):
        d = (P[min(n - 1, i + 1)][0] - P[max(0, i - 1)][0]).normalized(); s = d.cross(Vector((0, 0, 1))).normalized(); q = w * (1 + .11 * (i % 2)); rings.append([bm.verts.new(p + s * cos(b) * q + Vector((0, 0, 1)) * sin(b) * q * .8) for b in [j * pi / 6 for j in range(12)]])
    for a, b in zip(rings, rings[1:]): [bm.faces.new((a[j], a[(j + 1) % 12], b[(j + 1) % 12], b[j])) for j in range(12)]
    bm.faces.new(rings[0]); bm.faces.new(rings[-1]); add(bm, 'bone', 0, True)
def drum_stone(at, r, h, rot=(0, 0, 0)): cyl(at, r, h, 'stone', rot, n=40, bevel=.035)
@model
def columns():
    part('body')
    for k, y in enumerate((-4.2, -1.4, 1.4, 4.2)):
        box((0, y, .12), (1.25, 1.25, .5), 'stone', .05); lathe([(.52, .37), (.56, .42), (.52, .50), (.45, .53), (.49, .60), (.44, .66)], 'stone', (0, y, 0), n=40); h = (3.7, 3.7, 1.55, 3.7)[k]; star(.62, h, .40, .34, 'stone', (0, y, 0))
        if h > 3: lathe([(.34, h - .02), (.40, h + .05), (.36, h + .09), (.50, h + .26), (0, h + .26)], 'stone', (0, y, 0), n=40); box((0, y, h + .34), (1.1, 1.1, .16), 'stone', .03)
    box((0, -2.8, 4.36), (.82, 4.0, .48), 'stone', .06); box((0, -2.8, 4.66), (1.0, 4.2, .14), 'stone', .03)
    drum_stone((1.25, 1.9, .28), .36, 1.0, (pi / 2, 0, .5)); drum_stone((1.9, 3.1, .26), .35, .8, (pi / 2, .2, 1.3)); box((-1.1, 3.2, .18), (.9, 1.3, .4), 'stone', .06, (.15, .1, .5))
@model
def statue():
    """a robed keeper with a bowl in his hands"""
    part('body'); box((0, 0, .15), (2.1, 2.1, .5), 'stone', .06); box((0, 0, .7), (1.5, 1.5, .8), 'stone', .05); box((0, 0, 1.14), (1.7, 1.7, .14), 'stone', .03); z = 1.2; n = 72; bm = bmesh.new(); rings = []
    prof = [(.60, 0), (.57, .15), (.50, .6), (.44, 1.1), (.41, 1.5), (.44, 1.85), (.46, 2.1), (.40, 2.32), (.20, 2.46), (.15, 2.54)]
    for r0, h in prof: rings.append([bm.verts.new((r0 * (1 + .075 * max(0, 1 - h / 1.7) * math.sin(k * 2 * pi / n * 13)) * cos(k * 2 * pi / n) * 1.08, r0 * (1 + .075 * max(0, 1 - h / 1.7) * math.sin(k * 2 * pi / n * 13)) * sin(k * 2 * pi / n) * .82, z + h)) for k in range(n)])
    for a, b in zip(rings, rings[1:]): [bm.faces.new((a[k], a[(k + 1) % n], b[(k + 1) % n], b[k])) for k in range(n)]
    bm.faces.new(rings[-1]); add(bm, 'stone', 0, True)
    lathe([(0, -.24), (.13, -.21), (.19, -.05), (.20, .08), (.15, .21), (0, .26)], 'stone', (0, .03, z + 2.80), n=32); lathe([(.21, -.2), (.26, -.1), (.265, .1), (.2, .26), (0, .34)], 'stone', (0, -.04, z + 2.78), n=32); lathe([(.30, .0), (.31, .05), (.27, .06), (.27, 0)], 'gold', (0, -.03, z + 2.98), n=36)
    for s in (-1, 1): pipe(bend([(s * .46, 0, z + 2.12), (s * .56, .10, z + 1.62), (s * .20, .50, z + 1.62)], .14), .105, 'stone', 12)
    lathe([(0, 0), (.12, .0), (.30, .13), (.34, .21), (.31, .21), (.26, .14), (0, .06)], 'stone', (0, .56, z + 1.60), n=36)
@model
def fountain():
    part('body'); prism([(3.1 * cos(k * pi / 4 + pi / 8), 3.1 * sin(k * pi / 4 + pi / 8)) for k in range(8)], .3, 'stone', bevel=.05)
    lathe([(2.35, .3), (2.55, .34), (2.55, .82), (2.65, .88), (2.65, .98), (2.3, .98), (2.3, .42), (0, .42)], 'stone', n=64); star(.4, 1.55, .32, .24, 'stone', (0, 0, 0)); lathe([(.24, 1.5), (.5, 1.62), (1.05, 1.82), (1.12, 1.92), (1.02, 1.92), (.5, 1.76), (0, 1.74)], 'stone', n=56); lathe([(.14, 1.74), (.11, 2.1), (.30, 2.24), (.36, 2.32), (.28, 2.31), (0, 2.24)], 'stone', n=40); lathe([(0, 2.24), (.09, 2.3), (.12, 2.42), (.05, 2.56), (0, 2.66)], 'gold', n=24)
    for k in range(8): a = k * pi / 4; box((2.6 * cos(a), 2.6 * sin(a), .62), (.18, .5, .5), 'stone', .03, (0, 0, a))
@model
def basalt():
    part('body'); r = random.Random(8); s = .36
    for q in range(-4, 5):
        for k in range(-4, 5):
            x, y = s * 1.732 * (q + k / 2), s * 1.5 * k; d = math.hypot(x, y)
            if d > 1.95: continue
            h = max(.25, 2.5 * (1 - (d / 2.1) ** 1.4) + r.uniform(-.35, .35)); prism([(x + s * .985 * cos(pi / 6 + j * pi / 3), y + s * .985 * sin(pi / 6 + j * pi / 3)) for j in range(6)], h + .5, 'basalt', (0, 0, -.5), bevel=.022)
@model
def find_crystal(): part('body'); cluster((0, 0, 0), .42, 9, 3)
@model
def find_crate():
    part('body'); box((0, 0, .24), (.86, .56, .46), 'green', .03)
    for x in (-.36, .36): box((x, 0, .24), (.07, .6, .5), 'dark', .012)
    box((0, 0, .36), (.9, .6, .03), 'steel', .005); box((0, .3, .34), (.16, .05, .13), 'steel', .01); box((0, -.3, .24), (.4, .02, .2), 'paint', .003)
@model
def find_relic():
    part('body'); lathe([(.05, 0), (.2, .02), (.22, .06), (.1, .1), (.07, .2), (.16, .34), (.21, .5), (.16, .66), (.06, .74), (.09, .8), (0, .84)], 'gold', n=28); lathe([(.215, .46), (.235, .5), (.215, .54)], 'relicglow', n=28)
@model
def ruin_arch():
    """A gate of the old road: pillars of worn drums of stone with a plinth and a carved band, an arch that has lost a stone."""
    part('body'); random.seed(8); U = random.uniform
    for s in (-1, 1):
        box((s * 2.4, 0, -1.2), (1.95, 1.9, 1.3), 'stone', .09); box((s * 2.4, 0, -.48), (1.74, 1.68, .22), 'stone', .05)
        z = -.36; k = 0
        while z < 2.95:
            e = U(.40, .58); m = k % 2; w = 1.48 - .03 * k
            for q in (-1, 1):
                if m: box((s * 2.4 + q * w / 4 * 1.0, U(-.02, .02), z + e / 2), (w / 2 - .02, w * .96, e - .02), 'stone', .05, (0, 0, U(-.02, .02)))
                else: box((s * 2.4 + U(-.02, .02), q * w / 4, z + e / 2), (w, w * .48 - .02, e - .02), 'stone', .05, (0, 0, U(-.02, .02)))
            z += e; k += 1
        box((s * 2.4, 0, z + .09), (1.72, 1.66, .20), 'stone', .04); box((s * 2.4, 0, z + .27), (1.56, 1.50, .18), 'stone', .03)
        for q in range(5): box((s * 2.4 - .56 + q * .28, .78, z + .27), (.15, .05, .10), 'tomb', .01); box((s * 2.4 - .56 + q * .28, -.78, z + .27), (.15, .05, .10), 'tomb', .01)
        box((s * 2.4 - s * .0, .0, z - .55), (1.53, 1.47, .10), 'tomb', .02); top = z + .36
    for k in range(11):
        a = pi * (k + .5) / 11
        if k == 7: continue
        e = .10 if k == 5 else 0; box(((2.36 + e) * cos(a), U(-.03, .03), top + .02 + (1.95 + e) * sin(a)), (.68 if k != 5 else .78, 1.26 + e, .98 + e * 2), 'stone', .05, (0, pi / 2 - a, U(-.03, .03)))
        if k not in (6, 8): box((3.02 * cos(a), 0, top + .06 + 2.58 * sin(a)), (.82, 1.06, .30), 'stone', .04, (U(-.04, .04), pi / 2 - a, 0))
    box((.02, .66, top + 1.98), (.34, .10, .50), 'tomb', .03); lathe([(0, 0), (.11, 0), (.13, .02), (0, .05)], 'gold', (.02, .71, top + 2.02), (-pi / 2, 0, 0), 20)
    for x, y, z, q in ((1.3, 1.7, -.45, .9), (.4, 2.4, -.6, .7), (-1.5, 1.5, -.55, .8), (-.5, -1.9, -.5, .95), (1.9, -1.8, -.6, .6), (.1, 1.1, -.72, .5)): box((x, y, z), (q * 1.1, q * .85, q * .75), 'stone', .07, (U(-.6, .6), U(-.6, .6), U(0, 3)))
    for k in range(22): a, q = U(0, 6.28), U(1.2, 3.6); e = U(.08, .24); box((q * cos(a) * 1.1, q * sin(a) * .8, -.78), (e * 1.3, e, e * .8), 'stone', .03, (U(0, 3), U(0, 3), U(0, 3)))
@model
def ruin_hull():
    part('body'); R = 3.4
    for i in range(7):  # ribs of an old freighter
        y = -6 + i * 2; r = R * (1 - .03 * (i - 3) ** 2); e = pi * (1.02 - (i % 3) * .12)
        pipe([(r * cos(a), y, r * sin(a) * .85 - .4) for a in [e * k / 16 for k in range(17)]], .13, 'rust')
    for a in (.35, .9, 1.5, 2.1, 2.7): pipe([(R * (1 - .03 * (i / 2 - 3) ** 2) * cos(a), -6 + i, R * (1 - .03 * (i / 2 - 3) ** 2) * sin(a) * .85 - .4) for i in range(int(13 - (a * 3 % 3)))], .07, 'rust')
    random.seed(4)
    for i in range(6):
        for j in range(8):
            if random.random() < .42: continue
            a0, a1 = pi * j / 8 + .03, pi * (j + 1) / 8 - .03; y0, y1 = -6 + i * 2 + .05, -4 + i * 2 - .05; r0, r1 = [R * (1 - .03 * (q - 3) ** 2) + .1 for q in (i, i + 1)]; v = []
            for rr in (0, .05):
                for k in range(5): a = a0 + (a1 - a0) * k / 4; v += [((r0 + rr) * cos(a), y0, (r0 + rr) * sin(a) * .85 - .4), ((r1 + rr) * cos(a), y1, (r1 + rr) * sin(a) * .85 - .4)]
            f = [(k * 2, k * 2 + 1, k * 2 + 3, k * 2 + 2) for k in range(4)] + [(10 + k * 2, 10 + k * 2 + 2, 10 + k * 2 + 3, 10 + k * 2 + 1) for k in range(4)] + [(k * 2, k * 2 + 2, 12 + k * 2, 10 + k * 2) for k in range(4)] + [(k * 2 + 1, 11 + k * 2, 13 + k * 2, k * 2 + 3) for k in range(4)] + [(0, 10, 11, 1), (8, 9, 19, 18)]
            hull(v, f, 'white' if random.random() < .5 else 'rust', 0, True)
def capsule(a, b, r, mat, r2=None, n=16):
    a, b = Vector(a), Vector(b); d = b - a; L = d.length; r2 = r2 or r
    lathe([(r * sin(t), -r * cos(t)) for t in [k * pi / 12 for k in range(7)]] + [(r + (r2 - r) * k / 7, L * k / 7) for k in range(1, 7)] + [(r2 * cos(t), L + r2 * sin(t)) for t in [k * pi / 12 for k in range(7)]], mat, a, d.to_track_quat('Z', 'Y').to_euler(), n)
def flesh(bones, mat, voxel=.0032):
    """One smooth skin over a set of bones (a, b, radius a, radius b)"""
    bm = bmesh.new()
    for a, b, ra, rb in bones:
        a, b = Vector(a), Vector(b); n = max(2, int((b - a).length / (min(ra, rb) * .35)) + 1)
        for k in range(n): t = k / (n - 1); q = bmesh.ops.create_icosphere(bm, subdivisions=2, radius=ra + (rb - ra) * t); bmesh.ops.translate(bm, vec=a.lerp(b, t), verts=q['verts'])
    me = bpy.data.meshes.new('f'); bm.to_mesh(me); bm.free(); o = bpy.data.objects.new('f', me); bpy.context.scene.collection.objects.link(o)
    r = o.modifiers.new('r', 'REMESH'); r.mode = 'VOXEL'; r.voxel_size = voxel; r.use_smooth_shade = True; q = o.modifiers.new('s', 'SMOOTH'); q.factor = .5; q.iterations = 5; d = o.modifiers.new('d', 'DECIMATE'); d.ratio = .55; cur['objs'].append((o, mat))
def drape(bones, mat, voxel=.011, fold=.014, scale=.09, ratio=.32, up=.24):
    """Cloth: a skin over bones, with long soft folds that hang down (up = how much shorter the pattern is along z)"""
    flesh(bones, mat, voxel); o = cur['objs'].pop()[0]; o.modifiers['d'].ratio = ratio; me = bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get())); bpy.data.objects.remove(o); from mathutils import noise; q = 1 / scale
    N = [v.normal.copy() for v in me.vertices]
    for v, n in zip(me.vertices, N): c = v.co; k = noise.noise(Vector((c.x * q + 7, c.y * q, c.z * q * up))); k2 = noise.noise(Vector((c.x * q * .7 + 3, c.y * q * .7, c.z * q * .55 + 9))); v.co = c + n * fold * ((1 - 2.2 * abs(k)) * .8 + k2 * .5 - .35)
    bm = bmesh.new(); bm.from_mesh(me); [bmesh.ops.smooth_vert(bm, verts=bm.verts, factor=.4, use_axis_x=True, use_axis_y=True, use_axis_z=True) for _ in range(1)]; return add(bm, mat, 0, True)
def wrap(at, rx, ry, tilt, r, mat, roll=0, n=36, wob=.006):
    """One turn of a rolled cloth round the head or a limb"""
    M4 = Matrix.Translation(at) @ Euler((tilt, roll, 0)).to_matrix().to_4x4(); bm = bmesh.new(); R = []
    for k in range(n):
        a = 2 * pi * k / n; q = r * (1 + .16 * sin(a * 3 + rx * 90 + tilt * 9)); c = Vector((cos(a) * rx, sin(a) * ry, wob * sin(a * 2 + tilt * 7))); u = Vector((cos(a), sin(a), 0))
        J = 14 if r > .018 else 8; pl = .17 if r > .015 else .08   # pleats run along the roll, as in cloth that was twisted
        def rim(t): f = 1 + pl * sin(t * 5 + a * 2.0 + rx * 50) + pl * .5 * sin(t * 8 - a * 3 + tilt * 20); return M4 @ (c + u * (q * .60 * cos(t) * f) + Vector((0, 0, q * sin(t) * (.94 + .06 * f))))
        R.append([bm.verts.new(rim(2 * pi * m / J)) for m in range(J)])
    for k in range(n): A, B = R[k], R[(k + 1) % n]; [bm.faces.new((A[m], A[(m + 1) % J], B[(m + 1) % J], B[m])) for m in range(J)]
    return add(bm, mat, 0, True)
def traveller(pack=True, head=True):
    """The desert traveller: turban and veil, sand goggles, tunic with a sash, baggy trousers, wrapped shins, boots, a rucksack."""
    part('hips', (0, 0, .95)); drape([((-.075, 0, .98), (.075, 0, .98), .112, .112), ((-.082, -.01, .93), (-.092, -.005, .85), .108, .104), ((.082, -.01, .93), (.092, -.005, .85), .108, .104)], 'pants', .010, .016, .08)
    for k, (z, r) in enumerate(((.985, .032), (1.025, .034), (1.062, .030))): wrap((0, 0, z), .160, .112, .05 * (-1) ** k, r * .92, 'wrap', .05 * (k - 1))
    flesh([((.115, .105, 1.02), (.125, .122, 1.0), .030, .024)], 'wrap', .008); lathe([(.168, -.016), (.182, -.014), (.182, .014), (.168, .016)], 'leather', (0, 0, 1.022), n=30) if 0 else None
    box((-.135, .088, .93), (.095, .065, .12), 'leather', .02, (0, 0, .75)); box((-.138, .091, .965), (.102, .073, .05), 'leather', .015, (0, 0, .75)); cyl((-.162, .117, .95), .010, .012, 'gold', (pi / 2, 0, .75), n=12)
    cyl((.170, -.06, .92), .050, .13, 'leather', (0, .06, 0), n=20, bevel=.02); cyl((.167, -.06, 1.0), .02, .04, 'wood', (0, .06, 0), n=12); lathe([(.150, -.020), (.158, -.018), (.158, .018), (.150, .020)], 'leather', (0, 0, .955), n=30); cur['objs'][-1][0].data.transform(Matrix.Diagonal((1, .72, 1, 1))); box((0, .112, .955), (.052, .014, .044), 'gold', .006); hull([(-.165, .02, .94), (-.150, .02, .94), (-.150, .05, .94), (-.165, .05, .94), (-.172, .025, .70), (-.160, .025, .70), (-.160, .04, .68), (-.172, .04, .68)], [(0, 1, 2, 3), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)], 'leather', .004); cyl((-.158, .035, .985), .014, .10, 'wood', n=12)
    part('chest', (0, 0, 1.08)); drape([((-.055, 0, 1.08), (-.062, .005, 1.22), .100, .108), ((.055, 0, 1.08), (.062, .005, 1.22), .100, .108), ((-.062, .005, 1.22), (-.082, .008, 1.34), .108, .108), ((.062, .005, 1.22), (.082, .008, 1.34), .108, .108), ((-.150, -.005, 1.398), (.150, -.005, 1.398), .072, .072), ((-.06, -.01, 1.43), (.06, -.01, 1.43), .070, .070), ((-.09, -.03, 1.36), (.09, -.03, 1.36), .100, .100)], 'cloth', .009, .019, .075)
    for s in (-1, 1):   # an open waistcoat with a stitched edge
        drape([((s * .100, .012, 1.10), (s * .105, .016, 1.22), .083, .092), ((s * .105, .016, 1.22), (s * .118, .012, 1.35), .092, .084), ((s * .118, .012, 1.35), (s * .125, -.01, 1.405), .084, .070), ((s * .070, -.040, 1.12), (s * .080, -.045, 1.34), .088, .092)], 'hide', .0085, .007, .10, .40); pipe([(s * .052, .102, 1.055), (s * .050, .112, 1.14), (s * .054, .116, 1.24), (s * .070, .104, 1.35), (s * .085, .078, 1.41)], .0050, 'canvas', 6)
        box((s * .118, .098, 1.145), (.066, .018, .062), 'leather', .007, (0, 0, -s * .52)); box((s * .119, .103, 1.168), (.070, .018, .022), 'leather', .005, (0, 0, -s * .52)); cyl((s * .124, .114, 1.160), .0055, .005, 'gold', (pi / 2, 0, -s * .52), n=12, bevel=.001)
    [box((-.118 + .036 * k, .109 + .010 * min(k, 2) - .004 * max(0, k - 3), 1.353 - .052 * k), (.030, .026, .044), 'leather', .007, (0, -.72, .25 - .10 * k)) for k in range(4)]; pipe([(-.150, .055, 1.42), (-.105, .104, 1.34), (-.03, .124, 1.22), (.05, .118, 1.10), (.120, .080, 1.03)], .016, 'leather', 8); box((-.03, .136, 1.225), (.040, .012, .036), 'gold', .004)
    # shoulder cloth and scarf
    [wrap((0, -.005 + .012 * k, 1.445 + .034 * k), .138 - .020 * k, .118 - .012 * k, .16 - .12 * k, .036, 'wrap', .07 * (-1) ** k, 40, .010) for k in range(3)]; flesh([((.03, .115, 1.44), (.05, .135, 1.40), .032, .026)], 'wrap', .008)
    _n = len(cur['objs'])
    if pack:
        # rucksack with a rolled blanket
        drape([((-.10, -.25, 1.14), (.10, -.25, 1.14), .095, .095), ((-.10, -.25, 1.34), (.10, -.25, 1.34), .088, .088), ((0, -.26, 1.12), (0, -.26, 1.36), .11, .10)], 'hide', .011, .008, .10); drape([((-.10, -.265, 1.40), (.10, -.265, 1.40), .062, .062), ((-.10, -.33, 1.36), (.10, -.33, 1.36), .035, .035)], 'leather', .010, .004, .08)
        for s in (-1, 1): box((s * .07, -.362, 1.27), (.026, .012, .24), 'leather', .004); box((s * .07, -.370, 1.20), (.036, .012, .03), 'gold', .004); drape([((s * .21, -.24, 1.13), (s * .21, -.24, 1.25), .052, .048)], 'leather', .009, .004, .05); pipe(bend([(s * .13, -.17, 1.18), (s * .165, -.05, 1.15), (s * .165, .13, 1.28), (s * .13, .08, 1.45), (s * .11, -.17, 1.44)], .06), .017, 'leather', 8)
        cyl((0, -.275, 1.52), .072, .50, 'stripe', (0, pi / 2, 0), n=24, bevel=.02); [cyl((x, -.275, 1.52), .076, .025, 'leather', (0, pi / 2, 0), n=24, bevel=.004) for x in (-.13, .13)]; [lathe([(.058, 0), (.05, .004), (.045, 0), (.034, .004), (.03, 0), (.016, .004), (0, 0)], 'canvas', (s * .251, -.275, 1.52), (0, s * pi / 2, 0), 20) for s in (-1, 1)]
        [o.data.transform(Matrix.Translation((0, .055, 0))) for o, _ in cur['objs'][_n:]]
    if head:
        # head: a little skin round the goggles, the rest is cloth
        part('head', (0, 0, 1.52)); flesh([((0, .0, 1.56), (0, .0, 1.70), .085, .118), ((0, .02, 1.66), (0, .05, 1.70), .10, .095), ((0, .135, 1.668), (0, .150, 1.650), .016, .020)], 'face', .008)
        drape([((-.04, .045, 1.60), (.04, .045, 1.60), .094, .094), ((0, .085, 1.63), (0, .10, 1.60), .062, .058), ((0, -.02, 1.55), (0, -.02, 1.66), .105, .120)], 'wrap', .009, .006, .06, .32, 1.6); [wrap((0, .012 - .004 * k, 1.628 - .034 * k), .130 - .004 * k, .150 - .010 * k, -.20 + .13 * k, .034, 'wrap', .06 * (-1) ** k, 40, .006) for k in range(3)]
        for k, (z, rx, ry, t, r, ro) in enumerate(((1.755, .128, .142, .16, .040, .06), (1.785, .128, .140, -.10, .042, -.12), (1.812, .118, .130, .20, .040, .14), (1.838, .098, .108, -.14, .038, -.05))): wrap((0, -.012, z), rx, ry, t, r, 'wrap', ro)
        drape([((0, -.01, 1.79), (0, -.015, 1.832), .115, .080)], 'wrap', .010, .010, .06); drape([((.06, -.13, 1.74), (.085, -.17, 1.60), .034, .042), ((.085, -.17, 1.60), (.09, -.175, 1.50), .042, .036)], 'wrap', .008, .012, .05)
        for s in (-1, 1): at = (s * .050, .148, 1.690); ro = (-pi / 2 + .05, 0, -s * .30); lathe([(.052, -.030), (.054, .0), (.051, .010), (.041, .013), (.040, .006)], 'gold', at, ro, 28); lathe([(.041, .005), (.028, .012), (0, .015)], 'glassdark', at, ro, 24); lathe([(.050, -.032), (.058, -.026), (.056, -.010), (.050, -.006)], 'leather', at, ro, 28)
        box((0, .160, 1.695), (.022, .014, .014), 'gold', .004); wrap((0, 0, 1.70), .137, .140, .0, .021, 'leather', 0, 40, 0)
    for s, n in ((-1, 'L'), (1, 'R')):
        part('arm' + n, (s * .26, 0, 1.44)); drape([((s * .212, -.004, 1.405), (s * .255, 0, 1.345), .070, .064), ((s * .255, 0, 1.345), (s * .30, 0, 1.18), .062, .053)], 'cloth', .008, .017, .06); lathe([(.068, -.012), (.076, 0), (.068, .012)], 'wrap', (s * .287, 0, 1.24), (0, s * .2, 0), 24); flesh([((s * .296, -.046, 1.205), (s * .300, -.046, 1.165), .026, .024)], 'hide', .006)
        part('fore' + n, (s * .3, 0, 1.16)); [lathe([(.0455, 0), (.0490, .002), (.0490, .010), (.0455, .012)], 'leather', (s * .3, .010, z), (0, 0, 0), 24) for z in (.935, 1.045)]; drape([((s * .3, 0, 1.17), (s * .3, .005, 1.08), .055, .048)], 'cloth', .008, .013, .05); [wrap((s * .3, .008 + .002 * k, 1.062 - .0150 * k), .046 - .0012 * k, .046 - .0012 * k, .24 * (-1) ** (k // 2) + .05 * (k % 2), .0152, 'canvas', .08 * (-1) ** k, 16, .002) for k in range(10)]; lathe([(.036, 0), (.050, .004), (.052, .03), (.044, .036)], 'leather', (s * .3, .025, .905), n=20)
# an open hand at rest: palm, four fingers a little bent, the thumb in front
        flesh([((s * .3, .022, .925), (s * .3, .028, .885), .030, .033), ((s * .300, .012, .872), (s * .300, .008, .838), .025, .021), ((s * .298, .046, .872), (s * .298, .046, .838), .024, .021), ((s * .292, .058, .885), (s * .280, .088, .850), .016, .0135), ((s * .280, .088, .850), (s * .276, .098, .822), .0125, .0105)] + [q for k, (y, l) in enumerate(((.060, .92), (.038, 1.0), (.016, .95), (-.004, .78))) for q in (((s * .299, y, .838), (s * .297, y + .004, .838 - .034 * l), .0128, .0120), ((s * .297, y + .004, .838 - .034 * l), (s * .288, y + .007, .838 - .062 * l), .0118, .0110), ((s * .288, y + .007, .838 - .062 * l), (s * .275, y + .008, .838 - .080 * l), .0108, .0092))], 'glove', .0045)
        part('leg' + n, (s * .11, 0, .92)); drape([((s * .100, 0, .88), (s * .112, .006, .70), .100, .090), ((s * .112, .006, .70), (s * .12, .008, .52), .090, .070)], 'pants', .009, .024, .07); box((s * .182, .0, .74), (.050, .110, .130), 'leather', .02, (0, -s * .06, 0)); box((s * .186, .0, .785), (.054, .116, .040), 'leather', .012, (0, -s * .06, 0))
        part('shin' + n, (s * .12, 0, .5)); drape([((s * .12, .005, .52), (s * .12, -.006, .42), .072, .078), ((s * .12, -.006, .42), (s * .12, 0, .36), .078, .060)], 'pants', .008, .022, .06); flesh([((s * .12, .062, .545), (s * .12, .062, .465), .040, .036)], 'leather', .008); [wrap((s * .12, -.004, .350 - .0165 * k), .064 - .0010 * k, .066 - .0010 * k, .24 * (-1) ** (k // 2) + .05 * (k % 2), .0155, 'canvas', .07 * (-1) ** k, 16, .002) for k in range(10)]
        lathe([(.058, 0), (.074, .006), (.078, .05), (.070, .062)], 'leather', (s * .12, -.002, .155), n=24)
        part('foot' + n, (s * .12, 0, .12)); flesh([((s * .12, -.012, .165), (s * .12, -.012, .085), .062, .062), ((s * .12, -.01, .075), (s * .12, .13, .062), .060, .052), ((s * .12, .13, .062), (s * .12, .165, .060), .052, .044)], 'leather', .010); prism([(-.034, -.080), (.034, -.080), (.045, -.05), (.043, .02), (.050, .10), (.046, .150), (.030, .186), (0, .198), (-.030, .186), (-.046, .150), (-.050, .10), (-.043, .02), (-.045, -.05)], .026, 'rubber', (s * .12, 0, .0), (0, 0, 0), .006); [wrap((s * .12, -.004 + .035 * k, .125 - .016 * k), .066 - .004 * k, .060, .5 + .1 * k, .007, 'dark', 0, 18, 0) for k in range(2)]
@model
def suit(): traveller()
def straps_off():
    """Townspeople carry no bags, knives or bottles."""
    drop = ('leather', 'gold', 'wood', 'glove', 'hide'); 
    for p in parts:
        if p['name'].startswith(('hips', 'chest', 'leg')): p['objs'] = [(o, m) for o, m in p['objs'] if m not in drop]
@model
def folk():
    """Somebody from the city: the same bones, a plain shirt with a wide belt, bare hands. The robe below hangs as moving cloth, the head is a model of its own."""
    traveller(False, False); straps_off(); [p.__setitem__('objs', [(o, 'face' if m == 'glove' else 'cloth' if m == 'canvas' and p['name'].startswith('fore') else m) for o, m in p['objs']]) for p in parts]
    part('head', (0, 0, 1.52))
def head_base(chin=1.0, nose=1.0, brow=1.0, skin='face'):
    """Skull, jaw, nose, ears, lips. Nose to +y, eyes at z 1.695."""
    part('head', (0, 0, 1.52)); flesh([((0, -.012, 1.50), (0, -.006, 1.60), .050, .050), ((0, -.030, 1.705), (0, .002, 1.745), .092, .088), ((0, .020, 1.735), (0, .026, 1.690), .078, .072), ((0, .030, 1.680), (0, .036, 1.635), .066, .058), ((-.020, .062, 1.600), (.020, .062, 1.600), .030 * chin, .030 * chin), ((-.056, .010, 1.660), (-.022, .058, 1.605), .026 * chin, .027 * chin), ((.056, .010, 1.660), (.022, .058, 1.605), .026 * chin, .027 * chin), ((-.050, .066, 1.664), (-.030, .078, 1.648), .020, .018), ((.050, .066, 1.664), (.030, .078, 1.648), .020, .018), ((-.046, .082, 1.720), (.046, .082, 1.720), .014 * brow, .014 * brow), ((0, .080, 1.630), (0, .078, 1.612), .024, .022), ((0, .094, 1.712), (0, .110 + .006 * nose, 1.664), .009, .0135 * nose), ((-.012, .102, 1.657), (.012, .102, 1.657), .0095 * nose, .0095 * nose)], skin, .0040); [flesh([((s * .0068, .1120, 1.6525), (s * .0078, .1075, 1.6535), .0030, .0026)], 'hole', .0014) for s in (-1, 1)]
    flesh([((0, .1005, 1.6265), (s * .020, .0935, 1.6245), .0052, .0026) for s in (-1, 1)] + [((0, .1000, 1.6185), (s * .017, .0940, 1.6205), .0064, .0030) for s in (-1, 1)], 'lips', .0022)
    for s in (-1, 1): flesh([((s * .088, -.012, 1.708), (s * .092, -.018, 1.668), .015, .010)], skin, .005); lathe([(0, -.0165), (.0118, -.0118), (.0165, 0), (.0118, .0118), (0, .0165)], 'eyew', (s * .0335, .0800, 1.693), n=20); lathe([(.0088, 0), (.0078, .0014), (0, .0022)], 'eyei', (s * .0335, .0944, 1.693), (-pi / 2, 0, 0), 18); lathe([(.0044, 0), (.003, .0008), (0, .001)], 'hole', (s * .0335, .0962, 1.693), (-pi / 2, 0, 0), 12)
def lids(skin='face'):
    flesh([((s * (.0335 - .0135), .0925, 1.6875), (s * .0335, .0975, 1.6800), .0026, .0034) for s in (-1, 1)] + [((s * .0335, .0975, 1.6800), (s * (.0335 + .0140), .0890, 1.6870), .0034, .0024) for s in (-1, 1)], skin, .0018); part('lids', (0, .0800, 1.693)); [lathe([(0, .0186), (.0132, .0132), (.0184, .004), (.0186, 0)], skin, (s * .0335, .0800, 1.693), (.10, 0, 0), 20) for s in (-1, 1)]
def brows(mat, w=.0065): [flesh([((s * .015, .0965, 1.721), (s * .036, .0930, 1.727), w * .8, w * .8), ((s * .036, .0930, 1.727), (s * .057, .0780, 1.719), w * .8, w * .35)], mat, .0045) for s in (-1, 1)]
@model
def face1():
    """An old man: white beard, a turban without a veil."""
    head_base(1.05, 1.25, 1.15); brows('beard', .009); flesh([((-.060, 0.052, 1.625), (-.036, 0.080, 1.575), .024, .032), ((.060, 0.052, 1.625), (.036, 0.080, 1.575), .024, .032), ((-.030, 0.070, 1.572), (.030, 0.070, 1.572), .036, .036), ((0, 0.078, 1.560), (0, 0.082, 1.470), .044, .012), ((-.080, 0.015, 1.685), (-.066, 0.045, 1.625), .014, .022), ((.080, 0.015, 1.685), (.066, 0.045, 1.625), .014, .022)], 'beard', .0075); [flesh([((s * .004, 0.106, 1.634), (s * .038, 0.090, 1.622), .0105, .006)], 'beard', .005) for s in (-1, 1)]; lids()
    [wrap((0, -.018, z), rx, ry, t, r, 'wrap', ro) for z, rx, ry, t, r, ro in ((1.762, .108, .118, .20, .030, .05), (1.788, .106, .116, -.08, .032, -.10), (1.812, .094, .104, .18, .030, .12))]; drape([((0, -.016, 1.79), (0, -.020, 1.822), .090, .064)], 'wrap', .010, .008, .06); drape([((.05, -.105, 1.745), (.06, -.13, 1.60), .026, .034)], 'wrap', .008, .010, .05)
@model
def face2():
    """A woman with a scarf round her head and shoulders."""
    head_base(.82, .82, .7); brows('hair', .0042); lids(); [tube((s * .019, .0955, 1.7065), (s * .054, .0850, 1.7050), .0016, 'hair', 6) for s in (-1, 1)]
    drape([((0, -.030, 1.715), (0, -.018, 1.765), .112, .098), ((-.074, -.018, 1.735), (-.080, .004, 1.640), .030, .034), ((.074, -.018, 1.735), (.080, .004, 1.640), .030, .034), ((-.080, .012, 1.640), (-.040, .055, 1.560), .036, .034), ((.080, .012, 1.640), (.040, .055, 1.560), .036, .034), ((-.045, .050, 1.555), (.045, .050, 1.555), .036, .036), ((0, -.055, 1.70), (0, -.075, 1.52), .092, .100), ((-.10, -.01, 1.475), (.10, -.01, 1.475), .062, .062)], 'wrap', .010, .008, .07, .35, .5); drape([((-.055, .035, 1.752), (.055, .035, 1.752), .040, .040)], 'wrap', .009, .004, .06)
@model
def face3():
    """A young man with a checked cloth and a black cord."""
    head_base(1.0, 1.0, 1.0); brows('hair', .0062); lids(); flesh([((-.034, 0.080, 1.592), (.034, 0.080, 1.592), .0375, .0375), ((-.066, 0.040, 1.640), (-.040, 0.072, 1.600), .020, .030), ((.066, 0.040, 1.640), (.040, 0.072, 1.600), .020, .030)], 'stubble', .0075)
    drape([((0, -.030, 1.745), (0, -.015, 1.775), .112, .102), ((-.088, -.012, 1.750), (-.104, -.010, 1.560), .036, .044), ((.088, -.012, 1.750), (.104, -.010, 1.560), .036, .044), ((0, -.065, 1.74), (0, -.085, 1.50), .092, .100)], 'keffiyeh', .010, .010, .06, .35, .4); [wrap((0, -.020, 1.775 + .017 * k), .114 - .002 * k, .118 - .002 * k, -.12, .010, 'dark', 0, 40, .001) for k in range(2)]
@model
def face4():
    """A bald man with a big moustache and a round cap."""
    head_base(1.15, 1.35, 1.25); brows('hair', .0085); lids(); [flesh([((s * .003, 0.109, 1.634), (s * .032, 0.094, 1.626), .0125, .011), ((s * .032, 0.094, 1.626), (s * .058, 0.070, 1.640), .011, .004)], 'hair', .005) for s in (-1, 1)]
    lathe([(.097, 0), (.099, .012), (.093, .052), (.080, .070), (0, .078)], 'wrap', (0, -.020, 1.752), (.10, 0, 0), 36); lathe([(.1005, .006), (.103, .010), (.1015, .022), (.0995, .024)], 'gold', (0, -.020, 1.752), (.10, 0, 0), 36)
@model
def face5():
    """A grandmother: white hair at the brow, a loose scarf, deep lines."""
    head_base(.95, 1.15, .85); brows('beard', .0052); lids(); drape([((-.046, .046, 1.768), (.046, .046, 1.768), .030, .030), ((-.046, .046, 1.768), (-.076, .020, 1.725), .030, .016), ((.046, .046, 1.768), (.076, .020, 1.725), .030, .016)], 'beard', .005, .006, .03)
    for s in (-1, 1): flesh([((s * .020, .0990, 1.655), (s * .037, .0850, 1.628), .0048, .0036), ((s * .040, .0905, 1.672), (s * .052, .0810, 1.666), .0040, .0026)], 'face', .0022)
    drape([((0, -.034, 1.725), (0, -.022, 1.772), .112, .098), ((-.084, -.014, 1.730), (-.082, .002, 1.620), .034, .034), ((.084, -.014, 1.730), (.082, .002, 1.620), .034, .034), ((-.078, .006, 1.610), (-.030, .050, 1.548), .034, .030), ((.078, .006, 1.610), (.030, .050, 1.548), .034, .030), ((0, -.055, 1.70), (0, -.050, 1.56), .094, .086)], 'wrap', .010, .012, .06, .35, .4); [lathe([(.010, -.002), (.0125, 0), (.010, .002), (.0075, 0), (.010, -.002)], 'gold', (s * .096, .004, 1.650), (0, pi / 2, 0), 16) for s in (-1, 1)]
@model
def face6():
    """A boyish man with curly hair and a short beard, no cloth on his head."""
    head_base(.95, 1.05, .95); brows('hair', .0070); lids(); r = random.Random(6); flesh([((-.030, 0.080, 1.590), (.030, 0.080, 1.590), .0375, .0375), ((-.066, 0.036, 1.645), (-.040, 0.070, 1.600), .018, .030), ((.066, 0.036, 1.645), (.040, 0.070, 1.600), .018, .030)], 'stubble', .006); [flesh([((s * .003, 0.107, 1.634), (s * .030, 0.094, 1.626), .0070, .0050)], 'hair', .004) for s in (-1, 1)]
    B = [((0, -.034, 1.715), (0, -.020, 1.765), .098, .088)]
    for k in range(150):
        a, e = r.uniform(0, 6.283), r.uniform(-.25, 1.5); c = Vector((cos(a) * cos(e) * .094, -.026 + sin(a) * cos(e) * .104, 1.738 + sin(e) * .104))
        if c.y > .030 and c.z < 1.775 or c.z < 1.64: continue
        q = Vector((r.uniform(-1, 1), r.uniform(-1, 1), r.uniform(-1, 1))) * .012; B.append((tuple(c), tuple(c + q), r.uniform(.012, .019), r.uniform(.009, .014)))
    flesh(B, 'hair', .0052)
@model
def broom(): part('body'); tube((0, 0, .22), (0, 0, 1.42), .013, 'wood', 10); lathe([(.030, 0), (.034, .03), (.018, .09)], 'leather', (0, 0, .20), n=16); hull([(-.035, -.028, .22), (.035, -.028, .22), (.035, .028, .22), (-.035, .028, .22), (-.150, -.045, 0), (.150, -.045, 0), (.150, .045, 0), (-.150, .045, 0)], [(0, 1, 2, 3), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)], 'straw', .008); [tube((x * .22, y, .20), (x, y * 1.5, .004), .004, 'straw', 5) for x in [-.14 + k * .04 for k in range(8)] for y in (-.030, .030)]
@model
def jar(): part('body'); lathe([(0, 0), (.065, 0), (.115, .09), (.130, .18), (.105, .28), (.055, .34), (.050, .38), (.070, .40), (.060, .405), (.040, .37), (0, .33)], 'tomb', n=30); [pipe(bend([(s * .050, 0, .37), (s * .115, 0, .36), (s * .112, 0, .26)], .04), .011, 'tomb', 8) for s in (-1, 1)]; lathe([(.128, .160), (.1325, .170), (.1325, .195), (.128, .205)], 'red', n=30)
@model
def bowl(): part('body'); lathe([(0, 0), (.045, 0), (.080, .025), (.105, .070), (.112, .074), (.100, .068), (.074, .028), (.040, .008), (0, .006)], 'copper', n=32)
@model
def hammer(): part('body'); tube((0, 0, -.12), (0, 0, .22), .013, 'wood', 10); box((0, .015, .235), (.045, .13, .045), 'steel', .008)
def hand(M4, r, pose, arm, side=1):
    """A gloved hand closed round a handle of radius r that runs along the local y. pose 'along': trowel grip, thumb on top pointing ahead; 'across': pistol grip. arm: where the forearm goes, in tool space"""
    R = r + .0125; F = []; part('hand' + ('R' if side > 0 else 'L')); T = lambda p: tuple(M4 @ Vector((p[0] * side, p[1], p[2]))); on = lambda a, d, y: (d * cos(math.radians(a)), y, d * sin(math.radians(a)))
    al = pose == 'along'; ys = (.036, .0125, -.0115, -.034); rad = (.0118, .0124, .0118, .0106); ang = ((24, -42, -118, -196) if al else (52, -14, -92, -170)); B = []; wr = (.034, -.092, .034) if al else (.026, -.010, .100)
    for k, (y, q) in enumerate(zip(ys, rad)):
        m = on(ang[0] - (k * 5 if al else 0), R + .017, y - (.004 if al else 0)); p = on(ang[1], R + .009, y + (.007 if al else 0)); d = on(ang[2], R + .002, y + (.007 if al else .001)); t = on(ang[3], R + .0005, y + (.004 if al else .001))
        F.append((m, p, d, t, q)); B += [(m, p, q * 1.12, q * 1.02), (p, d, q * 1.02, q * .96), (d, t, q * .96, q * .86), (tuple(Vector(wr).lerp(Vector(m), .12)), m, .0205, q * 1.28)]
    if al: B += [((.022, -.066, .034), (.004, -.022, R + .013), .0185, .0165), ((.004, -.022, R + .013), (-.003, .012, R + .006), .0145, .0125), ((-.003, .012, R + .006), (-.004, .040, R + .0015), .0125, .0108), (wr, (.034, -.03, .012), .022, .018)]
    else: B += [((.012, .006, .076), (-.018, .026, .044), .0195, .0160), ((-.018, .026, .044), (-R - .008, .034, .012), .0145, .0125), ((-R - .008, .034, .012), (-R - .001, .034, -.018), .0125, .0106), (wr, (.024, -.02, .048), .022, .019)]
    G, K = [], []   # the glove ends after the second joint: bare fingertips feel the handle
    for k in range(4):
        m, p, d, t, q = B_ = F[k]; c = tuple(Vector(p).lerp(Vector(d), .62)); G += [(m, p, q * 1.14, q * 1.06), (p, c, q * 1.06, q * 1.05), (tuple(Vector(wr).lerp(Vector(m), .12)), m, .0205, q * 1.28)]; K += [(tuple(Vector(p).lerp(Vector(d), .45)), d, q * .95, q * .92), (d, t, q * .92, q * .80)]
    th = B[-4:]; G += [th[3], th[0], (th[1][0], tuple(Vector(th[1][0]).lerp(Vector(th[1][1]), .55)), th[1][2], th[1][3] * 1.05)]; K += [(tuple(Vector(th[1][0]).lerp(Vector(th[1][1]), .35)), th[1][1], th[1][2] * .90, th[1][3] * .96), (th[2][0], th[2][1], th[2][2] * .96, th[2][3] * .94)]
    flesh([(T(a), T(b), ra, rb) for a, b, ra, rb in G], 'glove', .0027); flesh([(T(a), T(b), ra, rb) for a, b, ra, rb in K], 'face', .0023)
    O = Vector((0, 0, 0))
    def out(p, n): d = Vector((p[0], 0, p[2])); d.normalize(); return Vector(p) + d * n, d
    def turnto(d, along): z = (M4.to_3x3() @ Vector((d[0] * side, d[1], d[2]))).normalized(); x = (M4.to_3x3() @ Vector((along[0] * side, along[1], along[2]))).normalized(); y = z.cross(x).normalized(); x = y.cross(z); return Matrix((x, y, z)).transposed().to_euler()
    for k in range(4):
        m, p, d, t, q = F[k]; e = Vector(t) - Vector(d); g, u = out(tuple(Vector(d).lerp(Vector(t), .72)), q * .80); u2 = (u - e.normalized() * u.dot(e.normalized())).normalized(); flesh([(T(g - e * .14), T(g + e * .24), q * .38, q * .34)], 'nail', .0016)
        g, u = out(m, q * 1.02); flesh([(T(g - Vector((0, 0, 0))), T(out(tuple(Vector(m).lerp(Vector(p), .30)), q * .93)[0]), q * .62, q * .46)], 'leather', .0022)   # a pad on each knuckle
        c = Vector(p).lerp(Vector(d), .60); e2 = (Vector(d) - Vector(p)).normalized(); E2 = (M4.to_3x3() @ Vector((e2[0] * side, e2[1], e2[2]))).to_track_quat('Z', 'Y').to_euler(); lathe([(q * .98, -.0016), (q * 1.14, -.0012), (q * 1.14, .0014), (q * .96, .0018)], 'leather', T(c), E2, 20)   # the hem of the finger
    a, b = Vector(th[2][0]), Vector(th[2][1]); e = (b - a); g = a.lerp(b, .74) + (Vector((0, 0, 1)) if al else Vector((-1, 0, 0))) * th[2][3] * .80; flesh([(T(g - e * .16), T(g + e * .18), th[2][3] * .42, th[2][3] * .38)], 'nail', .0016)
    w = Vector(T(wr)); d = Vector(arm).normalized(); q = d.to_track_quat('Z', 'Y').to_euler()
    flesh([(tuple(w - d * .008), tuple(w + d * .045), .0235, .030)], 'glove', .004); lathe([(.030, 0), (.0365, .002), (.0375, .008), (.0375, .020), (.036, .026), (.031, .028)], 'leather', w + d * .030, q, 32); [lathe([(.0372, z), (.0386, z + .0008), (.0372, z + .0016)], 'canvas', w + d * .030, q, 40) for z in (.0062, .0200)]; X, Y, Z = (Euler(q).to_matrix() @ Vector(v) for v in ((1, 0, 0), (0, 1, 0), (0, 0, 1)))
    lathe([(.0318, .030), (.0328, .060), (.0345, .110), (.0365, .180), (.030, .182)], 'canvas', w, q, 32)
    for k in range(8): e = Matrix((X, Y, Z)).transposed() @ Euler(((.11 if k % 2 else -.09), .05 * (-1) ** (k // 2), 0)).to_matrix(); wrap(tuple(w + d * (.064 + .0145 * k)), .0315 + .0008 * k, .0315 + .0008 * k, 0, .0165, 'canvas', 0, 28, .0012); o = cur['objs'][-1][0]; c = w + d * (.064 + .0145 * k); o.data.transform(Matrix.Translation(c) @ e.to_4x4() @ Matrix.Translation(-c))
    lathe([(.040, 0), (.0425, .003), (.0425, .012), (.040, .015)], 'wrap', w + d * .178, q, 32); a_ = w + d * .185; drape([(tuple(a_), tuple(a_ + d * .08), .040, .054), (tuple(a_ + d * .08), tuple(a_ + d * .27), .054, .064)], 'cloth', .0075, .012, .05, .6)
def heap(at, r, h, ry=None):
    part('load', at); bm = bmesh.new(); bmesh.ops.create_icosphere(bm, subdivisions=3, radius=1); random.seed(5)
    for v in bm.verts: k = 1 + .10 * math.sin(v.co.x * 7 + v.co.y * 5) + .06 * math.sin(v.co.y * 13 - v.co.x * 9); v.co = Vector((v.co.x * r * k, v.co.y * (ry or r) * k, max(v.co.z, -.35) * h * k))
    place(bm, at); add(bm, 'sand', 0, True)
UPM = Matrix(((1, 0, 0, 0), (0, 0, -1, 0), (0, 1, 0, 0), (0, 0, 0, 1)))
@model
def fpalm():
    """The free left hand, closed over a bar that runs across: a rung, a wheel, a door ring."""
    hand(Matrix(((0, 1, 0, 0), (0, 0, -1, 0), (-1, 0, 0, 0), (0, 0, 0, 1))), .016, 'across', (-.20, -.84, -.42), -1)
@model
def fpalmr(): hand(Matrix(((0, -1, 0, 0), (0, 0, -1, 0), (1, 0, 0, 0), (0, 0, 0, 1))), .016, 'across', (.20, -.84, -.42), 1)
@model
def wrench():
    """The right hand with a wrench, for repairs."""
    part('body'); box((0, 0, .06), (.018, .034, .26), 'steel', .006); lathe([(.026, -.010), (.040, -.010), (.040, .010), (.026, .010), (.026, -.010)], 'steel', (0, 0, -.095), (0, pi / 2, 0), 24)
    prism([(-.026, .150), (.026, .150), (.050, .185), (.050, .232), (.028, .246), (.022, .206), (-.022, .206), (-.028, .246), (-.050, .232), (-.050, .185)], .022, 'steel', (-.011, 0, 0), (pi / 2, 0, pi / 2), .004)
    hand(UPM, .0165, 'across', (.24, -.84, -.42))
@model
def swheel():
    """A steering wheel, seen only from the driver's seat. Turns round z."""
    part('body'); lathe([(.165, -.016), (.181, 0), (.165, .016), (.149, 0), (.165, -.016)], 'rubber', (0, 0, 0), (pi / 2, 0, 0), 40); lathe([(0, -.03), (.045, -.03), (.052, 0), (.03, .02), (0, .02)], 'dark', (0, 0, 0), (pi / 2, 0, 0), 24)
    [tube((.03 * cos(a), 0, .03 * sin(a)), (.155 * cos(a), 0, .155 * sin(a)), .012, 'steel', 10) for a in (.15, pi - .15, -pi / 2)]; tube((0, .015, 0), (0, .46, 0), .021, 'dark', 16)
@model
def rank1():
    part('body'); cyl((0, 0, .30), .030, .60, 'steel', n=14, bevel=.004); cyl((0, 0, .01), .10, .05, 'dark', n=20); lathe([(.05, 0), (.105, .03), (.105, .09), (.05, .12)], 'gold', (0, 0, .50), n=24); lathe([(0, .0), (.05, .0), (.066, .05), (.04, .11), (0, .13)], 'glow', (0, 0, .62), n=20)
@model
def rank2(): M['rank1'](); lathe([(.05, 0), (.125, .03), (.125, .09), (.05, .12)], 'gold', (0, 0, .34), n=24); lathe([(.128, .035), (.140, .06), (.128, .085)], 'cleanglow', (0, 0, .34), n=24)
@model
def tool0():  # the tiny spoon
    part('body'); lathe([(0, -.086), (.0062, -.084), (.0068, -.06), (.0052, -.02), (.0042, .03), (.0040, .075), (.0050, .098), (.003, .104)], 'steel', (0, 0, 0), (-pi / 2, 0, 0), 16); bm = bmesh.new(); n = 28; m = 9; g = []; c = .134
    for j in range(m):
        for i in range(n): t = j / (m - 1); a = 2 * pi * i / n; g.append(bm.verts.new((.0275 * t * cos(a) * (1 - .18 * sin(a)), c + .040 * t * sin(a), .003 - .0145 * (1 - t * t))))
    for j in range(m - 1):
        for i in range(n): a, b, e, d = g[j * n + i], g[j * n + (i + 1) % n], g[j * n + n + (i + 1) % n], g[j * n + n + i]; bm.faces.new((a, b, e, d)) if j else bm.faces.new((a, e, d))
    o = add(bm, 'steel', 0, True); o.modifiers.new('s', 'SOLIDIFY').thickness = .0018
    heap((0, .134, .001), .022, .013, .031); hand(Matrix(), .0055, 'along', (.30, -.80, -.42))
@model
def tool1():
    part('body'); lathe([(.0, -.080), (.013, -.077), (.0165, -.05), (.0145, -.01), (.0165, .035), (.0125, .060), (0, .062)], 'wood', (0, 0, 0), (-pi / 2, 0, 0), 24); lathe([(.0125, .055), (.0135, .057), (.0125, .072), (.008, .074)], 'steel', (0, 0, 0), (-pi / 2, 0, 0), 20); pipe(bend([(0, .06, 0), (0, .105, 0), (0, .118, -.028), (0, .165, -.033)], .015), .0058, 'steel')
    v = []; nx, ny = 6, 10
    for th in (0, .003):
        for j in range(ny + 1):
            for i in range(nx + 1): x = i / nx - .5; y = j / ny; w = .105 * (y / .18 if y < .18 else 1) ** .4 * max(0, 1 - max(0, y - .18) / .82) ** .75 + .004; v.append((x * w, .142 + y * .20, -.0385 + th + .8 * (x * w) ** 2 * 4))
    S = (nx + 1) * (ny + 1); f = []
    for j in range(ny):
        for i in range(nx): q = j * (nx + 1) + i; f += [(q, q + 1, q + nx + 2, q + nx + 1), (S + q, S + q + nx + 1, S + q + nx + 2, S + q + 1)]
    ed = [i for i in range(nx + 1)] + [j * (nx + 1) + nx for j in range(1, ny + 1)] + [ny * (nx + 1) + i for i in range(nx - 1, -1, -1)] + [j * (nx + 1) for j in range(ny - 1, 0, -1)]
    f += [(ed[k], S + ed[k], S + ed[(k + 1) % len(ed)], ed[(k + 1) % len(ed)]) for k in range(len(ed))]; hull(v, f, 'steel', 0, True)
    cyl((0, .047, 0), .0024, .036, 'gold', (0, pi / 2, 0), n=10, bevel=.0006); [lathe([(.0166 - .0004 * k, 0), (.0174 - .0004 * k, .0012), (.0166 - .0004 * k, .0024)], 'dark', (0, -.058 + k * .006, 0), (-pi / 2, 0, 0), 24) for k in range(3)]; pipe(bend([(0, -.078, 0), (.004, -.092, .004), (.020, -.104, -.004), (.030, -.118, -.030), (.018, -.116, -.050), (.004, -.096, -.014), (0, -.078, -.002)], .006), .0013, 'rope', 6); box((0, .118, -.0120), (.010, .006, .0030), 'steel', .001); heap((0, .215, -.032), .038, .030, .062); hand(Matrix(), .0145, 'along', (.30, -.80, -.42))
@model
def tool2():  # the spade: right hand at the back, left hand on the shaft
    part('body'); cyl((0, .17, 0), .0155, 1.06, 'wood', (pi / 2, 0, 0), n=20); lathe([(.0165, 0), (.0215, .01), (.0235, .12), (.0265, .17), (.012, .20)], 'steel', (0, .60, 0), (-pi / 2, 0, 0), 24); cyl((0, -.36, 0), .019, .05, 'steel', (pi / 2, 0, 0), n=20); cyl((0, -.39, 0), .014, .13, 'wood', (0, pi / 2, 0), n=18)
    v = []; nx, ny = 10, 14
    for th in (0, .005):
        for j in range(ny + 1):
            for i in range(nx + 1): x = (i / nx - .5); y = j / ny; w = .235 * (1 if y < .45 else max(.16, cos((y - .45) / .55 * pi / 2) ** .6)); v.append((x * w, .72 + y * .36, -.012 + th + 1.35 * (x * w) ** 2 * 1.6 + .060 * y + .05 * (y - .3) ** 2))
    S = (nx + 1) * (ny + 1); f = []
    for j in range(ny):
        for i in range(nx): q = j * (nx + 1) + i; f += [(q, q + 1, q + nx + 2, q + nx + 1), (S + q, S + q + nx + 1, S + q + nx + 2, S + q + 1)]
    ed = [i for i in range(nx + 1)] + [j * (nx + 1) + nx for j in range(1, ny + 1)] + [ny * (nx + 1) + i for i in range(nx - 1, -1, -1)] + [j * (nx + 1) for j in range(ny - 1, 0, -1)]
    f += [(ed[k], S + ed[k], S + ed[(k + 1) % len(ed)], ed[(k + 1) % len(ed)]) for k in range(len(ed))]; hull(v, f, 'steel', 0, True); [box((s * .082, .717, .004), (.07, .012, .012), 'steel', .004) for s in (-1, 1)]
    [cyl((0, y, .024), .0042, .006, 'steel', n=12, bevel=.0015) for y in (.64, .70)]; twine([(.0170 * cos(a * .9), .15 + .0030 * a + .0, .0170 * sin(a * .9)) for a in [k * .5 for k in range(104)]], .0016, .012, .004) if 0 else None; [lathe([(.0156, 0), (.0178, .0016), (.0178, .0060), (.0156, .0076)], 'hide', (0, .245 + k * .0078, 0), (-pi / 2, .03 * (-1) ** k, 0), 20) for k in range(22)]; [lathe([(.0205, 0), (.0225, .003), (.0205, .006)], 'dark', (0, y, 0), (-pi / 2, 0, 0), 24) for y in (-.350, .598)]; heap((0, .87, .022), .095, .085, .125); hand(Matrix(), .0155, 'along', (.25, -.85, -.40)); hand(Matrix.Translation((0, .33, 0)), .0155, 'along', (-.62, -.55, -.50), -1)
def vac(two):
    part('body')
    for y, h in ((0, .125), (.235, .105)): cyl((0, y, .018 - h / 2), .0165, h, 'rubber', (.10 if y == 0 else -.08, 0, 0), n=18, bevel=.006); [cyl((0, y + (.10 if y == 0 else -.08) * 0, -.012 - k * .02), .0185, .006, 'dark', (.10 if y == 0 else -.08, 0, 0), n=18, bevel=.002) for k in range(4)]
    box((0, .11, .075), (.105, .46, .085), 'paint', .028); box((0, -.10, .085), (.125, .13, .115), 'grey', .035); cyl((.0, .06, .135), .036, .20, 'tubeglass', (pi / 2, 0, 0), n=24); [cyl((0, y, .135), .040, .02, 'dark', (pi / 2, 0, 0), n=24, bevel=.004) for y in (-.045, .165)]
    pipe(bend([(0, .03, .03), (0, .055, .022), (0, .06, -.008), (0, .045, -.022)], .012), .0035, 'dark'); box((0, .03, .012), (.008, .012, .035), 'red', .003, (.3, 0, 0))
    for x in ((-.042, .042) if two else (0,)):
        cyl((x, .43, .07), .033, .22, 'steel', (pi / 2, 0, 0), n=24); lathe([(.033, 0), (.070, .10), (.066, .10), (.029, 0)], 'dark', (x, .52, .07), (-pi / 2, 0, 0), 28); lathe([(.036, 0), (.043, .008), (.043, .016), (.036, .024)], 'glow', (x, .47, .07), (-pi / 2, 0, 0), 24); [lathe([(.0335, 0), (.0365, .004), (.0335, .008)], 'dark', (x, .36 + k * .03, .07), (-pi / 2, 0, 0), 24) for k in range(3)]
    pipe(bend([(.03, -.15, .10), (.04, -.24, .10), (.12, -.38, -.02), (.2, -.6, -.25)], .06), .024, 'rubber'); box((-.054, .02, .085), (.008, .09, .04), 'screen', .003); [box((.054, .0 + k * .035, .085), (.006, .018, .05), 'dark', .002) for k in range(4)]
    bolts([(x * .0535, y, z) for x in (-1, 1) for y in (-.10, .31) for z in (.052, .098)], .0055, 'steel', (0, pi / 2, 0)); [box((0, -.145 + k * .022, .146), (.094, .008, .010), 'dark', .003) for k in range(5)]; box((0, .345, .075), (.112, .018, .094), 'dark', .012); box((0, .11, .121), (.030, .40, .010), 'dark', .004); [cyl((s * .066, -.10, .085), .030, .010, 'dark', (0, pi / 2, 0), n=24, bevel=.003) for s in (-1, 1)]; [cyl((s * .071, -.10, .085), .012, .006, 'steel', (0, pi / 2, 0), n=6, bevel=.002) for s in (-1, 1)]; pipe(bend([(-.040, .20, .118), (-.066, .22, .120), (-.066, .33, .09), (-.030, .36, .075)], .02), .007, 'copper', 8)
    cyl((.0, -.100, .148), .021, .014, 'dark', n=28, bevel=.003); cyl((0, -.100, .1555), .018, .003, 'white', n=28, bevel=.001); box((.004, -.096, .1578), (.0022, .020, .0012), 'red', .0004, (0, 0, -.7)); [box((.0145 * cos(a), -.100 + .0145 * sin(a), .1575), (.0045, .0012, .0008), 'dark', 0, (0, 0, a)) for a in [-.4 + k * .48 for k in range(9)]]   # a pressure gauge
    [box((s * .0535, .225 + k * .020, .084), (.0016, .010, .040), 'dark' if k % 2 else 'sign2', 0, (.5, 0, 0)) for s in (-1, 1) for k in range(4)]; [lathe([(.0250, 0), (.0272, .002), (.0272, .009), (.0250, .011)], 'steel', p_, r_, 24) for p_, r_ in (((.031, -.176, .100), (pi / 2, 0, .1)),)]; box((.046, -.18, .125), (.012, .010, .008), 'steel', .002)
    pipe(bend([(.050, .10, .100), (.064, .12, .104), (.064, .26, .060), (.040, .34, .060)], .02), .0042, 'dark', 8); pipe(bend([(.050, .09, .092), (.068, .11, .094), (.066, .25, .050), (.036, .35, .052)], .02), .0034, 'red', 8)
    part('load', (0, .06, .135)); cyl((0, .06, .135), .031, .17, 'sand', (pi / 2, 0, 0), n=20)
    hand(Matrix.Translation((0, 0, -.042)) @ Matrix.Rotation(-.10, 4, 'X') @ UPM, .0165, 'across', (.32, -.80, -.42)); hand(Matrix.Translation((0, .235, -.040)) @ Matrix.Rotation(.08, 4, 'X') @ UPM, .0165, 'across', (-.60, -.62, -.42), -1)
@model
def tool3(): vac(False)
@model
def tool4(): vac(True)

def wheel(name, at, r, w, mat='rubber'):
    part(name, at); A = (0, pi / 2, 0); x, y, z = at
    lathe([(r * .55, -w / 2), (r * .93, -w / 2), (r, -w * .34), (r, w * .34), (r * .93, w / 2), (r * .55, w / 2), (r * .55, -w / 2)], mat, at, A, 28)
    for k in range(18): a = 2 * pi * k / 18; box((x, y + r * cos(a), z + r * sin(a)), (w * .8, .05, .09), mat, .01, (a, 0, 0))
    s = 1 if x > 0 else -1; lathe([(0, 0), (r * .25, .0), (r * .3, .03), (r * .55, .01), (r * .56, -.05), (0, -.05)], 'steel', (x + s * w * .4, y, z), (0, s * pi / 2, 0), 24); bolts([(x + s * w * .44, y + r * .18 * cos(k * pi / 3), z + r * .18 * sin(k * pi / 3)) for k in range(6)], .015, 'dark', A)
def slab4(pts, mat, th=.02, bevel=.006):
    """A flat plate with four corners, a little thick."""
    a, b, c, d = [Vector(q) for q in pts]; n = (b - a).cross(d - a).normalized() * th; hull([tuple(q) for q in (a, b, c, d, a + n, b + n, c + n, d + n)], [(0, 1, 2, 3), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)], mat, bevel)
def knobbly(name, at, r, w):
    """A desert tyre: round shoulders, lugs in turn left and right, a dished rim with a ring of bolts."""
    part(name, at); A = (0, pi / 2, 0); x, y, z = at; s = 1 if x > 0 else -1
    lathe([(r * .56, -w * .40), (r * .74, -w * .50), (r * .88, -w * .48), (r * .955, -w * .36), (r * .975, 0), (r * .955, w * .36), (r * .88, w * .48), (r * .74, w * .50), (r * .56, w * .40), (r * .50, 0), (r * .56, -w * .40)], 'rubber', at, A, 44)
    for k in range(22):
        a = 2 * pi * k / 22; d = pi / 22
        for e in (-1, 1): q = a + (d if e > 0 else 0); box((x + e * w * .235, y + r * .975 * cos(q), z + r * .975 * sin(q)), (w * .40, .072, .040), 'rubber', .009, (q + pi / 2, 0, 0)); box((x + e * w * .455, y + r * .90 * cos(q), z + r * .90 * sin(q)), (.035, .060, .085), 'rubber', .008, (q + pi / 2, 0, 0))
    o = x + s * w * .5; lathe([(r * .60, -.012), (r * .62, .012), (r * .555, .020), (r * .54, -.02), (r * .50, -.10), (r * .24, -.085), (r * .20, -.03), (0, -.03)], 'steel', (o - s * .03, y, z), (0, s * pi / 2, 0), 40); lathe([(r * .535, .018), (r * .60, .018), (r * .60, .030), (r * .535, .030), (r * .535, .018)], 'paint', (o - s * .03, y, z), (0, s * pi / 2, 0), 40)
    bolts([(o + s * .002, y + r * .568 * cos(k * pi / 8), z + r * .568 * sin(k * pi / 8)) for k in range(16)], .009, 'steel', A); bolts([(o - s * .058, y + r * .145 * cos(k * 2 * pi / 5), z + r * .145 * sin(k * 2 * pi / 5)) for k in range(5)], .014, 'dark', A)
    for k in range(8): a = 2 * pi * (k + .5) / 8; cyl((o - s * .115, y + r * .38 * cos(a), z + r * .38 * sin(a)), .030, .02, 'dark', A, n=14, bevel=0)
    cyl((x - s * w * .36, y, z), .15, .05, 'dark', A, n=28); tube((x - s * w * .55, y, z), (x - s * w * .2, y, z), .06, 'steel', 16)
@model
def buggy():
    """A tube frame with panels on it. Wheels w0-3, mudguards m0-3, arms a0-3, springs s0-3 and the steering wheel move by themselves (Views.Legs)."""
    part('body'); R = .031; T = lambda *p, r=R: pipe(bend(list(p), .12, 6), r, 'paint', 12)
    # floor and frame
    box((0, .02, .50), (1.02, 2.1, .035), 'dark', .012); [box((x, .35, .522), (.30, .55, .012), 'steel', .003) for x in (-.3, .3)]
    for s in (-1, 1):
        T((s * .40, 1.72, .56), (s * .50, 1.10, .50), (s * .56, .5, .50), (s * .56, -1.0, .50), (s * .42, -1.62, .60))                                     # lower rail
        T((s * .36, 1.74, .80), (s * .47, 1.25, .97), (s * .62, .58, 1.0), (s * .64, -.1, .86), (s * .62, -.80, .88), (s * .44, -1.60, .92))                 # upper rail
        T((s * .62, .58, 1.0), (s * .50, .08, 1.93), (s * .50, -.74, 1.93), (s * .46, -1.555, .935), r=.033)                                                     # the cage
        T((s * .56, -.80, .50), (s * .62, -.80, .88), (s * .51, -.72, 1.90)); tube((s * .56, .50, .50), (s * .62, .56, 1.0), R, 'paint', 12); tube((s * .36, 1.72, .80), (s * .40, 1.70, .56), R, 'paint', 12); tube((s * .43, -1.60, .60), (s * .44, -1.59, .92), R, 'paint', 12)
        for y in (1.25, -1.20): tube((s * .50, y, .52), (s * .46, y, 1.05), R, 'paint', 12); cyl((s * .47, y, 1.045), .035, .10, 'steel', (pi / 2, 0, 0), n=16, bevel=.004)
        tube((s * .46, -1.20, 1.04), (s * .545, -1.30, 1.16), R * .9, 'paint', 12)
        # side panels, with a dark strip and bolts
        slab4([(s * .575, .50, .55), (s * .575, -.78, .55), (s * .632, -.78, .85), (s * .632, .50, .93)][::s], 'paint', .014, .004); bolts([(s * (.602), y, .57) for y in (.42, .1, -.25, -.6)], .010, 'steel', (0, pi / 2, 0))
        # seats: shell, cushions, side rolls, head rest, belts
        x = s * .30; box((x, -.28, .60), (.44, .50, .08), 'dark', .03); box((x, -.27, .665), (.36, .48, .09), 'cloth', .04); [box((x + e * .20, -.27, .69), (.07, .46, .12), 'dark', .03) for e in (-1, 1)]
        box((x, -.585, 1.02), (.44, .07, .74), 'dark', .035, (-.2, 0, 0)); box((x, -.535, .99), (.31, .08, .58), 'cloth', .04, (-.2, 0, 0)); [box((x + e * .195, -.50, 1.0), (.07, .13, .56), 'dark', .03, (-.2, 0, 0)) for e in (-1, 1)]; box((x, -.625, 1.42), (.24, .08, .16), 'cloth', .035, (-.2, 0, 0))
        [box((x + e * .085, -.497 - .02 * 1, 1.02), (.045, .012, .56), 'red', .003, (-.2, 0, 0)) for e in (-1, 1)]
        # lamps on the front bar
        lathe([(0, -.10), (.055, -.09), (.095, -.03), (.10, .02), (.088, .025), (.088, .01), (0, .01)], 'dark', (s * .27, 1.80, .87), (-pi / 2, 0, 0), 28); cyl((s * .27, 1.815, .87), .086, .012, 'lamp', (pi / 2, 0, 0), n=28, bevel=0); tube((s * .27, 1.75, .78), (s * .27, 1.77, .84), .016, 'steel', 10)
        T((s * .40, 1.70, .56), (s * .44, 1.92, .60), (s * .30, 1.96, .78), (0, 1.96, .78), r=.028)                                                          # bumper
        T((s * .62, .58, 1.0), (s * .74, .52, 1.12), r=.010); box((s * .77, .50, 1.17), (.13, .035, .09), 'dark', .015, (0, 0, s * .15)); box((s * .77, .481, 1.17), (.11, .004, .072), 'steel', .001, (0, 0, s * .15))                  # mirrors
        pipe(bend([(s * .20, -1.50, .72), (s * .33, -1.72, .70), (s * .36, -1.80, .98), (s * .36, -1.90, 1.10)], .08, 6), .030, 'steel', 14); lathe([(.030, 0), (.044, .02), (.044, .26), (.030, .28)], 'steel', (s * .36, -1.795, .76), n=20)                                 # exhausts
        cyl((s * .47, -1.66, .80), .040, .03, 'red', (pi / 2, 0, 0), n=18)
    for y, z in ((.08, 1.93), (-.74, 1.93)): tube((-.50, y, z), (.50, y, z), .033, 'paint', 12)
    for a, b in (((-.62, .58, 1.0), (.62, .58, 1.0)), ((-.61, -.80, .88), (.61, -.80, .88)), ((-.36, 1.73, .80), (.36, 1.73, .80)), ((-.40, 1.71, .56), (.40, 1.71, .56)), ((-.46, 1.25, 1.0), (.46, 1.25, 1.0)), ((-.46, -1.20, 1.04), (.46, -1.20, 1.04)), ((-.43, -1.60, .60), (.43, -1.60, .60)), ((-.44, -1.59, .92), (.44, -1.59, .92)), ((-.51, -.76, 1.70), (.60, -.80, .95)), ((.51, -.76, 1.70), (-.60, -.80, .95))): tube(a, b, R * .85, 'paint', 12)
    # nose: sloping lid with louvres, sides, grille, plate under it
    hull([(-.34, 1.70, .60), (.34, 1.70, .60), (.53, .64, .55), (-.53, .64, .55), (-.32, 1.68, .83), (.32, 1.68, .83), (.55, .64, 1.02), (-.55, .64, 1.02)], [(0, 1, 2, 3), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)], 'paint', .035)
    sl = -atan2(.19, 1.04); [box((x, 1.02 + k * .075, 1.02 - (1.02 + k * .075 - .64) * .1827 + .006), (.17, .028, .016), 'dark', .004, (sl - .18, 0, 0)) for x in (-.13, .13) for k in range(6)]; [box((x, .78, .999), (.05, .05, .02), 'steel', .005, (sl, 0, 0)) for x in (-.40, .40)]
    box((0, 1.705, .715), (.54, .02, .17), 'dark', .008); [box((0, 1.718, .655 + k * .03), (.52, .012, .010), 'steel', .002) for k in range(5)]; slab4([(-.36, 1.94, .66), (.36, 1.94, .66), (.42, 1.45, .47), (-.42, 1.45, .47)], 'steel', .012, .004)
    # cowl, low screen, instruments, gear and brake levers, pedals
    hull([(-.57, .66, .90), (.57, .66, .90), (.57, .44, .86), (-.57, .44, .86), (-.55, .64, 1.035), (.55, .64, 1.035), (.55, .43, 1.045), (-.55, .43, 1.045)], [(0, 1, 2, 3), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)], 'dark', .03)
    for x, r in ((-.41, .042), (-.30, .058), (-.19, .042)): lathe([(r, 0), (r + .010, .004), (r + .010, .018), (r, .020)], 'steel', (x, .432, .965), (pi / 2, 0, 0), 28); cyl((x, .426, .965), r, .006, 'bone', (pi / 2, 0, 0), n=28, bevel=0); box((x + r * .22, .421, .965 + r * .25), (.005, .003, r * .85), 'red', 0, (0, .7, 0))
    [cyl((.10 + k * .06, .424, .985), .011, .016, 'red' if k == 0 else 'steel', (pi / 2, 0, 0), n=12, bevel=0) for k in range(4)]; box((.28, .428, .925), (.34, .012, .035), 'steel', .004)
    box((0, .10, .60), (.13, .60, .16), 'dark', .03); tube((0, .16, .66), (.01, .22, .90), .011, 'steel', 10); lathe([(0, -.03), (.024, -.018), (.030, .004), (.022, .026), (0, .032)], 'dark', (.012, .222, .915), n=20); tube((.035, -.06, .66), (.035, .10, .80), .013, 'steel', 10); tube((.035, .06, .765), (.035, .13, .826), .018, 'rubber', 12)
    [(tube((x, .52, .78), (x, .46, .62), .009, 'steel', 8), box((x, .452, .61), (.06, .014, .07), 'rubber', .005, (-.4, 0, 0))) for x in (-.40, -.30, -.20)]
    # engine, its shelf, tank, spare can
    box((0, -1.22, .60), (.78, .78, .04), 'dark', .012); motor((0, -1.20, .92), s=.92); box((0, -1.12, .70), (.44, .52, .22), 'dark', .04); lathe([(0, -.30), (.09, -.30), (.105, -.28), (.105, .28), (.09, .30), (0, .30)], 'steel', (0, -.90, .98), (0, pi / 2, 0), 32); [lathe([(.106, -.014), (.111, -.010), (.111, .010), (.106, .014)], 'dark', (x, -.90, .98), (0, pi / 2, 0), 32) for x in (-.19, .19)]
    # roof plate, row of lamps, whip with a flag
    box((0, -.33, 1.968), (.96, .76, .014), 'paint', .005); [box((x, -.33, 1.98), (.03, .70, .014), 'paint', .005) for x in (-.3, -.1, .1, .3)]
    for x in (-.33, -.11, .11, .33): lathe([(0, -.07), (.045, -.06), (.070, -.01), (.074, .02), (.064, .024), (.064, .01), (0, .01)], 'dark', (x, .13, 2.03), (-pi / 2, 0, 0), 24); cyl((x, .145, 2.03), .062, .01, 'lamp', (pi / 2, 0, 0), n=24, bevel=0)
    tube((.47, -1.58, .92), (.47, -1.64, 2.75), .007, 'steel', 6); box((.47, -1.80, 2.66), (.008, .32, .19), 'red', .002)
    # the steering wheel, hidden from who holds it himself
    part('sw', (-.3, .30, 1.10)); SW = Euler((1.0, 0, 0)).to_matrix(); c = Vector((-.3, .30, 1.10)); SP = [c + SW @ Vector((.160 * cos(k * pi / 20), .160 * sin(k * pi / 20), 0)) for k in range(41)]; pipe(SP, .015, 'rubber'); [tube(tuple(c + SW @ Vector((.15 * cos(a), .15 * sin(a), 0))), tuple(c), .010, 'steel') for a in (.15, pi - .15, -pi / 2)]; tube(tuple(c), (-.3, .52, .965), .020, 'dark', 14); lathe([(0, -.02), (.04, -.02), (.045, 0), (.03, .02), (0, .022)], 'dark', tuple(c), (1.0, 0, 0), 20)
    for n, x, y in ((0, -1.02, 1.25), (1, 1.02, 1.25), (2, -1.02, -1.2), (3, 1.02, -1.2)):
        s = 1 if x > 0 else -1; knobbly(f'w{n}', (x, y, .46), .46, .34)
        part(f'm{n}', (x, y, .46)); a0, a1 = (radians(38), radians(158)) if n < 2 else (radians(28), radians(150)); N = 18; arc = [a0 + (a1 - a0) * k / N for k in range(N + 1)]; prism([(.555 * cos(a), .555 * sin(a)) for a in arc] + [(.570 * cos(a), .570 * sin(a)) for a in reversed(arc)], .36, 'paint', (x - .18, y, .46), (pi / 2, 0, pi / 2), .004)
        [pipe([(x - s * .02 - s * .17, y + .553 * cos(a), .46 + .553 * sin(a)), (x - s * .215, y + .50 * cos(a), .46 + .50 * sin(a)), (x - s * .215, y + .06 * cos(a), .46 + .06 * sin(a))], .010, 'steel', 8) for a in (radians(62), radians(118))]
        part(f'a{n}', (s * .44, y, .56)); [tube((s * .44, y + e * .17, .56), (s * .84, y + e * .02, .44), .020, 'dark', 12) for e in (-1, 1)]; [tube((s * .44, y + e * .13, .72), (s * .82, y + e * .02, .56), .016, 'dark', 12) for e in (-1, 1)]; box((s * .84, y, .50), (.05, .09, .19), 'steel', .012); tube((s * .30, y, .52), (s * .86, y, .47), .024, 'steel', 14); box((s * .70, y, .49), (.09, .10, .03), 'dark', .008)
        part(f's{n}', (s * .47, y, 1.03)); at = (s * .47, y, 1.03); L = .614; cyl((at[0], y, 1.03 - .11), .034, .20, 'steel', n=20, bevel=.004); cyl((at[0], y, 1.03 - L / 2), .014, L, 'steel', n=12, bevel=0); [cyl((at[0], y, 1.03 - q), .062, .012, 'dark', n=24, bevel=.003) for q in (.055, L - .06)]; pipe([(at[0] + .052 * cos(k * pi / 8), y + .052 * sin(k * pi / 8), 1.03 - .065 - (L - .13) * k / 112) for k in range(113)], .0095, 'red', 8)
@model
def dozer():
    """Tracks with rollers, an engine under a sheet metal hood, a cab one can sit in. The levers l0, l1 move with the tracks (Views.Lever)."""
    part('body'); A = (0, pi / 2, 0)
    for s in (-1, 1):
        x = s * 1.08; y0, y1, R = -1.35, 1.25, .400; L = y1 - y0; tot = 2 * L + 2 * pi * R; n = 40
        for q in range(n):   # the band under the track plates
            d = q * tot / n
            if d < L: c, a = (y0 + d, .44 + R), 0
            elif d < L + pi * R: a = -(d - L) / R; c = (y1 - R * sin(a), .44 + R * cos(a))
            elif d < 2 * L + pi * R: c, a = (y1 - (d - L - pi * R), .44 - R), pi
            else: a = pi - (d - 2 * L - pi * R) / R; c = (y0 - R * sin(a), .44 + R * cos(a))
            box((x, *c), (.50, tot / n * 1.05, .045), 'dark', 0, (a, 0, 0))
        # sprocket, idler, rollers, the beam between them
        cyl((x, y0, .44), .30, .12, 'steel', A, n=36, bevel=.01); [box((x, y0 + .325 * cos(a), .44 + .325 * sin(a)), (.09, .07, .055), 'steel', .008, (a, 0, 0)) for a in [2 * pi * m / 15 for m in range(15)]]; cyl((x + s * .10, y0, .44), .17, .22, 'paint', A, n=32, bevel=.02); bolts([(x + s * .215, y0 + .115 * cos(m * pi / 4), .44 + .115 * sin(m * pi / 4)) for m in range(8)], .016, 'steel', A)
        cyl((x, y1, .44), .335, .20, 'steel', A, n=36, bevel=.02); cyl((x, y1, .44), .10, .40, 'dark', A, n=24, bevel=.01)
        for y in (-.88, -.50, -.12, .26, .64, .92): [cyl((x + e * .09, y, .175), .125, .09, 'steel', A, n=24, bevel=.01) for e in (-1, 1)]; cyl((x, y, .175), .06, .36, 'dark', A, n=16, bevel=0)
        for y in (-.55, .45): cyl((x, y, .765), .070, .28, 'steel', A, n=20, bevel=.006); box((x - s * .05, y, .66), (.08, .10, .16), 'dark', .01)
        prism([(-1.12, .28), (.98, .28), (1.16, .38), (1.16, .50), (.95, .60), (-1.02, .60), (-1.12, .52)], .24, 'paint', (x - .12, 0, 0), (pi / 2, 0, pi / 2), .015); [cyl((x + s * .125, y, .40), .035, .02, 'dark', A, n=14, bevel=0) for y in (-.7, -.1, .5)]; box((x + s * .10, .10, .24), (.05, 2.0, .10), 'dark', .012)
        # track guards with a tread plate, bent down at both ends; a rail to hold on to
        box((x, -.05, 1.005), (.62, 2.20, .035), 'paint', .010); box((x, 1.18, .955), (.62, .32, .035), 'paint', .010, (-.33, 0, 0)); box((x, -1.29, .955), (.62, .32, .035), 'paint', .010, (.33, 0, 0)); box((x, .55, 1.027), (.46, .95, .010), 'steel', .003)
        box((s * 1.37, -.05, .97), (.02, 2.18, .09), 'paint', .006); pipe(bend([(s * 1.20, 1.0, 1.02), (s * 1.20, 1.0, 1.34), (s * 1.20, .30, 1.34), (s * 1.20, .30, 1.02)], .07, 5), .016, 'steel', 10)
        # steps
        for z in (.52, .76): box((s * 1.44, -.62, z), (.14, .40, .03), 'dark', .008); [box((s * 1.40, -.62 + e * .19, .72), (.03, .03, .56), 'dark', .006) for e in (-1, 1)]
    box((0, .02, .72), (1.52, 2.75, .52), 'dark', .06); box((0, 1.38, .62), (1.10, .16, .50), 'paint', .04)
    # hood: sides with louvres, a lid that slopes, radiator grille, lamps, exhaust with a flap, air filter
    hull([(-.50, 1.66, .95), (.50, 1.66, .95), (.52, .16, .95), (-.52, .16, .95), (-.46, 1.64, 1.50), (.46, 1.64, 1.50), (.50, .16, 1.60), (-.50, .16, 1.60)], [(0, 1, 2, 3), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)], 'paint', .045)
    for s in (-1, 1):
        box((s * .505, .92, 1.23), (.02, 1.02, .40), 'dark', .008); [box((s * .518, .92, 1.07 + q * .055), (.022, .98, .022), 'paint', .004, (0, s * .5, 0)) for q in range(7)]; box((s * .512, .30, 1.27), (.018, .13, .46), 'paint', .006); cyl((s * .525, .30, 1.27), .022, .012, 'steel', A, n=14, bevel=0)
        cyl((s * .30, 1.685, 1.40), .075, .05, 'dark', (pi / 2, 0, 0), n=24, bevel=.008); cyl((s * .30, 1.712, 1.40), .060, .01, 'lamp', (pi / 2, 0, 0), n=24, bevel=0)
        tube((s * .40, 1.55, 1.30), (s * .40, 1.86, 1.05), .055, 'paint', 18); tube((s * .40, 1.84, 1.066), (s * .40, 2.10, .86), .030, 'steel', 16); box((s * .40, 1.50, 1.33), (.10, .16, .16), 'dark', .02); pipe(bend([(s * .40, 1.60, 1.33), (s * .47, 1.76, 1.32), (s * .46, 1.86, 1.12)], .06, 4), .012, 'rubber', 8)
    box((0, 1.668, 1.17), (.80, .03, .32), 'dark', .008); [box((0, 1.688, 1.035 + q * .045), (.76, .014, .014), 'steel', .003) for q in range(7)]; [box((e * .41, 1.68, 1.17), (.035, .04, .37), 'paint', .008) for e in (-1, 1)]; [box((0, 1.68, z), (.84, .04, .035), 'paint', .008) for z in (.99, 1.35)]
    [box((x, .92, 1.556), (.010, 1.35, .012), 'dark', 0, (-.0675, 0, 0)) for x in (-.27, .27)]; [box((x, .55, 1.590), (.09, .03, .025), 'steel', .006) for x in (-.36, .36)]
    lathe([(.050, 0), (.062, .01), (.062, .05), (.048, .06), (.048, .16), (.066, .18), (.066, .52), (.046, .55), (.042, .74), (.034, .74), (.034, .60)], 'rust', (.33, 1.22, 1.50), n=28); cyl((.33, 1.20, 2.25), .046, .008, 'steel', (.5, 0, 0), n=20, bevel=0); lathe([(.055, 0), (.055, .12), (.095, .14), (.10, .20), (.07, .26), (0, .27)], 'dark', (-.33, 1.22, 1.51), n=28)
    # the cab: floor, low walls, pillars, roof; glass between
    box((0, -.52, 1.03), (1.36, 1.36, .05), 'dark', .012); box((0, -.42, 1.062), (.80, .90, .015), 'rubber', .004); [box((x, -.42, 1.072), (.03, .86, .008), 'rubber', .002) for x in (-.3, -.2, -.1, 0, .1, .2, .3)]
    for s in (-1, 1):
        box((s * .675, -.52, 1.27), (.04, 1.34, .46), 'paint', .012); box((s * .655, -.52, 1.27), (.012, 1.24, .38), 'dark', .006); box((s * .680, -.52, 1.515), (.055, 1.34, .035), 'dark', .010); box((s * .702, -.80, 1.42), (.018, .13, .030), 'steel', .006); [box((s * .700, .02, z), (.03, .06, .07), 'steel', .008) for z in (1.14, 1.40)]
        tube((s * .67, .12, 1.03), (s * .645, .04, 2.50), .034, 'paint', 14); tube((s * .67, -1.16, 1.03), (s * .645, -1.12, 2.50), .042, 'paint', 14); box((s * .652, -.54, 2.47), (.05, 1.18, .05), 'paint', .012)
        cyl((s * .48, .20, 2.60), .075, .10, 'dark', (pi / 2, 0, 0), n=22, bevel=.01); cyl((s * .48, .255, 2.60), .062, .012, 'lamp', (pi / 2, 0, 0), n=22, bevel=0); cyl((s * .48, -1.27, 2.57), .055, .06, 'lamp', (pi / 2, 0, 0), n=20)
        pipe(bend([(s * .70, .10, 1.95), (s * .86, .20, 1.98), (s * .88, .20, 1.80)], .05, 4), .010, 'dark', 8); box((s * .90, .20, 1.86), (.15, .03, .24), 'dark', .015); box((s * .90, .182, 1.86), (.13, .004, .21), 'steel', .001)
        slab4([(s * .672, .08, 1.54), (s * .672, -1.12, 1.54), (s * .650, -1.10, 2.44), (s * .650, .03, 2.44)][::s], 'glass', .008, 0)
    box((0, .13, 1.32), (1.32, .05, .58), 'paint', .015); slab4([(-.63, .115, 1.62), (.63, .115, 1.62), (.61, .045, 2.44), (-.61, .045, 2.44)], 'glass', .008, 0); box((0, -1.17, 1.30), (1.32, .05, .54), 'paint', .015); slab4([(.62, -1.155, 1.58), (-.62, -1.155, 1.58), (-.60, -1.12, 2.44), (.60, -1.12, 2.44)], 'glass', .008, 0)
    [box((0, y, 2.47), (1.28, .05, .05), 'paint', .012) for y in (.04, -1.12)]; tube((-.28, .128, 1.625), (.24, .126, 1.65), .006, 'dark', 8)
    box((0, -.53, 2.545), (1.52, 1.54, .07), 'paint', .030); box((0, -.53, 2.505), (1.24, 1.12, .012), 'cloth', .004); box((0, .27, 2.535), (1.44, .16, .025), 'paint', .008, (-.18, 0, 0)); [box((x, -.53, 2.585), (.05, 1.30, .018), 'paint', .006) for x in (-.5, -.25, 0, .25, .5)]; lamp((-.45, -1.0, 2.58))
    # instruments: a leaning board with dials, switches, a small screen; a column down to the floor
    hull([(-.60, .10, 1.42), (.60, .10, 1.42), (.60, -.02, 1.42), (-.60, -.02, 1.42), (-.60, .10, 1.72), (.60, .10, 1.72), (.60, .055, 1.72), (-.60, .055, 1.72)], [(0, 1, 2, 3), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)], 'dark', .015); face = lambda x, z, d=0: (x, -.02 + (z - 1.42) * .25 - d, z); FA = (pi / 2 - .244, 0, 0)
    for x, r in ((-.17, .052), (0, .068), (.17, .052), (-.30, .036), (.30, .036)): lathe([(r, 0), (r + .011, .003), (r + .011, .016), (r, .018)], 'steel', face(x, 1.60, .0), FA, 32); cyl(face(x, 1.60, .006), r, .006, 'bone', FA, n=32, bevel=0); box(face(x + r * .3, 1.60 + r * .25, .011), (.006, .003, r * .85), 'red', 0, (0, .85, 0))
    [box(face(x, 1.485, .006), (.035, .018, .022), 'steel' if q % 3 else 'red', .004, (-.244, 0, 0)) for q, x in enumerate([-.50 + .07 * m for m in range(6)] + [.15 + .07 * m for m in range(6)])]; box(face(.47, 1.60, .004), (.17, .016, .12), 'dark', .006, (-.244, 0, 0)); box(face(.47, 1.60, .013), (.145, .004, .095), 'glow', 0, (-.244, 0, 0)); box((0, .06, 1.24), (.50, .10, .38), 'dark', .02)
    [(tube((x, .02, 1.30), (x, -.06, 1.12), .012, 'steel', 8), box((x, -.075, 1.11), (.10, .014, .09), 'rubber', .006, (-.6, 0, 0))) for x in (-.18, .18)]
    # seat with arm rests, the side boxes
    box((0, -.62, 1.13), (.42, .42, .18), 'dark', .03); pipe([(.12 * cos(a * pi / 6), -.62 + .12 * sin(a * pi / 6), 1.10 + a * .003) for a in range(37)], .012, 'rubber', 8); box((0, -.60, 1.29), (.54, .52, .11), 'cloth', .045); [box((e * .235, -.60, 1.32), (.08, .50, .12), 'dark', .035) for e in (-1, 1)]; box((0, -.90, 1.62), (.52, .11, .60), 'cloth', .05, (-.12, 0, 0)); [box((e * .235, -.87, 1.62), (.08, .14, .54), 'dark', .035, (-.12, 0, 0)) for e in (-1, 1)]; box((0, -.955, 1.99), (.28, .09, .17), 'cloth', .035, (-.12, 0, 0))
    for s in (-1, 1): box((s * .50, -.55, 1.24), (.20, .80, .36), 'dark', .025); box((s * .50, -.66, 1.455), (.15, .44, .06), 'cloth', .025); [cyl((s * .50 + e * .035, -.36, 1.425), .014, .02, 'red' if e < 0 else 'steel', n=12, bevel=0) for e in (-1, 1)]
    tube((.50, -.24, 1.40), (.50, -.20, 1.62), .012, 'steel', 10); lathe([(0, -.04), (.024, -.03), (.030, 0), (.022, .03), (0, .038)], 'dark', (.50, -.198, 1.64), n=20); box((.50, -.23, 1.425), (.10, .12, .03), 'rubber', .01)
    [box((e * .24, -.02, 1.40), (.09, .16, .05), 'rubber', .015) for e in (-1, 1)]
    # behind: tank, filler, weight with a hook
    box((0, -1.36, 1.10), (1.30, .30, .56), 'paint', .05); cyl((-.42, -1.36, 1.40), .06, .06, 'steel', n=24); [box((x, -1.515, 1.10), (.05, .012, .50), 'dark', .004) for x in (-.40, .40)]; box((0, -1.50, .66), (1.20, .26, .34), 'dark', .05); pipe([(.10 * cos(a * pi / 8), -1.70 + .02 - .10 * sin(a * pi / 8), .62) for a in range(-2, 11)], .026, 'steel', 12); [cyl((s * .52, -1.525, 1.30), .045, .02, 'red', (pi / 2, 0, 0), n=20) for s in (-1, 1)]
    for n, s in ((0, -1), (1, 1)): part(f'l{n}', (s * .24, -.02, 1.22)); tube((s * .24, -.02, 1.22), (s * .24, -.02, 1.63), .013, 'steel', 14); tube((s * .24 - .075, -.02, 1.64), (s * .24 + .075, -.02, 1.64), .0155, 'rubber', 18); [cyl((s * .24 + e * .078, -.02, 1.64), .019, .010, 'dark', A, n=18, bevel=.002) for e in (-1, 1)]; cyl((s * .24, -.02, 1.625), .020, .03, 'dark', n=16, bevel=.003)
    part('blade', (0, 0, .5)); [box((s * 1.45, .85, .5), (.14, 2.5, .2), 'paint', .03) for s in (-1, 1)]; n = 8; v = []
    for th in (0, .09):
        for k in range(n + 1): a = -.75 + 1.5 * k / n; y = 2.42 - .55 * cos(a) + .55 + th * .4 - (.0); z = .62 + .78 * sin(a); v += [(-1.85, y - .5 + th, z), (1.85, y - .5 + th, z)]
    m = 2 * (n + 1); f = []
    for k in range(n): f += [(k * 2, k * 2 + 1, k * 2 + 3, k * 2 + 2), (m + k * 2, m + k * 2 + 2, m + k * 2 + 3, m + k * 2 + 1), (k * 2, k * 2 + 2, m + k * 2 + 2, m + k * 2), (k * 2 + 1, m + k * 2 + 1, m + k * 2 + 3, k * 2 + 3)]
    f += [(0, m, m + 1, 1), (2 * n, 2 * n + 1, m + 2 * n + 1, m + 2 * n)]; hull(v, f, 'paint', .01, True); box((0, 2.14, .1), (3.7, .2, .07), 'steel', .01, (.5, 0, 0)); [box((x, 1.985, .62), (.07, .14, 1.02), 'paint', .015) for x in (-1.2, -.4, .4, 1.2)]; box((0, 1.955, .66), (3.1, .12, .12), 'paint', .02); box((0, 2.02, 1.21), (3.7, .13, .05), 'paint', .012)
    for s in (-1, 1): slab4([(s * 1.86, 1.98, .06), (s * 1.86, 2.36, .06), (s * 1.86, 2.16, 1.22), (s * 1.86, 1.96, 1.22)][::s], 'paint', .035, .008); bolts([(s * 1.895, 2.05, z) for z in (.25, .5, .75, 1.0)], .018, 'steel', (0, pi / 2, 0)); cyl((s * 1.45, -.35, .5), .11, .18, 'steel', (0, pi / 2, 0), n=24, bevel=.012); box((s * 1.45, 1.92, .5), (.20, .20, .28), 'dark', .02)
    [box((x, 2.205, .13), (.36, .03, .10), 'steel', .008, (.5, 0, 0)) for x in (-1.62, -1.2, -.8, -.4, 0, .4, .8, 1.2, 1.62)]
@model
def tracklink(): part('body'); box((0, 0, .02), (.56, .13, .04), 'dark', .008); box((0, 0, .06), (.54, .035, .06), 'dark', .008)
@model
def battery():
    part('body'); box((0, 0, .08), (1.9, 1.9, .16), 'concrete', .03)
    for x in (-.48, .48):
        for y in (-.48, .48): box((x, y, .85), (.84, .84, 1.4), 'white', .06); box((x, y, 1.58), (.6, .6, .06), 'dark', .02); [box((x, y, .4 + k * .3), (.86, .86, .035), 'paint', .01) for k in (0, 3)]
    pipe(bend([(-.48, -.48, 1.62), (-.48, -.48, 1.8), (.48, -.48, 1.8), (.48, -.48, 1.62)], .08), .035, 'copper'); pipe(bend([(-.48, .48, 1.62), (-.48, .48, 1.8), (.48, .48, 1.8), (.48, .48, 1.62)], .08), .035, 'red'); panel((0, -.96, .9), .4, .5)
    part('gauge', (0, 0, .35)); [box((s * .93, 0, .85), (.02, .1, 1.0), 'green2', .004) for s in (-1, 1)]; [box((0, s * .93, .85), (.1, .02, 1.0), 'green2', .004) for s in (1,)]
@model
def lamp_():
    part('body'); box((0, 0, .06), (.62, .62, .12), 'concrete', .02); lathe([(.09, .1), (.05, .5), (.045, 4.4)], 'dark', n=16); box((0, 0, 4.45), (1.1, .12, .1), 'dark', .02)
    for s in (-1, 1): box((s * .38, .06, 4.62), (.42, .22, .3), 'grey', .03, (-.5, 0, 0)); box((s * .38, .165, 4.56), (.36, .02, .24), 'floodlamp', .004, (-.5, 0, 0))
@model
def slab(pts, at, rot, mat, th=.012): prism(pts, th, mat, at, rot, .004)
def patch(r, w, h):
    """The ragged edge of plaster that has held on."""
    n = 34; a, b, c = r.random() * 6, r.random() * 6, r.random() * 6; q = [1 + .20 * sin(2 * t + a) + .13 * sin(5 * t + b) + .08 * sin(9 * t + c) + r.uniform(-.05, .05) for t in [2 * pi * k / n for k in range(n)]]
    return [(w / 2 * cos(2 * pi * k / n) * q[k], h / 2 * sin(2 * pi * k / n) * q[k]) for k in range(n)]
def wall_house(w, d, h, seed, tower=False):
    """Thick walls with real windows and an open door; the home behind them is furnished."""
    r = random.Random(seed); t = .32; zb, zt = h * .6 - .40, h * .6 + .40
    for sx in (-1, 1):   # a side wall goes round its two windows
        X = sx * (w / 2 - t / 2); box((X, 0, zb / 2), (t, d, zb), 'stone', .05); box((X, 0, (zt + h) / 2), (t, d, h - zt), 'stone', .05)
        for y0, y1 in ((-d / 2, -.9 - .28), (-.9 + .28, .7 - .28), (.7 + .28, d / 2)): box((X, (y0 + y1) / 2, (zb + zt) / 2), (t, y1 - y0, zt - zb), 'stone', .03)
    box((0, -d / 2 + t / 2, h / 2), (w - .02, t, h), 'stone', .06); [box((s * (w / 4 + .28), d / 2 - t / 2, h / 2), (w / 2 - .56, t, h), 'stone', .06) for s in (-1, 1)]; box((0, d / 2 - t / 2, h - .25), (1.2, t, .5), 'stone', .05)
    # big dressed stones at the corners, in and out, and a foot of rough ones
    for sx in (-1, 1):
        for sy in (-1, 1):
            z = .0
            for k in range(7):
                e = r.uniform(.33, .41); a = .46 if k % 2 else .30; b = .30 if k % 2 else .46
                if z + e < h - .03: box((sx * (w / 2 - a / 2 + .012), sy * (d / 2 - b / 2 + .012), z + e / 2), (a, b, e - .018), 'stone', .025, (0, 0, r.uniform(-.008, .008)))
                z += e
    for s in (-1, 1):
        y = -d / 2 + .6
        while y < d / 2 - .55: e = r.uniform(.28, .48); box((s * (w / 2 + .01), y + e / 2, r.uniform(.07, .14)), (.12, e - .03, r.uniform(.22, .34)), 'stone', .04, (r.uniform(-.05, .05), 0, 0)); y += e
        x = -w / 2 + .6
        while x < w / 2 - .55:
            e = r.uniform(.28, .48)
            if s < 0 or abs(x + e / 2) > 1.0: box((x + e / 2, s * (d / 2 + .01), r.uniform(.07, .14)), (e - .03, .12, r.uniform(.22, .34)), 'stone', .04, (0, r.uniform(-.05, .05), 0))
            x += e
    # plaster that is still there
    for sx in (-1, 1): [slab(patch(r, r.uniform(.7, 1.1), r.uniform(.5, .9)), (sx * (w / 2 + .004), y, z), (pi / 2, 0, sx * pi / 2), 'plaster') for y, z in ((-.10, 1.05), (1.35, h - .55), (-1.35, .75))]
    [slab(patch(r, r.uniform(.8, 1.5), r.uniform(.6, 1.1)), (x, -d / 2 - .004, z), (pi / 2, 0, 0), 'plaster') for x, z in ((-.8, 1.5), (.9, .9), (.3, h - .5))]; [slab(patch(r, .62, .8), (s * 1.28, d / 2 + .004, z), (pi / 2, 0, pi), 'plaster') for s, z in ((-1, 1.65), (1, .95))]
    # the door stands open to the inside: planks, two iron bands, nails, a ring
    hx, hy, an = -.54, d / 2 - t + .02, -1.28; C, S = cos(an), sin(an); at = lambda u, v, z: (hx + u * C - v * S, hy + u * S + v * C, z)
    for k in range(6): box(at(.09 + k * .176, r.uniform(-.006, .006), 1.06), (.168, .055, 1.98), 'wood', .012, (0, 0, an))
    for z in (.48, 1.68): box(at(.53, .036, z), (1.02, .022, .10), 'dark', .006, (0, 0, an)); box(at(.53, -.040, z), (1.0, .04, .12), 'wood', .01, (0, 0, an)); bolts([at(.09 + k * .176, .050, z) for k in range(6)], .018, 'steel', (pi / 2, 0, an))
    lathe([(.055, -.010), (.068, 0), (.055, .010), (.044, 0), (.055, -.010)], 'gold', at(.94, .055, 1.06), (pi / 2, 0, an), 20)
    [box((s * .60, d / 2 - .06, 1.10), (.14, .24, 2.12), 'wood', .02) for s in (-1, 1)]; box((0, d / 2 + .0, 2.22), (1.66, .36, .17), 'wood', .025); box((0, d / 2 + .20, .06), (1.5, .62, .22), 'stone', .05); box((0, d / 2 - t / 2, .08), (1.1, t + .1, .32), 'stone', .03)
    for sx in (-1, 1):
        for y in (-.9, .7):
            X = sx * (w / 2 - .05); Z = h * .6; box((X + sx * .07, y, Z - .43), (.22, .80, .09), 'stone', .02); box((X + sx * .05, y, Z + .44), (.18, .84, .11), 'wood', .015); [box((X, y + s * .255, Z), (.09, .05, .78), 'wood', .008) for s in (-1, 1)]
            if y > 0: [cyl((X + sx * .01, y - .20 + k * .10, Z), .011, .80, 'dark', n=8, bevel=0) for k in range(5)]; [cyl((X + sx * .01, y, Z - .2 + k * .2), .009, .54, 'dark', (pi / 2, 0, 0), n=8, bevel=0) for k in range(3)]
            else:
                for s in (-1, 1):   # shutters on hinges, ledged
                    q = s * sx * .5; c = (X + sx * (.13 + .05 * (s > 0)), y + s * .40, Z); [box((c[0], c[1] + k * .088, Z), (.028, .082, .74), 'wood', .006, (0, 0, q)) for k in (-1, 0, 1)]; [box((c[0] + sx * .022, c[1], Z + z), (.02, .25, .05), 'wood', .005, (0, 0, q)) for z in (-.24, .24)]
    # inside: packed floor, beams, a rug, a bed, a low table, a shelf with jars, a lamp that hangs
    a, b = w / 2 - t, d / 2 - t; box((0, 0, .10), (2 * a + .1, 2 * b + .1, .30), 'tombfloor', .01); [box((0, -b + .35 + k * .62, h - .09), (2 * a + .1, .13, .15), 'wood', .02) for k in range(int(2 * b / .62))]
    sheet(lambda u, v: Vector((-.62 + 1.24 * u, -.75 + 1.7 * v, .262 + .006 * sin(u * 9) * sin(v * 11))), 14, 18, ('rug', 'rug2'), .014, 3)
    box((-a + .42, -b + .95, .28), (.78, 1.75, .16), 'wood', .02); [box((-a + .08 + x * .68, -b + .14 + y * 1.62, .19), (.07, .07, .30), 'wood', .01) for x in (0, 1) for y in (0, 1)]; box((-a + .42, -b + .95, .42), (.72, 1.68, .14), 'canvas', .05); box((-a + .42, -b + .36, .53), (.56, .34, .13), 'cloth', .05); sheet(lambda u, v: Vector((-a + .03 + .80 * u, -b + .95 + .84 * v, .505 - .30 * max(0, u - .88) / .12 + .012 * sin(v * 14 + u * 5))), 20, 12, ('stripe', 'wrap'), .014, 3)
    cyl((a - .62, -b + .72, .40), .40, .05, 'wood', n=28, bevel=.01); [tube((a - .62 + .30 * cos(q), -b + .72 + .30 * sin(q), .10), (a - .62 + .16 * cos(q), -b + .72 + .16 * sin(q), .39), .022, 'wood', 8) for q in (.5, 2.6, 4.7)]; lathe([(0, 0), (.05, 0), (.10, .05), (.095, .05), (.05, .012), (0, .012)], 'gold', (a - .52, -b + .62, .425), n=24); lathe([(0, 0), (.045, 0), (.06, .05), (.035, .10), (.022, .15), (.03, .165), (0, .165)], 'gold', (a - .74, -b + .80, .425), n=20)
    for z in (1.15, 1.62):
        box((.1, -b + .14, z), (1.5, .26, .045), 'wood', .008); [box((x, -b + .14, z - .10), (.05, .22, .16), 'wood', .006) for x in (-.5, .7)]
        for k in range(5): q = r.uniform(.34, .52); lathe([(0, 0), (.10 * q, 0), (.17 * q, .13 * q), (.19 * q, .24 * q), (.14 * q, .36 * q), (.085 * q, .42 * q), (.11 * q, .47 * q), (.07 * q, .42 * q), (0, .30 * q)], r.choice(('tomb', 'copperold', 'tomb', 'stone')), (-.5 + k * .29, -b + .14, z + .022), n=18)
    tube((.25, .35, h - .12), (.25, .35, h - .62), .006, 'dark', 6); lathe([(.02, .24), (.07, .20), (.10, .12), (.085, .02), (.04, 0), (0, 0)], 'copperold', (.25, .35, h - .86), n=20); lathe([(.088, .05), (.096, .10), (.088, .15)], 'lamp', (.25, .35, h - .86), n=20)
def pot(x, y, k, mat='tomb'): lathe([(0, 0), (.10 * k, 0), (.17 * k, .13 * k), (.19 * k, .24 * k), (.14 * k, .36 * k), (.085 * k, .42 * k), (.11 * k, .47 * k), (.095 * k, .47 * k), (.07 * k, .42 * k), (0, .30 * k)], mat, (x, y, 0), n=24)
@model
def city_house():
    part('body'); wall_house(3.8, 3.8, 2.75, 1); box((0, 0, 2.8), (4.1, 4.1, .24), 'stone', .06); [box((s * 1.95, 0, 3.05), (.2, 4.1, .4), 'stone', .05) for s in (-1, 1)]; [box((0, s * 1.95, 3.05), (3.69, .2, .4), 'stone', .05) for s in (-1, 1)]; [cyl((-1.4 + k * .56, 0, 2.6), .07, 4.5, 'wood', (pi / 2, 0, 0), n=10, bevel=0) for k in range(6)]
    [box((x * 1.93, y * 1.93, 3.36), (.32, .32, .30), 'stone', .06) for x in (-1, 1) for y in (-1, 1)]; sheet(lambda u, v: Vector((-1.15 + 2.3 * u, 2.02 + 1.05 * v, 2.46 - .42 * v - .10 * sin(pi * u) * sin(pi * v) + .02 * sin(u * 22) * v)), 26, 10, ('stripe', 'canvas'), .02, 3); [tube((s * 1.12, 3.02, -.2), (s * 1.12, 3.02, 2.06), .035, 'wood', 10) for s in (-1, 1)]
    pot(1.05, 2.35, 1.15); pot(1.42, 2.22, .8); pot(-1.15, 2.30, .95)
@model
def city_house2():
    part('body'); wall_house(3.8, 3.8, 2.75, 4); box((0, 0, 2.8), (4.1, 4.1, .24), 'stone', .06); [cyl((0, -1.4 + k * .56, 2.6), .07, 4.5, 'wood', (0, pi / 2, 0), n=10, bevel=0) for k in range(6)]
    # a low vault on the roof and steps up to it
    lathe([(1.32 * cos(t), 2.88 + .92 * sin(t)) for t in [k * pi / 20 for k in range(11)]], 'tomb', (0, -.15, 0), n=36); lathe([(1.38, 0), (1.42, .05), (1.42, .16), (1.34, .20)], 'stone', (0, -.15, 2.88), n=36); lathe([(.05, 3.72), (.09, 3.86), (.03, 3.95), (.012, 4.25), (0, 4.25)], 'gold', (0, -.15, 0), n=16)
    [box((2.12, -1.72 + k * .34, .14 + k * .295), (.62, .36, .30 + k * .0), 'stone', .035) for k in range(10)]; [box((2.12, -1.72 + k * .34, (.14 + k * .295) / 2 - .1), (.56, .33, .14 + k * .295), 'stone', .02) for k in range(1, 10)]
    [box((s * 1.95, y, 3.02), (.20, .62, .34), 'stone', .05) for s in (-1, 1) for y in (-1.6, -.5, .6, 1.68) if s < 0 or y < 1]; [box((x, 1.95, 3.02), (.62, .20, .34), 'stone', .05) for x in (-1.6, -.5, .6, 1.68)]; pot(1.10, 2.28, 1.0); pot(-1.05, 2.32, 1.25)
@model
def city_tower():
    part('body'); lathe([(1.75, 0), (1.55, 2), (1.42, 5.6), (1.62, 5.75), (1.62, 6.1), (1.35, 6.15)], 'stone', n=20); [box((1.5 * cos(a), 1.5 * sin(a), 6.35), (.34, .5, .5), 'stone', .05, (0, 0, a)) for a in [k * pi / 4 for k in range(8)]]; cyl((0, 0, 6.1), 1.4, .1, 'stone', n=20); lathe([(.9, 6.1), (.95, 6.5), (.7, 7.1), (.3, 7.4), (0, 7.5)], 'gold', n=28)
    SLITS = ((.4, 2.4), (2.3, 3.5), (3.9, 2.9), (5.3, 4.3), (1.2, 4.7)); r = random.Random(3)   # courses of stone, slits, a door, plaster, beams that stick out
    for k in range(13):
        z = .22 + k * .41; q = 1.75 - .2 * min(z, 2) / 2 - (.13 * (z - 2) / 3.6 if z > 2 else 0); off = k * .7
        for m in range(11):
            if r.random() > .6: continue
            a = off + m * 2 * pi / 11
            if abs((a - pi / 2 + pi) % (2 * pi) - pi) < .62 and z < 2.5 or any(abs((a - e + pi) % (2 * pi) - pi) < .42 and abs(z - g) < .75 for e, g in SLITS): continue
            box(((q - .052) * cos(a), (q - .052) * sin(a), z), (.14, r.uniform(.45, .80), .35), 'stone', .025, (0, -.05, a))
    for a, z in SLITS:
        q = 1.535 - .036 * (z - 2); c = lambda d, e: ((q + d) * cos(a) - e * sin(a), (q + d) * sin(a) + e * cos(a)); box((*c(.0, 0), z), (.12, .20, .70), 'dark', .01, (0, 0, a)); [box((*c(.04, e), z), (.16, .10, .86), 'stone', .02, (0, 0, a)) for e in (-.16, .16)]; box((*c(.05, 0), z + .44), (.20, .50, .12), 'stone', .02, (0, 0, a)); box((*c(.06, 0), z - .44), (.24, .50, .09), 'stone', .02, (0, 0, a))
    for k in range(10): a = k * pi / 5 + .1; tube((1.2 * cos(a), 1.2 * sin(a), 5.35), (1.86 * cos(a), 1.86 * sin(a), 5.35), .06, 'wood', 10)
    for e in (-1, 1): box((e * .60, 1.66, 1.05), (.18, .34, 2.10), 'stone', .03)
    box((0, 1.66, 2.18), (1.55, .40, .24), 'stone', .03); [box((-.43 + k * .172, 1.66, 1.04), (.166, .07, 2.04), 'wood', .01) for k in range(6)]; [box((0, 1.71, z), (1.0, .03, .10), 'dark', .005) for z in (.45, 1.6)]; box((0, 1.95, .05), (1.5, .6, .18), 'stone', .05)
    [slab(patch(r, 1.0, r.uniform(.8, 1.4)), (q * cos(a), q * sin(a), z), (pi / 2 - .04, 0, a + pi / 2), 'tomb') for a, z, q in ()]
@model
def city_dome():
    """A small shrine: a ring of wall with a doorway and arched windows, a dome of old copper, and inside a stone table under a lamp."""
    part('body'); r = random.Random(12); n = 24; R = 3.0; gate = (5, 6); win = (0, 2, 9, 11, 14, 16, 18, 20)
    def ring(k, z0, z1, a=R, b=.34, mat='stone', bev=.02): q = (k + .5) * 2 * pi / n; box((a * cos(q), a * sin(q), (z0 + z1) / 2), (b, 2 * a * math.tan(pi / n) + .03, z1 - z0), mat, bev, (0, 0, q))
    for k in range(n):
        if k in gate: ring(k, 1.98, 2.2)
        elif k in win: ring(k, 0, .85); ring(k, 1.72, 2.2)
        else: ring(k, 0, 2.2)
        q = (k + .5) * 2 * pi / n
        if k in win:
            for e in (-1, 1): box((R * cos(q) - e * .36 * sin(q), R * sin(q) + e * .36 * cos(q), 1.28), (.40, .09, .90), 'stone', .015, (0, 0, q))
            box(((R + .06) * cos(q), (R + .06) * sin(q), .83), (.46, .92, .08), 'stone', .02, (0, 0, q)); [tube((R * cos(q) + e * sin(q) * .12, R * sin(q) - e * cos(q) * .12, .87), (R * cos(q) + e * sin(q) * .12, R * sin(q) - e * cos(q) * .12, 1.72), .012, 'dark', 6) for e in (-1.6, -.5, .5, 1.6)]
        elif k not in gate and r.random() < .7: slab(patch(r, .62, r.uniform(.6, 1.2)), ((R + .175) * cos(q), (R + .175) * sin(q), r.uniform(.8, 1.5)), (pi / 2, 0, q + pi / 2), 'plaster')
    lathe([(3.0, 2.14), (3.28, 2.16), (3.34, 2.22), (3.34, 2.38), (3.22, 2.46), (2.46, 2.46), (2.46, 2.14), (3.0, 2.14)], 'stone', n=72); [box((3.24 * cos(a), 3.24 * sin(a), 2.08), (.20, .14, .14), 'stone', .02, (0, 0, a)) for a in [k * 2 * pi / 36 for k in range(36)]]
    lathe([(2.53 * cos(t), 2.44 + 2.06 * sin(t)) for k, t in enumerate([k * pi / 40 for k in range(21)])], 'copperold', n=64); lathe([(2.47 * cos(t), 2.44 + 1.98 * sin(t)) for t in [k * pi / 40 for k in range(21)]], 'plaster', n=64).data.flip_normals()
    for k in range(16): a = k * pi / 8; pipe([(2.54 * cos(t) * cos(a), 2.54 * cos(t) * sin(a), 2.45 + 2.08 * sin(t)) for t in [m * pi / 26 for m in range(13)]], .022, 'copperold', 6)
    lathe([(.20, 4.42), (.24, 4.52), (.12, 4.62), (.17, 4.74), (.05, 4.86), (.02, 5.3), (0, 5.3)], 'gold', n=24); lathe([(2.50, 2.45), (2.60, 2.50), (2.60, 2.60), (2.50, 2.64)], 'gold', n=64)
    for k in range(8):
        a = k * pi / 4 + pi / 8
        if k in (1, ) and abs(a - pi / 2) < .5: continue
        x, y = 3.2 * cos(a), 3.2 * sin(a); lathe([(.27, 0), (.27, .14), (.22, .18), (.19, .24), (.17, 1.0), (.165, 1.78), (.19, 1.84), (.17, 1.88), (.25, 2.02), (.25, 2.14), (0, 2.14)], 'stone', (x, y, 0), n=24)
    # the doorway: posts, a lintel with a gold sun, two leaves folded back, a worn step
    for e in (-1, 1): box((e * .80, 3.02, 1.02), (.18, .52, 2.04), 'stone', .03); [box((e * .74 + e * .04 * k, 2.66 - .17 * k, 1.0), (.055, .165, 1.92), 'wood', .01, (0, 0, e * .2)) for k in range(4)]; [box((e * .71, 2.42, z), (.03, .62, .08), 'dark', .005, (0, 0, e * .2)) for z in (.45, 1.55)]
    box((0, 3.02, 2.10), (1.9, .58, .22), 'stone', .03); lathe([(0, 0), (.13, 0), (.15, .02), (.13, .045), (0, .055)], 'gold', (0, 3.30, 2.10), (-pi / 2, 0, 0), 24); box((0, 3.32, .05), (1.9, .70, .18), 'stone', .05)
    # inside
    cyl((0, 0, .09), 2.9, .30, 'tombfloor', n=40); cyl((0, 0, .30), .78, .42, 'stone', n=32, bevel=.03); cyl((0, 0, .56), .95, .10, 'stone', n=32, bevel=.02); lathe([(0, 0), (.10, 0), (.30, .12), (.34, .20), (.30, .19), (.10, .05), (0, .05)], 'gold', (0, 0, .61), n=32)
    [pot(1.9 * cos(a), 1.9 * sin(a), q) for a, q in ((3.5, 1.1), (3.75, .8), (5.9, 1.2), (5.6, .7))]; sheet(lambda u, v: Vector((-.55 + 1.1 * u, .95 + 1.5 * v, .252 + .006 * sin(u * 9) * sin(v * 11))), 14, 18, ('rug2', 'rug'), .014, 3)
    tube((0, 0, 4.38), (0, 0, 2.5), .008, 'dark', 6); lathe([(.02, .30), (.10, .24), (.15, .14), (.12, .02), (.05, 0), (0, 0)], 'gold', (0, 0, 2.2), n=24); lathe([(.135, .06), (.145, .11), (.135, .17)], 'lamp', (0, 0, 2.2), n=24)
@model
def spire(): part('body'); cluster((0, 0, -.6), 2.6, 11, 9)
@model
def fulgurite():
    """What lightning leaves in glass sand: a hollow, twisted tree of dark glass."""
    part('body'); r = random.Random(5); B = []
    def arm(p, d, l, w, k):
        n = 3 if k else 2
        for j in range(n): q = p + d * l / n; B.append((tuple(p), tuple(q), w, w * .84)); p = q; w *= .84; d = (d + Vector((r.uniform(-.5, .5), r.uniform(-.5, .5), r.uniform(-.1, .28)))).normalized()
        if k:
            for a in range(2 if k < 3 else 3): g = r.random() * 6.28; arm(p, (d + Vector((cos(g), sin(g), .1)) * .85).normalized(), l * r.uniform(.60, .85), w * .82, k - 1)
    arm(Vector((0, 0, -.4)), Vector((.1, 0, 1)).normalized(), 1.25, .125, 3); arm(Vector((.32, .15, -.4)), Vector((.5, .3, .9)).normalized(), .8, .08, 1)
    flesh(B, 'fulgur', .020); cur['objs'][-1][0].modifiers['d'].ratio = .28
@model
def hat1():
    part('body'); lathe([(.0, 0), (.15, 0), (.15, .02), (.15, .05)], 'gold', n=30); [prism([(-.05, 0), (.05, 0), (0, .13)], .015, 'gold', (.15 * cos(a), .15 * sin(a), .03), (pi / 2, 0, a + pi / 2), .002) for a in [k * pi / 4 for k in range(8)]]; [cyl((.158 * cos(a), .158 * sin(a), .035), .014, .02, 'red', (0, pi / 2, a), n=10, bevel=.003) for a in [k * pi / 4 for k in range(8)]]
@model
def hat2():
    part('body'); bm = bmesh.new(); n = 40; R = []
    for r, z in ((.13, .0), (.2, .0), (.27, .01), (.31, .03), (.31, .036), (.27, .018), (.135, .01), (.13, .09), (.11, .15), (.05, .135), (.0, .125)):
        R.append([bm.verts.new((r * cos(2 * pi * k / n), r * sin(2 * pi * k / n) * 1.12, z + (.07 * abs(cos(2 * pi * k / n)) ** 3 if r > .25 else 0))) for k in range(n)] if r else [bm.verts.new((0, 0, z))])
    for A, B in zip(R, R[1:]):
        for k in range(n): q = (k + 1) % n; vs = list(dict.fromkeys([A[k % len(A)], A[q % len(A)], B[q % len(B)], B[k % len(B)]])); bm.faces.new(vs) if len(vs) > 2 else 0
    add(bm, 'leather', 0, True); lathe([(.137, .012), (.139, .012), (.137, .04), (.133, .04)], 'dark', n=36)
@model
def hat3(): part('body'); lathe([(.0, .0), (.05, 0), (.05, .03), (0, .03)], 'dark', n=20); pipe([(0, 0, .02), (.01, -.02, .1), (0, -.01, .2), (.015, 0, .3)], .006, 'steel', 8); lamp((.015, 0, .3), 'glow', .022)
@model
def hat4():
    part('body'); lathe([(.115, .0), (.2, .0), (.2, .012), (.115, .012)], 'dark', n=36); lathe([(.115, .0), (.108, .24), (.0, .242)], 'dark', n=36); lathe([(.117, .02), (.115, .06)], 'red', n=36)
@model
def filter():
    part('body'); box((0, 0, .3), (.96, .96, .2), 'grey', .03); feet((-.35, .35), (-.35, .35), .16, .18); box((0, 0, .42), (.8, .8, .04), 'dark', .01)
    for x in (-.4, .4):
        for y in (-.4, .4): box((x, y, .66), (.07, .07, .5), 'dark', .01)
    box((0, 0, .98), (.96, .96, .14), 'white', .03); frustum((0, 0, 1.05), (.7, .7), (.42, .42), .12, 'grey', .015); lamp((0, 0, 1.16), 'cleanglow', .05)
    for s in (-1, 1): box((0, s * .485, .985), (.5, .02, .09), 'screen', .004); box((s * .485, 0, .985), (.02, .5, .09), 'screen', .004)
    for a in range(4): r = (0, 0, a * pi / 2); M4 = Euler(r).to_matrix(); [box(M4 @ Vector((-.24 + k * .12, .47, .62)), (.11, .012, .5), 'rubber', .003, r) for k in range(5)]
    part('arm', (0, 0, .6)); cyl((0, 0, .7), .05, .36, 'steel', n=16); box((0, .17, .58), (.05, .34, .2), 'glow', .015)
@model
def station():
    """8 m along the track, which runs through the back half. Loads come out in the middle of the front."""
    part('body'); box((0, .85, .16), (7.9, 2.1, .4), 'concrete', .03); box((0, -1.05, .02), (7.98, 1.7, .12), 'concrete', .02); box((0, -.19, .37), (7.9, .12, .05), 'glow', .01)
    for x in (-3.7, -1.25, 1.25, 3.7): box((x, 1.7, 1.75), (.14, .14, 2.8), 'dark', .02); box((x, .75, 3.12), (.12, 2.2, .14), 'dark', .02); tube((x, 1.65, 2.3), (x, .9, 3.05), .035, 'steel')
    hull([(-4, 2.0, 3.12), (4, 2.0, 3.12), (4, -2.05, 3.62), (-4, -2.05, 3.62), (-4, 2.0, 3.2), (4, 2.0, 3.2), (4, -2.05, 3.7), (-4, -2.05, 3.7)], [(0, 1, 2, 3), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)], 'paint', .015)
    for k in range(17): tube((-3.9 + k * .4875, 1.98, 3.23), (-3.9 + k * .4875, -2.0, 3.73), .022, 'steel', 6)
    for x in (-2.55, 2.55):   # the bins that fill the wagons
        frustum((x, .85, .85), (.7, .7), (1.5, 1.35), .75, 'grey', .02, True); [box((x + a, .85 + b, .6), (.08, .08, .6), 'dark', .01) for a in (-.32, .32) for b in (-.32, .32)]; hull([(x - .28, .5, 1.05), (x + .28, .5, 1.05), (x + .28, .5, .8), (x - .28, .5, .8), (x - .24, -.5, 1.75), (x + .24, -.5, 1.75), (x + .24, -.5, 1.62), (x - .24, -.5, 1.62)], [(0, 1, 2, 3), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)], 'paint', .012)
    box((0, 1.0, .95), (1.5, 1.1, 1.2), 'white', .05); box((0, .43, 1.15), (1.0, .03, .5), 'screen', .006); panel((1.0, .7, .95), .34, .5, (0, 0, 0)); motor((-1.05, 1.1, .55), s=.9)
    for x in (-3.7, 3.7): cyl((x, -.25, 2.0), .035, 3.3, 'dark', n=10); lamp((x, -.25, 3.05), 'floodlamp', .09)
    box((0, 2.02, 2.72), (3.0, .06, .5), 'dark', .02); box((0, 2.055, 2.72), (2.8, .02, .38), 'sign', .008); rail([(-3.85, 1.85, .36), (-2.2, 1.85, .36)]); rail([(2.2, 1.85, .36), (3.85, 1.85, .36)])
    part('fill', (0, 0, .9)); [lathe([(0, .55), (.35, .42), (.62, .2), (.3, 0), (0, 0)], 'sand', (x, .85, .9), n=18) for x in (-2.55, 2.55)]
    part('out'); chute(2.0, .3, .8)
def bogie(y, i):
    part('w%d' % i, (0, y, .30))
    for s in (-1, 1): lathe([(0, -.03), (.30, -.03), (.30, .02), (.35, .025), (.35, .045), (0, .045)], 'steel', (s * .52, y, .30), (0, -s * pi / 2, 0), 28); [box((s * .56, y + .16 * cos(a), .30 + .16 * sin(a)), (.02, .1, .1), 'dark', .01, (a, 0, 0)) for a in (0, pi / 2, pi, 3 * pi / 2)]
    cyl((0, y, .30), .05, 1.1, 'dark', (0, pi / 2, 0), n=12)
@model
def loco():
    """y forward, z 0 = foot of the rails"""
    part('body'); box((0, 0, .62), (1.5, 3.5, .22), 'dark', .03); box((0, .55, 1.15), (1.25, 2.1, .85), 'paint', .10); [box((s * .635, .55, 1.0 + k * .11), (.02, 1.6, .05), 'dark', .004) for s in (-1, 1) for k in range(5)]
    cyl((0, .55, 1.56), .40, 1.9, 'paint', (pi / 2, 0, 0), n=28, bevel=.03); lathe([(.10, 0), (.12, .02), (.12, .5), (.15, .55), (.10, .56)], 'dark', (0, 1.15, 1.9), n=20); [cyl((0, y, 1.56), .415, .05, 'steel', (pi / 2, 0, 0), n=28) for y in (-.1, .55, 1.2)]
    box((0, -1.0, 1.35), (1.5, 1.25, 1.3), 'paint', .06); box((0, -1.0, 2.12), (1.62, 1.45, .3), 'glass', .02); box((0, -1.0, 2.34), (1.7, 1.6, .12), 'white', .04); [box((x, y, 2.12), (.09, .09, .34), 'paint', .012) for x in (-.76, .76) for y in (-1.66, -.34)]
    hull([(-.85, 1.75, .05), (.85, 1.75, .05), (0, 2.35, .05), (-.75, 1.7, .85), (.75, 1.7, .85), (0, 1.95, .85)], [(0, 1, 2), (3, 4, 5), (0, 2, 5, 3), (2, 1, 4, 5), (1, 0, 3, 4)], 'steel', .02); box((0, 1.72, .75), (1.5, .1, .16), 'dark', .02)
    [lathe([(.13, 0), (.13, .06), (.10, .065), (0, .05)], 'floodlamp', (x, 1.60, 1.28), (-pi / 2, 0, 0), 20) for x in (-.42, .42)]; cyl((0, 1.56, 1.6), .17, .08, 'dark', (pi / 2, 0, 0), n=24); lathe([(.14, 0), (.12, .05), (0, .06)], 'floodlamp', (0, 1.6, 1.6), (-pi / 2, 0, 0), 20); lamp((0, -1.0, 2.40), 'glow', .07)
    [cyl((s * .5, -.2, 2.0), .035, .3, 'gold', (0, 0, 0), n=12) for s in (-1, 1)]; [box((s * .8, -.2, .45), (.05, 2.6, .12), 'steel', .01) for s in (-1, 1)]; ladder(.86, -1.0, .35, 1.0, .4) if False else None
    [bogie(y, i) for i, y in enumerate((-1.15, 0, 1.15))]
@model
def wagon():
    part('body'); box((0, 0, .60), (1.4, 2.3, .14), 'dark', .02); frustum((0, 0, .68), (1.0, 1.7), (1.6, 2.25), .85, 'grey', .02, True); [box((s * .80, 0, 1.52), (.06, 2.3, .08), 'paint', .01) for s in (-1, 1)]; [box((0, s * 1.13, 1.52), (1.6, .06, .08), 'paint', .01) for s in (-1, 1)]
    [hull([(s * .52, y - .03, .7), (s * .52, y + .03, .7), (s * .82, y + .03, 1.5), (s * .82, y - .03, 1.5), (s * .60, y - .03, .7), (s * .60, y + .03, .7), (s * .87, y + .03, 1.5), (s * .87, y - .03, 1.5)], [(0, 1, 2, 3), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)], 'paint', .006) for s in (-1, 1) for y in (-.7, 0, .7)]; box((0, 1.3, .55), (.1, .4, .1), 'steel', .02); box((0, -1.25, .55), (.1, .3, .1), 'steel', .02)
    part('fill', (0, 0, .75)); bm = bmesh.new(); random.seed(4); nx, ny = 9, 13; g = []
    for j in range(ny):
        for i in range(nx): u, v = i / (nx - 1) * 2 - 1, j / (ny - 1) * 2 - 1; g.append(bm.verts.new((u * .74, v * 1.07, .75 + .68 + .30 * (1 - u * u) * (1 - v * v) + random.uniform(-.02, .02))))
    for j in range(ny - 1):
        for i in range(nx - 1): q = j * nx + i; bm.faces.new((g[q], g[q + 1], g[q + nx + 1], g[q + nx]))
    add(bm, 'sand', 0, True); [bogie(y, i) for i, y in enumerate((-.7, .7))]
def twine(P, r=.019, pitch=.13, step=.022, mat='rope'):
    """A laid rope along points: three strands that go round each other."""
    P = [Vector(p) for p in P]; L = [0]
    for a, b in zip(P, P[1:]): L.append(L[-1] + (b - a).length)
    def at(d):
        i = 0
        while i < len(P) - 2 and L[i + 1] < d: i += 1
        return P[i].lerp(P[i + 1], max(0, min(1, (d - L[i]) / max(1e-6, L[i + 1] - L[i]))))
    n = max(4, int(L[-1] / step)); up = Vector((.13, .97, .2)); fr = []
    for k in range(n + 1):
        d = L[-1] * k / n; t = (at(min(L[-1], d + .02)) - at(max(0, d - .02))).normalized(); s = (up - t * up.dot(t)).normalized(); up = s; fr.append((at(d), s, t.cross(s), d))
    for q in range(3): pipe([c + (s * cos(q * 2.0944 + d * 2 * pi / pitch) + u * sin(q * 2.0944 + d * 2 * pi / pitch)) * r * .55 for c, s, u, d in fr], r * .62, mat, 8)
def knot(at, r=.019, mat='rope'):
    c = Vector(at); twine([c + Vector((cos(t) * r * 1.9, sin(t) * r * 1.9, (k / 26 - .5) * r * 3.4)) for k in range(27) for t in [k * 2 * pi * 2 / 26]], r * .95, .10, .016, mat)
def chunk(at, r, mat='rock', seed=0, sq=1.0):
    """A broken stone."""
    q = random.Random(seed); bm = bmesh.new(); [bm.verts.new((Vector((q.gauss(0, 1), q.gauss(0, 1), q.gauss(0, 1) * .8)).normalized() * r * q.uniform(.75, 1.1)) * 1.0) for _ in range(15)]; bmesh.ops.convex_hull(bm, input=bm.verts); [bm.verts.remove(v) for v in [v for v in bm.verts if not v.link_faces]]
    for v in bm.verts: v.co.z *= sq; v.co += Vector(at)
    add(bm, mat, min(.035, r * .12))
def plate(at, r, h, yaw, tip, seed):
    """A flat piece of layered rock with broken sides."""
    q = random.Random(seed * 7 + 1); n = q.choice((6, 7, 8)); M = Matrix.Translation(at) @ Euler((0, 0, yaw)).to_matrix().to_4x4() @ Euler((0, tip, 0)).to_matrix().to_4x4(); P = [(r * q.uniform(.72, 1.12) * cos(k * 2 * pi / n + q.uniform(-.2, .2)), r * 1.25 * q.uniform(.72, 1.12) * sin(k * 2 * pi / n + q.uniform(-.2, .2))) for k in range(n)]; bm = bmesh.new(); g = []
    for f, z in ((.90, -h / 2), (1.02, -h * .18), (.95, -h * .10), (1.0, h * .30), (.93, h / 2)): g.append([bm.verts.new(M @ Vector((x * f * q.uniform(.97, 1.03), y * f * q.uniform(.97, 1.03), z + q.uniform(-.1, .1) * h))) for x, y in P])
    for A, B in zip(g, g[1:]): [bm.faces.new((A[i], A[(i + 1) % n], B[(i + 1) % n], B[i])) for i in range(n)]
    bm.faces.new(g[0][::-1]); bm.faces.new(g[-1]); add(bm, 'rock', .018)
def nz(a, z, s=0): return (sin(a * 3 + s + z * 1.7) * .5 + sin(a * 7 + 1.3 * s + z * 3.1) * .28 + sin(a * 13 - s * 2 + z * 7.3) * .22)
@model
def cavemouth():
    """A hole the roof of a cave has fallen into: broken layers of rock, a throat that goes down into the dark, a post with a rope."""
    part('body'); random.seed(9); N = 84
    prof = [(3.3, -.75, .10, .10), (2.85, -.22, .16, .13), (2.45, .03, .16, .12), (2.12, .20, .13, .12), (1.86, .29, .11, .09), (1.66, .27, .10, .08), (1.52, .14, .10, .06), (1.45, -.10, .12, .05), (1.47, -.32, .13, .05), (1.30, -.40, .13, .05), (1.28, -.72, .13, .06), (1.46, -.82, .14, .06), (1.44, -1.35, .16, .06), (1.24, -1.45, .15, .06), (1.22, -1.95, .14, .06), (1.42, -2.08, .18, .06), (1.46, -2.9, .2, .06), (1.34, -3.05, .2, .06), (1.5, -4.0, .24, .06), (1.75, -5.2, .25, .06), (1.9, -6.6, .2, .05)]
    bm = bmesh.new(); g = []
    for j, (r, z, nr, n2) in enumerate(prof):
        row = []
        for k in range(N):
            a = k * 2 * pi / N; st = 0 if z > .1 else 1; v = nz(a, z * .35, 2.0); q = round(v * 4) / 4 * .6 + v * .4; rr = r + nr * 1.35 * q + .05 * nz(a * 2, z, 5); zz = z + n2 * 1.5 * (round(nz(a, 0, 7.0) * 3) / 3 * .7 + nz(a, 0, 7.0) * .3) * (1 if z > -.6 else .6); row.append(bm.verts.new((rr * cos(a), rr * sin(a), zz)))
        g.append(row)
    for A, B in zip(g, g[1:]):
        for q in range(N): bm.faces.new((A[q], B[q], B[(q + 1) % N], A[(q + 1) % N]))
    # the ring is open at the bottom: recalc would turn it round, so the way the faces look is set by hand
    inward(add(bm, 'rock', 0, True)); box((0, 0, -6.5), (5, 5, .2), 'hole', .001)
    for k in range(26):   # the topmost layer has broken into plates that lie loose round the edge
        a = k * 2 * pi / 26 * 2 + random.uniform(-.10, .10) + (.12 if k >= 13 else 0); ring = k >= 13; r = (1.74 if ring else 2.22) + random.uniform(-.07, .08); w_ = random.uniform(.30, .44) if ring else random.uniform(.36, .58)
        if ring and abs(a % (2 * pi) - pi / 2) < .30: continue
        plate((r * cos(a), r * sin(a), (.30 if ring else .20) + random.uniform(-.05, .05)), w_, random.uniform(.13, .24), a + random.uniform(-.5, .5), random.uniform(-.16, .10), k)
    for k in range(20):
        a = random.uniform(0, 2 * pi); r = random.uniform(1.95, 2.9); s = random.choice((.10, .13, .17, .22, .30, .38)); chunk((r * cos(a), r * sin(a), .22 - (r - 1.95) * .33 + s * .25), s, 'rock', k + 3, .75)
    for a, r, z, s in ((.5, 1.42, -.42, .22), (2.5, 1.38, -.80, .26), (3.9, 1.36, -1.45, .24), (5.4, 1.45, -.45, .18)): chunk((r * cos(a), r * sin(a), z), s, 'rock', int(a * 10), .6)
    # an iron stake driven into the rock, the rope made fast to it, a plank where it goes over the edge
    top = Vector((.05, 2.62, .74)); foot = Vector((-.02, 2.34, -.25)); tube(foot, top, .034, 'dark', 14); lathe([(.05, -.012), (.062, 0), (.062, .035), (.045, .05), (0, .055)], 'rust', tuple(top), (-.28, .05, 0), 14)
    ax = (top - foot).normalized(); c0 = foot + ax * .62; u = ax.cross(Vector((1, 0, 0))).normalized(); w = ax.cross(u)
    wind = [c0 + ax * (.045 * t / (2 * pi)) + (u * cos(t) + w * sin(t)) * .056 for t in [k * pi / 9 for k in range(18 * 5 + 1)]]; twine(wind, .021)
    [box((.01 * k, 1.47 + .115 * k, .385 + .017 * k), (.62 - .05 * (k % 2), .105, .045), 'wood', .010, (.14, .02 * (k - 1), .03 * (k - 1))) for k in range(4)]
    twine([c0 + Vector((.05, -.02, .0)), (.03, 2.0, .46), (.01, 1.78, .465), (0, 1.60, .455), (0, 1.47, .41), (0, 1.415, .31), (0, 1.40, .10), (0, 1.385, -.25)] + [(0.012 * sin(k * .7), 1.385 - .012 * k * 1.0, -.25 - k * .35) for k in range(1, 18)], .023)
    [knot((0.012 * sin(k * .7 * 1.6), 1.38 - .02 * k, -.30 - k * .56), .023) for k in range(0, 9)]
    twine([c0 + ax * .2 + Vector((-.05, .03, 0)), (-.18, 2.52, .22), (-.28, 2.46, .11), (-.42, 2.50, .09), (-.50, 2.62, .06), (-.40, 2.72, .03), (-.27, 2.66, .06), (-.30, 2.54, .11), (-.44, 2.56, .11)], .021)
@model
def caverope():
    """Eight metres of rope with knots, down from the edge (z 0). The game cuts it where the floor is."""
    part('body'); twine([(0, 0, .0), (0, 0, -4), (0, 0, -8)], .023, .13, .03); [knot((0, 0, -.5 - k * .56), .023) for k in range(14)]
@model
def ropeend():
    """What lies on the floor: a loose coil, and a lamp somebody left."""
    part('body'); P = [Vector((.02 * sin(t), .02 * cos(t), .5 - t * .05)) for t in [k * .5 for k in range(7)]]; P += [Vector(((.05 + .055 * t) * cos(t * 1.35 + .6), (.05 + .050 * t) * sin(t * 1.35 + .6), .035 + .018 * (1 + sin(t * 2.3)))) for t in [k * .25 for k in range(2, 23)]]; twine(P, .023)
    lathe([(.30, 0), (.27, .05), (.05, .06), (0, .06)], 'dark', (.9, 0, 0), n=20); tube((.9, 0, 0), (.9, 0, 1.6), .025, 'dark'); lamp((.9, 0, 1.58), 'lamp', .08)
@model
def fprope():
    """A piece of the rope for the hands."""
    part('body'); twine([(0, 0, -1.2), (0, 0, 1.2)], .017, .10, .02); [knot((0, 0, -1 + k * .5), .017) for k in range(5)]
@model
def find_gem():
    part('body'); random.seed(3); lathe([(0, .10), (.2, .08), (.32, -.05), (.3, -.2)], 'rock', n=12); cluster((0, 0, .02), .42, 9, 5, 'gem')
@model
def find_egg():
    part('body'); random.seed(6)
    for k in range(13): a = k * 2 * pi / 13; r = .55 + random.uniform(-.05, .06); lathe([(0, .16), (.13, .10), (.2, -.03), (.16, -.12)], 'rock', (r * cos(a), r * sin(a), .02), (random.uniform(-.3, .3), random.uniform(-.3, .3), a), 9)
    for k in range(7): a = k * .9; pipe(bend([(.62 * cos(a), .62 * sin(a), -.1), (.6 * cos(a + .15), .6 * sin(a + .15), .45), (.38 * cos(a + .3), .38 * sin(a + .3), .72)], .18), .035, 'bone')
    part('egg', (0, 0, .05)); lathe([(.0, 0), (.16, .03), (.27, .14), (.31, .30), (.28, .48), (.19, .64), (.08, .73), (0, .75)], 'egg', (0, 0, .02), n=36)
    for k in range(22): a = k * 2.4; h = .1 + .6 * (k / 22); r = .31 * math.sin(math.acos(max(-1, min(1, (h - .33) / .42)))) + .003; lathe([(0, .012), (.02 + .02 * (k % 3) / 2, 0)], 'eggspot', (r * cos(a), r * sin(a), h + .02), Vector((cos(a), sin(a), (h - .33) * 1.6)).to_track_quat('Z', 'Y').to_euler(), 10)
@model
def cavespike():
    part('body'); random.seed(8)
    for x, y, r, h in ((0, 0, .34, 1.5), (.38, .2, .2, .8), (-.3, .28, .16, .55), (.1, -.36, .14, .42)):
        n = 8; lathe([(r * (1 - t) ** .8 * (1 + .16 * sin(t * 23 + r * 40)) + .012, h * t - .15) for t in [k / n for k in range(n + 1)]], 'rock', (x, y, 0), (random.uniform(-.06, .06), random.uniform(-.06, .06), 0), 14)
@model
def caveshroom():
    part('body'); random.seed(2)
    for x, y, h, r in ((0, 0, .5, .2), (.2, .12, .32, .13), (-.17, .1, .24, .1), (.05, -.2, .18, .09), (-.12, -.14, .36, .12)):
        q = (random.uniform(-.2, .2), random.uniform(-.2, .2), 0); lathe([(.035, -.05), (.022, h * .5), (.026, h)], 'bone', (x, y, 0), q, 10); M4 = Euler(q).to_matrix() @ Vector((0, 0, h)); lathe([(.02, -.02), (r * .8, -.03), (r, -.01), (r * .8, r * .4), (r * .4, r * .62), (0, r * .68)], 'shroom', (x + M4.x, y + M4.y, M4.z), q, 20)
@model
def hat5():  # miner
    part('body'); lathe([(.205, .0), (.235, .0), (.235, .012), (.17, .03), (.165, .07), (.13, .13), (.07, .165), (0, .175)], 'paint', n=36); box((0, 0, .12), (.03, .28, .10), 'paint', .012); cyl((0, .175, .075), .045, .05, 'dark', (pi / 2, 0, 0), n=20); lathe([(.04, 0), (.036, .012), (0, .016)], 'floodlamp', (0, .2, .075), (-pi / 2, 0, 0), 20)
@model
def hat6():  # pharaoh
    part('body')
    for k in range(9): z = .13 - k * .055; w = .19 + (.02 * k if k > 1 else 0); lathe([(w - .012, z - .027), (w, z - .024), (w - (.004 if k else .03), z + .024), (w - .012 - (0 if k else .03), z + .027)], 'gold' if k % 2 == 0 else 'blue', (0, -.045 - .004 * k, 0), n=36) if k < 3 else [box((s * (.17 + .004 * k), -.03, z), (.07, .16, .05), 'gold' if k % 2 == 0 else 'blue', .012) for s in (-1, 1)]
    lathe([(.17, .14), (.12, .175), (0, .19)], 'gold', (0, -.045, 0), n=32); pipe(bend([(0, .14, .08), (0, .19, .11), (0, .20, .17), (0, .23, .20)], .03), .014, 'gold')
@model
def hat7():  # propeller
    part('body'); [prism([(0, 0), (.19 * cos(a), .19 * sin(a)), (.19 * cos(a + pi / 8), .19 * sin(a + pi / 8)), (.19 * cos(a + pi / 4), .19 * sin(a + pi / 4))], .02, ('red', 'gold', 'blue', 'green2')[k % 4], (0, 0, 0)) for k, a in enumerate([q * pi / 4 for q in range(8)])]
    for k in range(8): bm = bmesh.new(); a = k * pi / 4; g = [[bm.verts.new((.19 * cos(t) * cos(a + u * pi / 16), .19 * cos(t) * sin(a + u * pi / 16), .17 * sin(t))) for u in range(5)] for t in [q * pi / 12 for q in range(6)]]; top = bm.verts.new((0, 0, .17)); [bm.faces.new((g[i][j], g[i][j + 1], g[i + 1][j + 1], g[i + 1][j])) for i in range(5) for j in range(4)]; [bm.faces.new((g[5][j], g[5][j + 1], top)) for j in range(4)]; add(bm, ('red', 'gold', 'blue', 'green2')[k % 4], 0, True)
    cyl((0, 0, .20), .01, .07, 'steel', n=10); [box((s * .09, 0, .235), (.17, .045, .008), 'gold', .003, (s * .4, 0, 0)) for s in (-1, 1)]; lathe([(.02, 0), (0, .02)], 'red', (0, 0, .24), n=12)
@model
def hat8():  # a small worm
    part('body'); P = bend([(.16, -.02, .02), (.13, .13, .03), (-.10, .15, .04), (-.17, -.02, .06), (-.03, -.13, .08), (.06, -.02, .16), (.02, .08, .27)], .07)
    pipe(P, .042, 'bone', 16); q = P[::3]; [lathe([(.040, -.012), (.050, 0), (.040, .012)], 'leather', p, (q[i + 1] - p).to_track_quat('Z', 'Y').to_euler(), 16) for i, p in enumerate(q[:-1])]; lathe([(.045, -.02), (.056, .01), (.05, .03), (.03, .015), (0, -.01)], 'red', P[-1], (P[-1] - P[-3]).to_track_quat('Z', 'Y').to_euler(), 20)
    for k in range(9): a = k * 2 * pi / 9; o = (P[-1] - P[-3]).to_track_quat('Z', 'Y').to_matrix(); c = P[-1] + o @ Vector((.043 * cos(a), .043 * sin(a), .028)); lathe([(.008, 0), (0, .03)], 'white', c, (o @ Euler((0, 0, 0)).to_matrix()).to_euler(), 8)
@model
def hat9():  # halo
    part('body'); lathe([(.17 + .02 * cos(t), .24 + .02 * sin(t)) for t in [k * pi / 5 for k in range(11)]], 'sign', n=48); tube((0, -.17, .24), (0, -.17, .02), .006, 'steel'); lathe([(.12, .0), (.13, .015), (.12, .03)], 'gold', (0, 0, -.02), n=36)
@model
def well():
    """A round pool in a stone ring, a nodding pump beside it."""
    part('body'); box((0, 0, .06), (3.9, 3.9, .24), 'concrete', .04); random.seed(5)
    for k in range(18): a = k * 2 * pi / 18; r = 1.25; hull([(q * cos(a + d) - .35, q * sin(a + d) - .2, z) for z in (.1, .52 + random.uniform(-.04, .05)) for q, d in ((r - .2, -.165), (r + .18, -.165), (r + .18, .165), (r - .2, .165))], [(0, 1, 2, 3), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)], 'rock', .05)
    lathe([(1.12, .40), (0, .40)], 'water', (-.35, -.2, 0), n=40)
    box((1.42, .9, .5), (.6, 1.3, .7), 'paint', .06); motor((1.42, 1.45, .55), s=.7); [box((1.42 + x, .55, 1.35), (.09, .14, 1.3), 'dark', .02) for x in (-.18, .18)]; tube((1.0, -.75, .15), (1.0, -.75, .95), .10, 'steel'); pipe(bend([(1.0, -.75, .95), (1.0, -.75, 1.25), (.55, -.62, 1.28), (.35, -.55, .85)], .12), .065, 'copper'); panel((1.42, 1.56, .6), .3, .4, (0, 0, 0)); rail([(-1.85, 1.85, .2), (.9, 1.85, .2)]); lamp((1.42, .9, .9), 'cleanglow', .06)
    part('beam', (1.42, .55, 1.95)); box((1.42, 0, 1.95), (.14, 2.6, .18), 'paint', .03); hull([(1.32, -1.25, 1.75), (1.52, -1.25, 1.75), (1.52, -1.5, 1.95), (1.32, -1.5, 1.95), (1.32, -1.2, 2.2), (1.52, -1.2, 2.2)], [(0, 1, 2, 3), (0, 1, 5, 4), (1, 2, 5), (0, 3, 4), (3, 2, 5, 4)], 'dark', .02); box((1.42, 1.25, 1.95), (.34, .5, .5), 'dark', .05)
    part('splash', (.35, -.55, .4)); lathe([(.045, .85), (.05, .6), (.075, .40), (.0, .40)], 'water', (.35, -.55, 0), n=14)
def frond(a, l, rise, droop, at, w=.16, mat='leaf', n=24):
    """One palm leaf: a bent spine with narrow leaflets down both sides, folded up a little like a V, hanging at their tips."""
    g = random.Random(int(a * 1000) % 9973 + int(l * 977)); S = lambda t: Vector(at) + Vector((cos(a) * l * t, sin(a) * l * t, rise * sin(t * 1.9) - droop * t * t)); pipe([S(k / 9) for k in range(10)], .016 if l > 1 else .010, 'leafstem', 5); v = []; f = []; sd = Vector((-sin(a), cos(a), 0))
    for i in range(1, n + 1):
        t = .10 + .90 * i / n; q = S(t); d = (S(min(1, t + .02)) - S(t - .02)).normalized(); up = sd.cross(d).normalized(); up = -up if up.z < 0 else up; ln = w * l * (.55 + 1.5 * sin(min(1, t * 1.05) * 2.75) ** .8 if t < .97 else .55)
        for s in (-1, 1):
            if g.random() < .04: continue
            k = ln * g.uniform(.85, 1.12); dr = (sd * s * g.uniform(.78, .95) + d * g.uniform(.50, .75) + up * .30).normalized(); m = q + dr * k * .5; tip = m + (dr - Vector((0, 0, g.uniform(.5, .95)))).normalized() * k * .55; wd = d * l * .0125; b = len(v); v += [q - wd * .6, q + wd * .6, m + wd, m - wd, tip]; f += [(b, b + 1, b + 2, b + 3), (b + 3, b + 2, b + 4)]
    leaf(v, f, mat)
def leaf(v, f, mat='leaf'):
    bm = bmesh.new(); g = [bm.verts.new(p) for p in v]; [bm.faces.new([g[i] for i in q]) for q in f]; g2 = [bm.verts.new(Vector(p) - Vector((0, 0, .004))) for p in v]; [bm.faces.new([g2[i] for i in reversed(q)]) for q in f]; add(bm, mat, 0, True)
def palmtree(x, y, h, lean, seed, dates=True):
    r = random.Random(seed); P = bend([(x, y, 0), (x + lean * .25, y, h * .4), (x + lean, y, h)], .9); n = len(P); t = P[-1]
    # the trunk: the stumps of old leaves lie over each other in rings
    def at(u): i = min(n - 2, int(u * (n - 1))); k = u * (n - 1) - i; return Vector(P[i]).lerp(Vector(P[i + 1]), k)
    pipe(P, .105, 'trunk', 10); R = int(h / .115)
    for i in range(R):
        u = i / R; c = at(u); c2 = at(min(1, u + .035)); rr = .150 - .035 * u + .05 * max(0, .12 - u) * 8
        for k in range(7): a = (k + (i % 2) * .5) * 2 * pi / 7 + r.uniform(-.08, .08); o = Vector((cos(a), sin(a), 0)); e = Vector((-sin(a), cos(a), 0)) * rr * .47; hull([tuple(c + o * rr * .55 - e), tuple(c + o * rr * .55 + e), tuple(c2 + o * (rr + .018) + e * .55), tuple(c2 + o * (rr + .018) - e * .55), tuple(c2 + o * rr * .6)], [(0, 1, 2, 3), (3, 2, 4), (0, 3, 4), (1, 4, 2)], 'trunk', 0)
    for k in range(20): frond(k * 2.4 + r.random() * .3, r.uniform(1.55, 2.05), r.uniform(.35, 1.05) * (1.25 - k / 20), r.uniform(.5, 1.0) + k * .035, t)
    for k in range(8): frond(k * .785 + r.random() * .5, r.uniform(1.1, 1.5), r.uniform(-.25, .0), r.uniform(.9, 1.3), tuple(Vector(t) - Vector((0, 0, .10))), .11, 'drygrass', 14)
    if dates:
        for k in range(4): a = k * 1.57 + .5; c = t + Vector((cos(a) * .32, sin(a) * .32, -.32)); tube(t, c, .015, 'leafstem', 5); [lathe([(0, -.05), (.03, -.02), (.03, .02), (0, .05)], 'date', c + Vector((r.uniform(-.09, .09), r.uniform(-.09, .09), r.uniform(-.22, .06))), n=6) for q in range(14)]
@model
def palm(): part('body'); palmtree(0, 0, 3.4, .45, 3)
def tuft(x, y, z, h, seed, mat='leaf'):
    r = random.Random(seed); v = []; f = []
    for k in range(9): a = r.random() * 6.28; w = h * .042; o = Vector((x + r.uniform(-.05, .05), y + r.uniform(-.05, .05), z)); s = Vector((-sin(a), cos(a), 0)) * w; t = Vector((cos(a), sin(a), 0)) * h * r.uniform(.25, .8); b = len(v); v += [o - s, o + s, o + t * .45 + s * .8 + Vector((0, 0, h * .65)), o + t * .45 - s * .8 + Vector((0, 0, h * .65)), o + t + Vector((0, 0, h * r.uniform(.85, 1.1)))]; f += [(b, b + 1, b + 2, b + 3), (b + 3, b + 2, b + 4)]
    leaf(v, f, mat)
@model
def grasstuft():
    part('body'); [tuft(.13 * cos(k * 2.4) * (k ** .5), .13 * sin(k * 2.4) * (k ** .5), 0, .20 + .07 * (k % 3), k) for k in range(15)]
def rockish(at, r, mat, seed, flat=.7, sub=3, cuts=11):
    """A broken stone: a ball with planes cut off it, then roughened."""
    from mathutils import noise; g = random.Random(seed); bm = bmesh.new(); bmesh.ops.create_icosphere(bm, subdivisions=sub, radius=1); P = []
    for k in range(cuts): v = Vector((g.gauss(0, 1), g.gauss(0, 1), g.gauss(0, .8))).normalized(); P.append((v, g.uniform(.62, .86)))
    for v in bm.verts:
        c = v.co.copy()
        for n, d in P: e = c.dot(n) - d; c -= n * max(0, e) * .97
        q = c.normalized(); v.co = Vector(((c.x + .05 * noise.noise(c * 4 + Vector((seed, 0, 0)))) * r, (c.y * (.72 + .2 * (seed % 3) / 2) + .05 * noise.noise(c * 4 + Vector((0, seed, 3)))) * r, (c.z * flat + .05 * noise.noise(c * 5 + Vector((0, 0, seed)))) * r))
    place(bm, at); return add(bm, mat, 0, True)
for _k in range(4):
    def _f(k=_k): part('body'); rockish((0, 0, .10), .5, 'boulder', 11 + k * 7, .62 + .06 * k, 3 if k < 2 else 4, 9 + k * 2)
    _f.__name__ = 'stone%d' % (_k + 1); model(_f)
# ---------------- the ten hidden places (0.18). Their ground is z = 0, about 1.4 m below the sand
def spoked(at, r, mat, rot=(0, pi / 2, 0), n=12):
    lathe([(r - .06, -.035), (r, -.035), (r, .035), (r - .06, .035), (r - .06, -.035)], mat, at, rot, 40); lathe([(r, -.03), (r + .012, -.03), (r + .012, .03), (r, .03)], 'rust', at, rot, 40); M3 = Euler(rot).to_matrix(); c = Vector(at); cyl(at, .075, .20, mat, rot, n=16, bevel=.01)
    for k in range(n): e = M3 @ Vector((cos(k * 2 * pi / n), sin(k * 2 * pi / n), 0)); tube(tuple(c + e * .06), tuple(c + e * (r - .04)), .016, mat, 8)
@model
def secret0():
    """A merchant's cart, one wheel gone, with jars and sacks."""
    part('body'); [box((x, 0, .58), (.19, 1.9, .045), 'wood', .008) for x in (-.5, -.3, -.1, .1, .3, .5)]; [box((s * .62, 0, .76), (.04, 1.9, .30), 'wood', .008) for s in (-1, 1)]; box((0, -.95, .76), (1.24, .04, .30), 'wood', .008); [box((s * .5, 0, .52), (.08, 2.0, .09), 'drywood', .01) for s in (-1, 1)]; cyl((0, -.2, .50), .04, 1.6, 'rust', (0, pi / 2, 0), n=12); spoked((.76, -.2, .50), .50, 'wood'); spoked((-1.25, .3, .10), .50, 'wood', (.18, .1, 0)); [tube((s * .45, .95, .56), (s * .30, 2.3, .22), .035, 'wood', 10) for s in (-1, 1)]
    for x, y, r in ((-.32, -.60, .20), (.12, -.62, .22), (-.25, -.1, .19)): lathe([(0, 0), (r * .6, 0), (r, r * .8), (r * .95, r * 1.6), (r * .5, r * 2.1), (r * .55, r * 2.3), (r * .42, r * 2.3), (r * .36, r * 1.9)], 'tomb', (x, y, .61), n=26)
    drape([((.32, .1, .74), (.28, .55, .72), .17, .16)], 'canvas', .014, .014, .08); drape([((-.2, .5, .72), (-.35, .62, .74), .15, .15)], 'hide', .014, .014, .08); [tube((x, -.95, .9), (x * 1.02, -.9, 1.5), .022, 'wood', 8) for x in (-.6, .6)]; drape([((-.6, -.9, 1.45), (.6, -.9, 1.45), .05, .05), ((-.55, -.80, 1.36), (.3, -.70, 1.25), .05, .04)], 'rug', .014, .02, .10)
@model
def secret1():
    """The postman's motorcycle, on its side stand, with two bags."""
    part('body'); W = [(0, -.72, .34), (0, .72, .34)]
    for c in W: lathe([(.24, -.05), (.33, -.05), (.345, -.02), (.345, .02), (.33, .05), (.24, .05)], 'rubber', c, (0, pi / 2, 0), 36); lathe([(.21, -.02), (.25, -.03), (.25, .03), (.21, .02), (.21, -.02)], 'steel', c, (0, pi / 2, 0), 32); cyl(c, .05, .14, 'steel', (0, pi / 2, 0), n=16); [tube((c[0], c[1] + .05 * cos(k * .7), c[2] + .05 * sin(k * .7)), (c[0], c[1] + .22 * cos(k * .7 + .3), c[2] + .22 * sin(k * .7 + .3)), .004, 'steel', 5) for k in range(18)]
    [pipe(bend([(s * .07, -.72, .34), (s * .06, -.25, .36), (0, .30, .42), (0, .42, .86)], .1), .018, 'dark', 10) for s in (-1, 1)]; [tube((s * .07, .72, .34), (s * .06, .44, 1.00), .020, 'steel', 10) for s in (-1, 1)]; pipe(bend([(-.36, .20, 1.02), (-.18, .36, 1.06), (.18, .36, 1.06), (.36, .20, 1.02)], .08), .013, 'steel', 10); [tube((s * .27, .28, 1.04), (s * .39, .18, 1.015), .020, 'rubber', 10) for s in (-1, 1)]
    flesh([((0, -.02, .78), (0, .30, .84), .10, .13)], 'red', .008); flesh([((0, -.58, .80), (0, -.18, .78), .10, .085)], 'leather', .008); cyl((0, .0, .46), .13, .22, 'steel', (0, pi / 2, 0), n=24, bevel=.02); [cyl((0, .10 + .01 * k, .56 + .028 * k), .085, .014, 'steel', (.25, 0, 0), n=20) for k in range(7)]; pipe(bend([(.10, .12, .62), (.15, .26, .45), (.15, -.1, .30), (.15, -.85, .32)], .1), .024, 'copper', 12); lathe([(0, -.07), (.07, -.05), (.095, .02), (.10, .05), (.09, .055)], 'steel', (0, .56, .93), (-pi / 2, 0, 0), 26); lathe([(.09, 0), (.05, .02), (0, .025)], 'glass', (0, .615, .93), (-pi / 2, 0, 0), 24)
    [(box((s * .22, -.60, .58), (.15, .42, .34), 'hide', .035), box((s * .235, -.60, .68), (.16, .44, .16), 'leather', .03), box((s * .325, -.60, .60), (.012, .05, .07), 'gold', .004)) for s in (-1, 1)]; [lathe([(.36, -.07), (.385, -.06), (.395, 0), (.385, .06), (.36, .07)], 'red', c, (0, pi / 2, 0), 40) for c in ()]; [box((.03 + .06 * k, -.30 + .13 * k, .02 + .006 * k), (.22, .14, .006), 'paper', .001, (0, .05, k * .9)) for k in range(4)]; tube((-.06, -.05, .35), (-.32, -.10, .02), .014, 'steel', 8)
@model
def secret2():
    """A little shrine of the worms: three steps, two pillars, a stone worm with a gold ring."""
    part('body'); [box((0, 0, .07 + .14 * k), (2.0 - .42 * k, 1.7 - .42 * k, .15), 'stone', .02) for k in range(3)]; [(lathe([(.15, 0), (.15, .06), (.11, .09), (.105, .90), (.12, .93), (.16, .99), (.16, 1.05)], 'stone', (s * .72, .28, .28), n=22)) for s in (-1, 1)]; box((0, .28, 1.40), (1.95, .42, .16), 'stone', .03); hull([(-1.0, .05, 1.48), (1.0, .05, 1.48), (1.0, .51, 1.48), (-1.0, .51, 1.48), (-.05, .05, 1.80), (.05, .05, 1.80), (.05, .51, 1.80), (-.05, .51, 1.80)], [(0, 1, 2, 3), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)], 'stone', .02)
    P = bend([(-.30, .25, .43), (-.28, .22, .62), (.25, .22, .62), (.26, .20, .92), (.02, .05, 1.10), (.0, -.22, 1.02)], .16); [lathe([(.10, -.030), (.118, 0), (.10, .030)], 'stone', tuple(P[k]), (Vector(P[min(k + 1, len(P) - 1)]) - Vector(P[max(k - 1, 0)])).to_track_quat('Z', 'Y').to_euler(), 20) for k in range(0, len(P), 1)]; pipe(P, .100, 'stone', 18); lathe([(.11, -.02), (.135, -.015), (.135, .015), (.11, .02)], 'gold', (0, -.20, 1.03), (pi / 2 + .3, 0, 0), 30); [lathe([(0, 0), (.09, .0), (.12, .05), (.10, .05), (.05, .02)], 'copper', (x, -.45, .43), n=22) for x in (-.4, 0, .4)]; [cyl((x, -.45, .49), .018, .09, 'wrap', n=10) for x in (-.4, 0, .4)]
@model
def secret3():
    """What smugglers left: chests, one of them open, barrels and a net over it all."""
    part('body')
    for x, y, r, op in ((-.5, 0, .1, 1), (.55, .25, -.3, 0)):
        c, s = cos(r), sin(r); T = lambda a, b, z: (x + a * c - b * s, y + a * s + b * c, z); box(T(0, 0, .24), (.95, .58, .46), 'wood', .02, (0, 0, r)); [box(T(k * .40, 0, .245), (.06, .60, .48), 'rust', .01, (0, 0, r)) for k in (-1, 1)]; box(T(0, -.30, .34), (.13, .03, .15), 'gold', .01, (0, 0, r))
        if op: box(T(0, .42, .72), (.95, .10, .56), 'wood', .03, (-.35, 0, r)); [lathe([(0, 0), (.032, 0), (.032, .006), (0, .007)], 'gold', T(-.38 + .076 * (k % 11), -.20 + .05 * (k // 11) + .012 * (k % 3), .47 + .02 * ((k * 7) % 5) * .5), (.3 * sin(k), .3 * cos(k * 2), 0), 12) for k in range(88)]; lathe([(0, 0), (.05, 0), (.012, .03), (.012, .10), (.06, .16), (.055, .22), (.045, .22), (.04, .16)], 'gold', T(.2, .05, .49), (.4, .5, 0), 20)
        else: lathe([(.29, -.47), (.29, .47)], 'wood', T(0, 0, .46), (0, pi / 2, r), 24); [lathe([(.295, -.03), (.305, -.03), (.305, .03), (.295, .03)], 'rust', T(k * .40, 0, .46), (0, pi / 2, r), 24) for k in (-1, 1)]
    for x, y, z, ro in ((-.2, .95, .36, (0, 0, 0)), (-1.25, .75, .27, (pi / 2, 0, .6))): lathe([(0, -.36), (.22, -.36), (.27, -.12), (.27, .12), (.22, .36), (0, .36)], 'wood', (x, y, z), ro, 26); [lathe([(q - .002, -.02), (q + .01, -.02), (q + .01, .02), (q - .002, .02)], 'rust', tuple(Vector((x, y, z)) + Euler(ro).to_matrix() @ Vector((0, 0, h))), ro, 26) for q, h in ((.247, -.24), (.247, .24), (.272, 0))]
    drape([((.3, .2, .80), (.9, .5, .74), .10, .10), ((.5, .55, .55), (1.05, .60, .30), .09, .07)], 'canvas', .014, .03, .10); tube((.95, -.45, .02), (.1, -.75, .10), .02, 'wood', 8); lathe([(0, 0), (.02, 0), (.10, .17), (.02, .36), (0, .38)], 'steel', (.12, -.74, .11), (0, -pi / 2 - .1, -.34), 6)
@model
def secret4():
    """An upright piano."""
    part('body'); box((0, .12, .66), (1.45, .52, 1.20), 'leather', .02); box((0, .12, 1.28), (1.52, .60, .05), 'wood', .015); box((0, -.26, .64), (1.45, .34, .10), 'wood', .012); box((0, -.27, .72), (1.28, .22, .025), 'white', .003); ks = 36; [box((-.62 + 1.24 * k / ks, -.375, .722), (.0025, .012, .03), 'dark', 0) for k in range(ks)]; [box((-.62 + 1.24 * (k + .98) / ks, -.225, .742), (.019, .13, .028), 'dark', .003) for k in range(ks) if k % 7 in (0, 1, 3, 4, 5)]
    [box((s * .70, -.27, .70), (.07, .32, .16), 'wood', .015) for s in (-1, 1)]; [lathe([(.05, 0), (.05, .05), (.035, .08), (.045, .30), (.03, .50), (.05, .58)], 'wood', (s * .66, -.36, .02), n=18) for s in (-1, 1)]; box((0, -.15, .98), (.62, .02, .26), 'wood', .006, (-.2, 0, 0)); [box((x, -.175, .99), (.20, .006, .25), 'paper', .001, (-.2, 0, a)) for x, a in ((-.11, .02), (.11, -.03))]; [box((s * .36, -.15, 1.02), (.40, .012, .28), 'rug', .004) for s in ()]; [(cyl((s * .48, -.20, 1.05), .012, .08, 'gold', n=10), lathe([(0, 0), (.03, 0), (.035, .01), (.012, .015)], 'gold', (s * .48, -.24, 1.05), n=16), cyl((s * .48, -.24, 1.12), .011, .12, 'canvas', n=10)) for s in (-1, 1)]; [box((x, -.12, .10), (.05, .16, .02), 'gold', .006) for x in (-.1, 0, .1)]
    cyl((.1, -.95, .48), .19, .08, 'leather', n=28, bevel=.02); cyl((.1, -.95, .28), .025, .36, 'wood', n=12); [tube((.1, -.95, .14), (.1 + .24 * cos(k * 2.09), -.95 + .24 * sin(k * 2.09), .02), .018, 'wood', 8) for k in range(3)]
@model
def secret5():
    """A telephone box, sunk crooked in the sand."""
    part('body'); H = 2.05; [box((x * .42, y * .42, H / 2), (.09, .09, H), 'red', .012) for x in (-1, 1) for y in (-1, 1)]; box((0, 0, .06), (.95, .95, .12), 'red', .015); box((0, 0, H + .02), (1.0, 1.0, .16), 'red', .02); lathe([(.56, 0), (.44, .09), (.2, .15), (0, .17)], 'red', (0, 0, H + .09), (0, 0, pi / 4), 4)
    for a in range(4):
        c, s = round(cos(a * pi / 2)), round(sin(a * pi / 2)); R = lambda u, d: (u * c - d * s, u * s + d * c); box((*R(0, -.43), 1.92), (.70, .03, .13), 'white', .004, (0, 0, a * pi / 2)); [box((*R(0, -.42), z), (.76, .035, .035), 'red', .004, (0, 0, a * pi / 2)) for z in (.42, .78, 1.14, 1.50, 1.82)]; [box((*R(u, -.42), 1.12), (.03, .035, 1.40), 'red', .004, (0, 0, a * pi / 2)) for u in (-.2, .2)]; box((*R(0, -.41), .27), (.76, .03, .30), 'red', .004, (0, 0, a * pi / 2)); box((*R(0, -.405), 1.12), (.74, .008, 1.42), 'glass', 0, (0, 0, a * pi / 2)) if a != 1 else None
    box((0, .30, 1.25), (.30, .16, .44), 'dark', .02); lathe([(.085, 0), (.085, .02), (.03, .03), (0, .03)], 'steel', (0, .215, 1.26), (pi / 2, 0, 0), 24); flesh([((-.11, .19, 1.52), (.11, .19, 1.52), .020, .020), ((-.12, .17, 1.50), (-.12, .15, 1.50), .036, .038), ((.12, .17, 1.50), (.12, .15, 1.50), .036, .038)], 'dark', .006); pipe(bend([(-.12, .17, 1.46), (-.17, .16, 1.10), (-.08, .22, .98)], .06), .009, 'steel', 8); box((.02, .28, .86), (.36, .22, .025), 'wood', .005); box((.0, .27, .90), (.22, .16, .05), 'paper', .006, (0, 0, .2))
@model
def secret6():
    """A stargazer's telescope on three legs, a box of maps, a folding chair."""
    part('body'); c = Vector((0, 0, 1.12)); d = Vector((0, .72, .70)).normalized(); q = d.to_track_quat('Z', 'Y').to_euler(); [tube(tuple(c), (.62 * cos(k * 2.09 + .5), .62 * sin(k * 2.09 + .5), 0), .026, 'wood', 10) for k in range(3)]; [tube(tuple(c * .45 + Vector((.34 * cos(k * 2.09 + .5), .34 * sin(k * 2.09 + .5), 0))), tuple(c * .45 + Vector((.34 * cos(k * 2.09 + 2.59), .34 * sin(k * 2.09 + 2.59), 0))), .008, 'gold', 6) for k in range(3)]
    lathe([(.05, -.62), (.05, -.55), (.036, -.54), (.036, -.44), (.062, -.42), (.062, .0), (.066, .01), (.066, .05), (.082, .06), (.082, .66), (.094, .67), (.094, .76), (.084, .76)], 'copper', tuple(c + Vector((0, 0, .10))), q, 28); [lathe([(r, -.012), (r + .008, 0), (r, .012)], 'gold', tuple(c + Vector((0, 0, .10)) + d * z), q, 28) for r, z in ((.062, -.36), (.062, -.1), (.082, .12), (.082, .6))]; lathe([(.082, 0), (.05, .015), (0, .02)], 'glass', tuple(c + Vector((0, 0, .10)) + d * .73), q, 24); flesh([(tuple(c), tuple(c + Vector((0, 0, .08))), .05, .06)], 'gold', .008); tube(tuple(c + Vector((.10, -.15, .06))), tuple(c + Vector((.10, .15, .32))), .014, 'gold', 10)
    box((.95, -.35, .22), (.62, .44, .42), 'leather', .03); [box((.95 + s * .22, -.35, .22), (.05, .46, .44), 'hide', .01) for s in (-1, 1)]; [lathe([(.0, 0), (.03, 0), (.03, .55), (.0, .55)], 'paper', (.78 + .1 * k, -.62, .47 + .02 * k), (-pi / 2 + .1, 0, .2 * k), 14) for k in range(4)]; box((-.2, -.98, .43), (.46, .42, .03), 'rug', .01); [tube((-.2 + s * .22, -1.18, .0), (-.2 + s * .22, -.78, .44), .016, 'wood', 8) for s in (-1, 1)]; [tube((-.2 + s * .22, -.78, .0), (-.2 + s * .22, -1.24, .92), .016, 'wood', 8) for s in (-1, 1)]; box((-.2, -1.20, .80), (.46, .03, .20), 'rug', .008, (.45, 0, 0))
@model
def secret7():
    """A rowing boat with both oars, a fishing rod and a life ring. Two hundred kilometres from the sea."""
    part('body'); n = 13; R = []
    for i in range(n):
        t = i / (n - 1) * 2 - 1; w = .62 * (1 - abs(t) ** 2.6) ** .7 + .015; y = t * 1.55; keel = .06 + .34 * abs(t) ** 3; top = .56 + .14 * t * t; R.append([(w * sin(a) if abs(a) < 1.45 else w * (1 if a > 0 else -1), y, keel + (top - keel) * (1 - cos(a)) ** .8) for a in [(-1.5708 + pi * k / 12) for k in range(13)]])
    bm = bmesh.new(); V = [[[bm.verts.new((p[0] * (1 - th * 1.3), p[1] * (1 - th * .6), p[2] + th * (1 if 0 < k < 12 else 0))) for k, p in enumerate(q)] for q in R] for th in (0, .03)]   # one closed skin, or a side would be seen through
    for a in range(2): [bm.faces.new((V[a][i][k], V[a][i + 1][k], V[a][i + 1][k + 1], V[a][i][k + 1])[::1 if a else -1]) for i in range(n - 1) for k in range(12)]
    [bm.faces.new((V[0][i][k], V[0][i + 1][k], V[1][i + 1][k], V[1][i][k])) for i in range(n - 1) for k in (0, 12)]; [bm.faces.new((V[0][i][k], V[0][i][k + 1], V[1][i][k + 1], V[1][i][k])) for i in (0, n - 1) for k in range(12)]; bmesh.ops.recalc_face_normals(bm, faces=bm.faces); add(bm, 'white', 0, True)
    [pipe([(q[k][0], q[k][1], q[k][2] + .01) for q in R], .026, 'blue' if 0 else 'wood', 8) for k in (0, 12)]; [box((0, y, .42), (w, .24, .035), 'wood', .008) for y, w in ((-.75, .92), (0, 1.14), (.75, .92))]; [(tube((s * .30, -.9, .50), (s * .78, .95, .66), .020, 'wood', 10), box((s * .83, 1.17, .68), (.13, .46, .016), 'white', .006, (.08, s * .1, -s * .25))) for s in (-1, 1)]
    lathe([(.20 + .06 * cos(k * pi / 6), .06 * sin(k * pi / 6)) for k in range(13)], 'white', (.0, -.95, .56), (.5, .3, 0), 28); [lathe([(.20 + .064 * cos(k * pi / 6), .064 * sin(k * pi / 6)) for k in range(13)], 'red', (.0, -.95, .56), (.5, .3, 0), 28)] if 0 else None; pipe(bend([(.1, -.2, .46), (.25, .9, .95), (.32, 1.7, 1.25)], .3), .008, 'drywood', 8); lathe([(.09, 0), (.12, .22), (.125, .23)], 'steel', (-.25, .35, .14), n=24)
@model
def secret8():
    """A digging robot of the old days, asleep with a spoon in its hand."""
    part('body'); box((0, 0, .58), (.62, .46, .60), 'green', .05); box((0, -.235, .62), (.40, .02, .30), 'dark', .01); [cyl((x, -.25, .70), .035, .02, m, (pi / 2, 0, 0), n=18) for x, m in ((-.12, 'red'), (0, 'gold'), (.12, 'steel'))]; box((0, -.25, .55), (.26, .012, .09), 'steel', .004); box((0, -.02, 1.08), (.50, .40, .36), 'green', .06, (.16, 0, .1)); cyl((0, 0, .90), .09, .10, 'steel', n=18); [(lathe([(0, -.0), (.075, 0), (.08, .03), (.06, .045)], 'steel', (x, -.215, 1.10), (pi / 2 + .16, 0, 0), 24), lathe([(.058, .03), (.03, .045), (0, .05)], 'glassdark', (x, -.215, 1.10), (pi / 2 + .16, 0, 0), 20)) for x in (-.11, .11)]; box((0, -.225, .985), (.20, .02, .035), 'dark', .004, (.16, 0, 0)); tube((.16, .05, 1.24), (.20, .08, 1.46), .008, 'steel', 6); lathe([(0, -.02), (.02, 0), (0, .02)], 'red', (.20, .08, 1.47), n=12)
    for s in (-1, 1): pipe(bend([(s * .33, 0, .78), (s * .50, -.05, .74), (s * .52, -.28, .46), (s * .42, -.52, .34)], .10), .045, 'dark', 12); [lathe([(.046, -.008), (.055, 0), (.046, .008)], 'steel', tuple(Vector((s * .50, -.05, .74)).lerp(Vector((s * .52, -.28, .46)), k / 6)), (-.7, 0, 0), 16) for k in range(7)]; cyl((s * .42, -.55, .33), .06, .09, 'steel', (pi / 2, 0, 0), n=16); [tube((s * .42 + k * .035, -.58, .33), (s * .42 + k * .045, -.68, .31), .014, 'steel', 8) for k in (-1, 0, 1)]
    for s in (-1, 1): box((s * .22, -.20, .14), (.20, .90, .24), 'dark', .10); [cyl((s * .325, -.52 + .32 * k, .14), .085, .03, 'steel', (0, pi / 2, 0), n=20) for k in range(3)]
    tube((.42, -.66, .32), (.36, -1.00, .40), .012, 'steel', 8); flesh([((.355, -1.03, .40), (.345, -1.09, .41), .035, .028)], 'steel', .006)
@model
def secret9():
    """The golden spoon of the first baron, on a stone, with his hat beside it."""
    part('body'); [lathe([(0, 0), (r, 0), (r, h), (r - .03, h + .03), (0, h + .03)], 'stone', (0, 0, z), n=n) for r, h, z, n in ((.85, .16, 0, 8), (.62, .14, .19, 8), (.30, .55, .36, 8), (.40, .08, .94, 8))]; [lathe([(.303, 0), (.315, .01), (.315, .04), (.303, .05)], 'gold', (0, 0, z), n=8) for z in (.42, .84)]; box((0, -.29, .66), (.30, .03, .18), 'gold', .006)
    pipe(bend([(0, .02, 1.05), (0, .015, 1.30), (0, -.01, 1.46)], .1), .019, 'gold', 12); lathe([(0, 0), (.05, .0), (.055, .02), (.03, .035)], 'gold', (0, .02, 1.03), n=24); flesh([((0, -.012, 1.49), (0, -.018, 1.60), .040, .072), ((0, -.018, 1.60), (0, -.016, 1.66), .072, .055)], 'gold', .007); lathe([(0, .16), (.12, .15), (.145, .10), (.15, .03), (.16, .02), (.30, .035), (.305, .028), (.16, 0)], 'leather', (.55, -.42, .17), (.12, .2, 0), 34); lathe([(.152, .025), (.156, .03), (.153, .06), (.149, .06)], 'red', (.55, -.42, .17), (.12, .2, 0), 34); [rockish((.95 * cos(k * 1.05), .95 * sin(k * 1.05), .05), .13, 'stone', 60 + k, .7, 2, 8) for k in range(6)]
@model
def dryshrub():
    """A dead thorn bush: thin grey twigs."""
    part('body'); g = random.Random(8)
    def twig(a, d, L, r, n):
        b = a + d * L; tube(tuple(a), tuple(b), r, 'drywood', 5)
        if n: [twig(a + d * L * g.uniform(.45, 1), (d + Vector((g.gauss(0, .55), g.gauss(0, .55), g.uniform(-.1, .35)))).normalized(), L * g.uniform(.5, .8), r * .62, n - 1) for _ in range(3)]
    for k in range(7): e = k * .9 + g.random() * .4; twig(Vector((.02 * cos(e), .02 * sin(e), 0)), Vector((cos(e), sin(e), g.uniform(.5, 1.5))).normalized(), .20, .0065, 2)
@model
def drytuft():
    part('body'); [tuft(.10 * cos(k * 2.4) * (k ** .5), .10 * sin(k * 2.4) * (k ** .5), 0, .24 + .09 * (k % 3), k + 40, 'drygrass') for k in range(9)]
@model
def bush():
    part('body'); r = random.Random(3)
    for k in range(9): a = k * 2.4; frond(a, .55 + .2 * r.random(), .45, .25, (cos(a) * .05, sin(a) * .05, .02), .30)
    [lathe([(0, 0), (.035, .02), (.05, .05), (.02, .06), (0, .05)], 'flower', (.32 * cos(k * 1.7), .32 * sin(k * 1.7), .42 + .06 * (k % 3)), n=8) for k in range(7)]
@model
def dates():
    part('body'); r = random.Random(2)
    for k in range(34): a = r.random() * 6.28; d = r.random() ** .5 * .17; lathe([(0, -.055), (.03, -.035), (.036, 0), (.03, .035), (0, .055)], 'date', (d * cos(a), d * sin(a), .035 + .10 * (1 - (d / .17) ** 2) * r.random()), (pi / 2 + r.uniform(-.4, .4), 0, r.random() * 6.28), 8)
@model
def robothub():
    part('body'); box((0, 0, .15), (2.9, 2.9, .3), 'concrete', .04); feet((-1.2, 1.2), (-1.2, 1.2), .2, .1); box((0, -.75, .95), (2.5, 1.0, 1.35), 'white', .08); box((0, -.75, 1.68), (2.6, 1.1, .14), 'paint', .04); [box((x, -.24, 1.0), (.62, .04, .72), 'screen', .02) for x in (-.8, 0, .8)]; motor((1.05, -1.25, .6), s=.6)
    for i, x in enumerate((-.92, 0, .92)): lathe([(.40, 0), (.42, .04), (.42, .10), (.34, .12), (.34, .06), (0, .06)], 'dark', (x, .52, .30), n=32); lathe([(.31, .064), (.27, .064)], 'glow', (x, .52, .30), n=32)
    tube((-1.05, -.95, 1.7), (-1.05, -.95, 2.7), .03, 'steel'); lamp((-1.05, -.95, 2.7), 'cleanglow', .06); lathe([(0, 0), (.22, .05), (.34, .16), (.32, .17), (.2, .08), (0, .04)], 'white', (.9, -.75, 1.8), (-.6, 0, .3), 28); panel((0, -1.27, .95), .5, .7, (0, 0, pi)); part('out'); chute(1.35, .3)
@model
def bot():
    """Hovers: a round body, one eye, two arms and four small fans."""
    part('body'); lathe([(0, -.20), (.13, -.18), (.22, -.08), (.235, .03), (.19, .14), (.10, .20), (0, .215)], 'white', n=36); lathe([(.237, -.03), (.248, 0), (.237, .05)], 'paint', n=36); cyl((0, .19, .03), .105, .08, 'dark', (pi / 2, 0, 0), n=28); lathe([(.075, 0), (.05, .02), (0, .026)], 'eye', (0, .232, .03), (-pi / 2, 0, 0), 24); tube((0, 0, .2), (0, -.03, .34), .008, 'dark'); lamp((0, -.03, .34), 'glow', .02)
    for sx in (-1, 1):
        for sy in (-1, 1): tube((sx * .14, sy * .14, .10), (sx * .30, sy * .30, .15), .016, 'dark'); lathe([(.125, 0), (.135, .02), (.125, .04), (.118, .02), (.125, 0)], 'paint', (sx * .33, sy * .33, .13), n=28); cyl((sx * .33, sy * .33, .15), .022, .05, 'dark', n=10)
    for s in (-1, 1): part('arm%s' % ('L' if s < 0 else 'R'), (s * .16, .10, -.08)); pipe(bend([(s * .16, .10, -.08), (s * .21, .14, -.22), (s * .13, .20, -.34)], .06), .018, 'steel'); [box((s * .13 + d, .21, -.385), (.014, .05, .09), 'dark', .004, (0, d * 5, 0)) for d in (-.03, .03)]
    i = 0
    for sx in (-1, 1):
        for sy in (-1, 1): part('fan%d' % i, (sx * .33, sy * .33, .155)); [box((sx * .33 + .055 * cos(a), sy * .33 + .055 * sin(a), .155), (.10, .022, .005), 'dark', .001, (.25, 0, a)) for a in (0, 2.09, 4.19)]; i += 1
@model
def harpoon():
    part('body'); box((0, 0, .12), (1.8, 1.8, .24), 'concrete', .04); hull([(-.6, -.6, .2), (.6, -.6, .2), (.6, .6, .2), (-.6, .6, .2), (-.32, -.32, 1.9), (.32, -.32, 1.9), (.32, .32, 1.9), (-.32, .32, 1.9)], [(0, 1, 2, 3), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)], 'dark', .04); [box((x, y, 1.0), (.1, .1, 1.7), 'paint', .02, (y * .17, -x * .17, 0)) for x in (-.52, .52) for y in (-.52, .52)]; ladder(0, -.66, .3, 1.7, .34); lathe([(.5, 1.88), (.5, 2.0), (.42, 2.04), (0, 2.04)], 'steel', n=32)
    part('turret', (0, 0, 2.04)); lathe([(.36, 2.04), (.34, 2.2), (0, 2.22)], 'paint', n=28); [box((x, 0, 2.5), (.08, .5, .7), 'paint', .03) for x in (-.27, .27)]; cyl((.42, 0, 2.62), .2, .22, 'copper', (0, pi / 2, 0), n=24); [cyl((.42 + d, 0, 2.62), .25, .03, 'dark', (0, pi / 2, 0), n=24) for d in (-.12, .12)]
    part('gun', (0, 0, 2.68)); box((0, .1, 2.68), (.34, 1.2, .26), 'grey', .05); cyl((0, .95, 2.72), .085, .9, 'steel', (pi / 2, 0, 0), n=20); [lathe([(.10, 0), (.12, .02), (.10, .04)], 'dark', (0, y, 2.72), (-pi / 2, 0, 0), 20) for y in (.6, 1.0, 1.36)]; box((0, -.62, 2.66), (.24, .3, .34), 'dark', .04); lamp((0, -.3, 2.84), 'glow', .04)
    part('bolt', (0, .9, 2.72)); tube((0, .5, 2.72), (0, 1.75, 2.72), .03, 'steel'); hull([(0, 2.12, 2.72), (-.09, 1.72, 2.72), (.09, 1.72, 2.72), (0, 1.76, 2.79), (0, 1.76, 2.65)], [(0, 1, 3), (0, 3, 2), (0, 2, 4), (0, 4, 1), (1, 4, 2, 3)], 'steel', .004); [box((s * .08, 1.62, 2.72), (.02, .22, .03), 'steel', .003, (0, 0, s * .5)) for s in (-1, 1)]
@model
def hat10():  # crown of worm teeth
    part('body'); lathe([(.150, -.01), (.172, 0), (.172, .045), (.150, .055)], 'gold', n=36)
    for k in range(11): a = k * 2 * pi / 11; h = .17 if k % 2 == 0 else .12; P = [Vector((.16 * cos(a) * (1 + .22 * t * (1 - t) * 4 * .5), .16 * sin(a) * (1 + .22 * t * (1 - t) * 4 * .5), .03 + h * t)) for t in [q / 5 for q in range(6)]]; [tube(P[q], P[q + 1], .024 * (1 - q / 5.4), 'bone', 8) for q in range(5)]
    lathe([(0, .02), (.03, .01), (.035, -.01)], 'gem', (0, .175, .025), (-pi / 2, 0, 0), 8)
def frame():
    """Frame, axles and cab of everything on six wheels. The axles ax0-2 go up and down with their wheels (Views.Axles), the steering wheel sw turns."""
    global cur; part('body'); A = (0, pi / 2, 0); [box((s * .42, -.05, .74), (.10, 6.0, .22), 'dark', .02) for s in (-1, 1)]; [box((s * .42 + s * .03, -.05, .74 + e * .11), (.16, 6.0, .02), 'dark', .004) for s in (-1, 1) for e in (-1, 1)]; [box((0, y, .74), (.80, .12, .16), 'dark', .02) for y in (-2.9, -1.78, -.4, 1.0, 2.7)]
    [bolts([(s * .475, y + d, .74) for d in (-.12, .12)], .018, 'steel', A) for s in (-1, 1) for y in (-2.9, -1.78, -.4, 1.0)]; [pipe([(s * .60, y + d, z) for d, z in ((-.62, .82), (-.35, .70), (0, .655), (.35, .70), (.62, .82))], .022, 'dark', 8) for s in (-1, 1) for y in (2.15, -1.15, -2.40)]; [pipe([(s * .60, y + d, z) for d, z in ((-.42, .73), (0, .625), (.42, .73))], .020, 'dark', 8) for s in (-1, 1) for y in (2.15, -1.15, -2.40)]; tube((0, 1.5, .62), (0, -1.0, .60), .045, 'steel', 14)
    # hood in two halves, sides with louvres, a round-shouldered grille, bumper with hooks
    hull([(-.62, 1.74, .92), (.62, 1.74, .92), (.60, 2.90, .92), (-.60, 2.90, .92), (-.60, 1.74, 1.60), (.60, 1.74, 1.60), (.55, 2.86, 1.46), (-.55, 2.86, 1.46)], [(0, 1, 2, 3), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)], 'paint', .07); tube((0, 1.76, 1.625), (0, 2.84, 1.485), .012, 'dark', 8)
    for s in (-1, 1):
        [box((s * .612, 2.04 + k * .085, 1.27), (.02, .045, .30), 'dark', .006, (0, 0, s * .35)) for k in range(8)]; [box((s * .60, y, 1.50 - (y - 1.74) * .10), (.03, .10, .05), 'steel', .008) for y in (1.95, 2.65)]
        # wide wings over the front wheels, with a step cut into them
        a0, N = radians(8), 16; arc = [a0 + (pi - 2 * a0) * k / N for k in range(N + 1)]; prism([(.70 * cos(a), .70 * sin(a)) for a in arc] + [(.725 * cos(a), .725 * sin(a)) for a in reversed(arc)], .62, 'paint', (s * .985 - .31, 2.15, .56), (pi / 2, 0, pi / 2), .006); slab4([(s * .66, 1.50, .74), (s * .66, 2.80, .74), (s * .66, 2.60, 1.20), (s * .66, 1.70, 1.20)][::s], 'paint', .02, .005); box((s * 1.02, 1.36, .70), (.52, .30, .04), 'steel', .008); box((s * 1.02, 1.36, .48), (.48, .26, .035), 'steel', .008); [box((s * 1.02 + e * .24, 1.36, .60), (.025, .22, .30), 'dark', .006) for e in (-1, 1)]
        # lamps with a ring and a guard
        lathe([(0, -.13), (.09, -.12), (.150, -.03), (.158, .02), (.142, .028), (.142, .012), (0, .012)], 'dark', (s * .84, 2.96, 1.10), (-pi / 2, 0, 0), 32); cyl((s * .84, 2.978, 1.10), .138, .012, 'lamp', (pi / 2, 0, 0), n=32, bevel=0); tube((s * .84, 2.90, .98), (s * .84, 2.92, .74), .028, 'dark', 10); [tube((s * .84 + d, 3.02, .95), (s * .84 + d, 3.02, 1.25), .007, 'steel', 6) for d in (-.07, 0, .07)]; pipe([(s * .84 + .16 * cos(a), 3.015, 1.10 + .16 * sin(a)) for a in [k * pi / 12 for k in range(25)]], .009, 'steel', 6)
        lathe([(.02, 0), (.055, .01), (.06, .05), (.03, .07)], 'copper', (s * .42, 3.14, .72), (-pi / 2, 0, 0), 18); cyl((s * 1.12, 3.115, .74), .045, .02, 'glow', (pi / 2, 0, 0), n=18, bevel=0)
        # tank with straps, on the other side the air bottles
        if s < 0: cyl((s * .98, .02, .80), .27, 1.0, 'grey', (pi / 2, 0, 0), n=32, bevel=.035); [lathe([(.272, -.03), (.282, -.03), (.282, .03), (.272, .03)], 'dark', (s * .98, y, .80), (pi / 2, 0, 0), 32) for y in (-.28, .32)]; cyl((s * .98, .30, 1.08), .05, .05, 'steel', n=18)
        else: [cyl((s * (.84 + k * .26), .02, .80 - .02 * k), .115, 1.0, 'grey', (pi / 2, 0, 0), n=24, bevel=.03) for k in range(2)]; box((s * .98, -.22, .95), (.52, .05, .05), 'dark', .01); box((s * .98, .24, .95), (.52, .05, .05), 'dark', .01)
    prism([(-.50, .92), (.50, .92), (.52, 1.00), (.52, 1.34), (.44, 1.44), (-.44, 1.44), (-.52, 1.34), (-.52, 1.00)], .06, 'paint', (0, 2.93, 0), (pi / 2, 0, 0), .012); box((0, 2.925, 1.17), (.86, .05, .42), 'dark', .01); [box((-.38 + k * .095, 2.955, 1.17), (.026, .03, .42), 'steel', .006) for k in range(9)]; box((0, 3.05, .74), (2.44, .12, .20), 'dark', .035); box((0, 3.115, .74), (.52, .012, .12), 'white', .003); [cyl((s * .82, 3.14, .74), .055, .06, 'steel', (pi / 2, 0, 0), n=20) for s in (-1, 1)]
    # the cab: floor, doors, back wall, pillars, roof with a visor
    box((0, 1.05, 1.0), (1.90, 1.42, .06), 'dark', .012); box((0, 1.10, 1.036), (1.70, 1.0, .012), 'rubber', .003); [box((x, 1.10, 1.046), (.03, .95, .008), 'rubber', .002) for x in [-.7 + k * .14 for k in range(11)]]
    for s in (-1, 1):
        slab4([(s * .955, 1.70, 1.0), (s * .955, .40, 1.0), (s * .955, .40, 1.66), (s * .955, 1.70, 1.66)][::s], 'paint', .035, .008); box((s * .945, 1.05, 1.32), (.012, 1.16, .52), 'dark', .006); box((s * .985, .56, 1.52), (.03, .14, .035), 'steel', .008); [box((s * .985, 1.68, z), (.04, .07, .08), 'steel', .010) for z in (1.16, 1.52)]; box((s * .955, 1.05, 1.675), (.07, 1.32, .035), 'dark', .012); tube((s * .925, 1.45, 1.44), (s * .925, 1.15, 1.44), .012, 'steel', 8)
        tube((s * .94, 1.74, 1.62), (s * .93, 1.63, 2.42), .034, 'paint', 14); tube((s * .95, .40, 1.02), (s * .94, .42, 2.42), .042, 'paint', 14); box((s * .935, 1.02, 2.41), (.05, 1.24, .05), 'paint', .012); pipe(bend([(s * .96, 1.70, 2.24), (s * 1.24, 1.84, 2.22), (s * 1.26, 1.84, 1.86)], .06, 5), .012, 'dark', 8); box((s * 1.27, 1.84, 1.96), (.18, .04, .34), 'dark', .02); box((s * 1.27, 1.817, 1.96), (.15, .004, .30), 'steel', .001)
    slab4([(.92, .385, 1.0), (-.92, .385, 1.0), (-.92, .40, 1.72), (.92, .40, 1.72)], 'paint', .035, .008); [box((x, .385, 2.06), (.06, .05, .68), 'paint', .012) for x in (-.50, .50)]; box((0, .39, 2.40), (1.86, .06, .07), 'paint', .015); slab4([(.90, .395, 1.72), (-.90, .395, 1.72), (-.89, .41, 2.38), (.89, .41, 2.38)], 'glass', .008, 0)
    hull([(-1.0, 1.80, 2.42), (1.0, 1.80, 2.42), (1.0, .34, 2.42), (-1.0, .34, 2.42), (-.90, 1.62, 2.55), (.90, 1.62, 2.55), (.90, .44, 2.55), (-.90, .44, 2.55)], [(0, 1, 2, 3), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)], 'paint', .03); box((0, 1.05, 2.415), (1.72, 1.16, .012), 'cloth', .004); box((0, 1.88, 2.44), (1.92, .22, .022), 'paint', .008, (-.22, 0, 0)); [box((x, 1.03, 2.56), (.05, 1.10, .02), 'paint', .006) for x in (-.6, -.3, 0, .3, .6)]
    slab4([(-.90, 1.735, 1.70), (.90, 1.735, 1.70), (.89, 1.64, 2.39), (-.89, 1.64, 2.39)], 'glass', .008, 0); box((0, 1.68, 2.05), (.03, .03, .72), 'dark', .006, (.137, 0, 0)); box((0, 1.74, 1.665), (1.88, .06, .06), 'dark', .015); [tube((s * .42 - .30, 1.755, 1.70), (s * .42 + .20, 1.748, 1.73), .006, 'dark', 6) for s in (-1, 1)]
    # the board: dials in front of the driver, switches, a glove box; gear lever, handbrake, pedals, seats with folds
    hull([(-.90, 1.70, 1.42), (.90, 1.70, 1.42), (.90, 1.46, 1.42), (-.90, 1.46, 1.42), (-.90, 1.70, 1.66), (.90, 1.70, 1.66), (.90, 1.52, 1.68), (-.90, 1.52, 1.68)], [(0, 1, 2, 3), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)], 'dark', .025); F = lambda x, z, d=0: (x, 1.46 + (z - 1.42) * .23 - d, z); FA = (pi / 2 - .23, 0, 0)
    for x, r in ((-.56, .060), (-.42, .040), (-.28, .060), (-.70, .034), (-.14, .034)): lathe([(r, 0), (r + .010, .003), (r + .010, .015), (r, .017)], 'steel', F(x, 1.57), FA, 32); cyl(F(x, 1.57, .005), r, .006, 'bone', FA, n=32, bevel=0); box(F(x + r * .3, 1.57 + r * .25, .010), (.005, .003, r * .85), 'red', 0, (0, .85, 0))
    [cyl(F(.02 + k * .055, 1.60, .006), .011, .014, 'red' if k == 1 else 'steel', FA, n=12, bevel=0) for k in range(5)]; box(F(.56, 1.55, .004), (.44, .012, .15), 'dark', .006, (-.23, 0, 0)); box(F(.56, 1.60, .014), (.08, .014, .02), 'steel', .004); box((.20, 1.44, 1.52), (.16, .05, .08), 'green', .01); cyl((.17, 1.412, 1.52), .025, .01, 'dark', (pi / 2, 0, 0), n=14, bevel=0)
    tube((-.02, 1.28, 1.04), (.02, 1.16, 1.46), .013, 'steel', 10); lathe([(0, -.036), (.024, -.024), (.034, .002), (.026, .028), (0, .036)], 'dark', (.022, 1.155, 1.49), n=20); lathe([(.09, 0), (.05, .06), (.02, .10), (.014, .12)], 'rubber', (-.02, 1.28, 1.05), n=20); tube((.12, .98, 1.06), (.12, 1.16, 1.30), .014, 'steel', 10); tube((.12, 1.12, 1.25), (.12, 1.20, 1.355), .020, 'rubber', 12); [(tube((x, 1.62, 1.30), (x, 1.52, 1.14), .010, 'steel', 8), box((x, 1.505, 1.12), (.075, .014, .085), 'rubber', .005, (-.5, 0, 0))) for x in (-.56, -.42, -.28)]
    for s in (-1, 1): x = s * .42; box((x, .72, 1.12), (.42, .44, .14), 'dark', .02); box((x, .75, 1.235), (.56, .54, .12), 'leather', .05); [box((x + e * .245, .75, 1.27), (.08, .52, .12), 'leather', .035) for e in (-1, 1)]; [tube((x + k, .53, 1.298), (x + k, .98, 1.298), .006, 'dark', 6) for k in (-.12, 0, .12)]; box((x, .49, 1.60), (.54, .12, .62), 'leather', .05, (-.12, 0, 0)); [box((x + e * .235, .515, 1.60), (.08, .13, .56), 'leather', .035, (-.12, 0, 0)) for e in (-1, 1)]; box((x, .445, 1.99), (.28, .09, .16), 'leather', .035, (-.12, 0, 0))
    was = cur; part('sw', (-.42, 1.21, 1.655)); SW = Euler((.92, 0, 0)).to_matrix(); c = Vector((-.42, 1.21, 1.655)); pipe([c + SW @ Vector((.19 * cos(k * pi / 20), .19 * sin(k * pi / 20), 0)) for k in range(41)], .016, 'rubber'); [tube(tuple(c + SW @ Vector((.18 * cos(a), .18 * sin(a), 0))), tuple(c), .011, 'steel') for a in (.15, pi - .15, -pi / 2)]; tube(tuple(c), (-.42, 1.48, 1.32), .022, 'dark', 14); lathe([(0, -.02), (.045, -.02), (.05, 0), (.03, .02), (0, .022)], 'dark', tuple(c), (.92, 0, 0), 20)
    for k, y in enumerate((2.15, -1.15, -2.40)): part(f'ax{k}', (0, y, .56)); cyl((0, y, .56), .070, 1.80, 'steel', A, n=18); lathe([(0, -.24), (.10, -.22), (.19, -.10), (.21, 0), (.19, .10), (.10, .22), (0, .24)], 'dark', (0, y, .56), (pi / 2, 0, 0), 28); bolts([(.155 * cos(a), y - .19, .56 + .155 * sin(a)) for a in [q * pi / 4 for q in range(8)]], .015, 'steel', (pi / 2, 0, 0)); [box((s * .60, y, .60), (.14, .16, .12), 'dark', .02) for s in (-1, 1)]
    cur = was
def tyre6(name, at):
    """A big tyre with a deep tread, a rim with eight holes and nuts."""
    part(name, at); A = (0, pi / 2, 0); x, y, z = at; s = 1 if x > 0 else -1; r, w = .56, .38
    lathe([(r * .56, -w * .40), (r * .76, -w * .50), (r * .90, -w * .48), (r * .96, -w * .38), (r * .98, 0), (r * .96, w * .38), (r * .90, w * .48), (r * .76, w * .50), (r * .56, w * .40), (r * .50, 0), (r * .56, -w * .40)], 'rubber', at, A, 44)
    for k in range(20):
        a = 2 * pi * k / 20
        for e in (-1, 1): q = a + (pi / 20 if e > 0 else 0); box((x + e * w * .25, y + r * .98 * cos(q), z + r * .98 * sin(q)), (w * .44, .088, .042), 'rubber', .008, (q + pi / 2, 0, e * .25))
    o = x + s * w * .46; lathe([(r * .60, 0), (r * .62, .015), (r * .56, .02), (r * .52, -.05), (r * .46, -.09), (r * .26, -.05), (r * .22, .03), (r * .10, .05), (0, .05)], 'grey', (o, y, z), (0, s * pi / 2, 0), 40); bolts([(o - s * .035, y + r * .33 * cos(k * pi / 4), z + r * .33 * sin(k * pi / 4)) for k in range(8)], .017, 'steel', A); [cyl((o - s * .070, y + r * .42 * cos((k + .5) * pi / 4), z + r * .42 * sin((k + .5) * pi / 4)), .028, .03, 'dark', A, n=14, bevel=0) for k in range(8)]
SIX = (('w0', -1.02, 2.15), ('w1', 1.02, 2.15), ('w2', -1.02, -1.15), ('w3', 1.02, -1.15), ('w4', -1.02, -2.40), ('w5', 1.02, -2.40))
@model
def truck():
    """Six wheels, a cab for two, a box that tips backwards when it sells. Holds 300 loads."""
    global cur; frame(); lathe([(.045, 0), (.055, .01), (.055, .9), (.075, .92), (.075, 1.42), (.050, 1.46), (.045, 1.72), (.036, 1.72), (.036, 1.5)], 'rust', (1.05, .22, .92), n=24); cyl((1.05, .20, 2.67), .05, .008, 'steel', (.5, 0, 0), n=18, bevel=0); [lathe([(0, -.08), (.05, -.07), (.075, -.01), (.08, .02), (.068, .024), (.068, .01), (0, .01)], 'dark', (x, 1.72, 2.62), (-pi / 2, 0, 0), 24) for x in (-.55, -.18, .18, .55)]; [cyl((x, 1.735, 2.62), .066, .01, 'lamp', (pi / 2, 0, 0), n=24, bevel=0) for x in (-.55, -.18, .18, .55)]
    [tube((s * .30, -1.0, .70), (s * .30, -.2, .92), .055, 'dark', 16) for s in (-1, 1)]; cyl((.0, -3.02, .84), .045, 1.3, 'steel', (0, pi / 2, 0), n=18); [slab4([(s * .78, -3.16, .30), (s * 1.24, -3.16, .30), (s * 1.24, -3.10, .78), (s * .78, -3.10, .78)][::s], 'rubber', .012, .003) for s in (-1, 1)]; [cyl((s * 1.02, -3.12, .90), .055, .03, 'red', (pi / 2, 0, 0), n=18) for s in (-1, 1)]; box((0, -3.10, .90), (2.2, .05, .10), 'dark', .012); cyl((-.70, .18, 1.75), .34, .16, 'rubber', (pi / 2, 0, 0), n=32, bevel=.04); cyl((-.70, .09, 1.75), .17, .03, 'grey', (pi / 2, 0, 0), n=24)
    part('bed', (0, -3.02, .88)); [box((x, -1.45, .905), (.10, 3.2, .09), 'dark', .012) for x in (-.62, .62)]; [box((x, -1.45, .97), (.44, 3.24, .045), 'wood', .008) for x in (-.92, -.46, 0, .46, .92)]
    for s in (-1, 1): [box((s * 1.18, -1.45, 1.10 + k * .205), (.055, 3.26, .185), 'wood', .010) for k in range(4)]; [box((s * 1.225, y, 1.38), (.05, .085, .96), 'steel', .010) for y in (-3.0, -2.25, -1.45, -.65, .10)]; box((s * 1.20, -1.45, 1.855), (.10, 3.32, .05), 'steel', .012); [bolts([(s * 1.255, y, z) for z in (1.10, 1.305, 1.51, 1.715)], .014, 'dark', (0, pi / 2, 0)) for y in (-3.0, -2.25, -1.45, -.65, .10)]; [pipe([(s * 1.262, y + .035 * cos(a), 1.02 + .035 * sin(a)) for a in [k * pi / 6 for k in range(13)]], .007, 'steel', 6) for y in (-2.6, -1.05)]
    [box((0, .18, 1.10 + k * .205), (2.30, .055, .185), 'wood', .010) for k in range(4)]; box((0, .19, 1.855), (2.44, .09, .05), 'steel', .012); [box((x, .22, 1.40), (.07, .04, .92), 'steel', .008) for x in (-.8, 0, .8)]
    part('gate', (0, -3.09, 1.86)); [box((0, -3.09, 1.10 + k * .205), (2.28, .055, .185), 'wood', .010) for k in range(4)]; [box((x, -3.125, 1.41), (.08, .035, .92), 'steel', .008) for x in (-.8, 0, .8)]; box((0, -3.09, 1.86), (2.34, .07, .05), 'steel', .012)
    part('fill', (0, -1.45, 1.02)); bm = bmesh.new(); bmesh.ops.create_grid(bm, x_segments=20, y_segments=28, size=1); random.seed(4)
    for v in bm.verts: x, y = v.co.x, v.co.y; v.co = Vector((x * 1.14, y * 1.58 - 1.45, 1.02 + .62 + .42 * (1 - x * x) * (1 - y ** 4) + .03 * sin(x * 9 + y * 4)))
    add(bm, 'sand', 0, True); box((0, -1.45, 1.3), (2.26, 3.16, .6), 'sand', .01)
    [tyre6(n, (x, y, .56)) for n, x, y in SIX]
@model
def titan():
    """The giant digger: 26 m from its wheel to its counterweight. Faces +y, the wheel is 13 m out."""
    part('body')
    for s in (-1, 1):
        for y0 in (-2.9, 2.9):
            pr = [(y0 - 1.9 + .8 * cos(t), .8 + .8 * sin(t)) for t in [pi / 2 + pi * k / 8 for k in range(9)]] + [(y0 + 1.9 + .8 * cos(t), .8 + .8 * sin(t)) for t in [-pi / 2 + pi * k / 8 for k in range(9)]]; prism(pr, 1.5, 'rubber', (s * 3.3 - .75, 0, 0), (pi / 2, 0, pi / 2), .03)
            for k in range(13): box((s * 3.3, y0 - 1.9 + k * .32, 1.62), (1.6, .2, .07), 'dark', .01)
            for y in (-1.9, -.65, .65, 1.9): cyl((s * 4.08, y0 + y, .8), .55 if abs(y) > 1 else .42, .08, 'steel', (0, pi / 2, 0), n=24)
            box((s * 3.3, y0, 1.85), (1.0, 3.2, .4), 'paint', .06)
    [box((s * 2.6, 0, 2.2), (.9, 8.2, .8), 'paint', .08) for s in (-1, 1)]; [box((0, y, 2.2), (5.6, 1.0, .75), 'paint', .08) for y in (-2.9, 2.9)]; box((0, 0, 2.3), (4.2, 4.2, .7), 'dark', .08); cyl((0, 0, 2.85), 2.0, .5, 'steel', n=48)
    ladder(0, -3.6, .2, 2.6, .6); rail([(-3.0, -4.0, 2.6), (3.0, -4.0, 2.6)]); rail([(-3.0, 4.0, 2.6), (3.0, 4.0, 2.6)])
    part('turret', (0, 0, 3.1)); box((0, 0, 3.4), (4.6, 5.0, .5), 'dark', .06); box((0, -1.6, 4.7), (4.0, 3.6, 2.2), 'paint', .12); box((0, -1.6, 5.9), (4.2, 3.8, .16), 'grey', .04)
    for s in (-1, 1): [box((s * 2.02, -2.8 + k * .6, 4.8), (.05, .4, 1.1), 'dark', .01) for k in range(5)]; rail([(s * 2.0, -3.3, 5.98), (s * 2.0, .2, 5.98)]); cyl((s * 1.2, -2.7, 6.7), .16, 1.5, 'rust', n=16)
    # cab, mast and the arm of the counterweight
    box((1.75, 1.5, 4.55), (1.5, 1.9, 1.9), 'white', .1); box((1.75, 2.47, 4.8), (1.3, .05, 1.1), 'glass', .01); box((2.52, 1.6, 4.8), (.05, 1.5, 1.0), 'glass', .01); lamp((1.75, 1.5, 5.5), 'glow', .12); [cyl((1.3 + k * .3, 2.5, 5.62), .09, .1, 'lamp', (pi / 2, 0, 0), n=14) for k in range(4)]
    lattice((0, 0, 5.9), (0, -.8, 13.0), 1.7, 1.5, 7, 'paint', .10); box((0, -.8, 13.1), (1.9, 1.5, .3), 'dark', .05); lamp((0, -.8, 13.25), 'red', .14); lattice((0, -3.2, 6.4), (0, -11.5, 7.6), 1.8, 1.4, 8, 'paint', .10); box((0, -11.8, 7.2), (3.0, 1.9, 2.5), 'concrete', .12); [box((s * .8, -11.8, 7.2), (.2, 1.96, 2.56), 'stripe', .02) for s in (-1, 0, 1)]
    for s in (-1, 1): tube((s * .7, -.9, 12.9), (s * .75, -11.0, 8.4), .035, 'steel', 6)
    part('arm', (0, 1.6, 6.2)); lattice((0, 1.6, 6.2), (0, 11.6, 3.7), 1.7, 1.5, 10, 'paint', .10); box((0, 6.4, 5.35), (1.0, 9.6, .12), 'band', .02, (-.245, 0, 0)); cyl((0, 1.6, 6.2), .32, 2.5, 'steel', (0, pi / 2, 0)); rail([(-1.0, 2.2, 6.2), (-1.0, 10.8, 4.05)], .9); [box((s * .95, 12.2, 3.45), (.22, 2.6, .5), 'dark', .04, (-.22, 0, 0)) for s in (-1, 1)]; motor((1.35, 12.9, 3.2), s=2.4); box((0, 10.9, 4.6), (1.5, .8, .5), 'dark', .06); [cyl((s * .8, 11.4, 4.9), .13, .14, 'lamp', (pi / 2, 0, 0), n=16) for s in (-1, 1)]
    for s in (-1, 1): tube((s * .7, -.7, 12.8), (s * .8, 11.0, 4.6), .035, 'steel', 6); tube((s * .7, -.7, 12.8), (s * .8, 6.6, 5.7), .03, 'steel', 6)
    part('wheel', (0, 13.0, 3.1)); c = Vector((0, 13.0, 3.1)); A = (0, pi / 2, 0); lathe([(2.05, -.42), (2.2, -.42), (2.2, .42), (2.05, .42), (2.05, -.42)], 'paint', c, A, 40); cyl(c, .5, 1.3, 'steel', A, n=28)
    for k in range(10): a = k * pi / 5; [tube(c + Vector((s * .3, .45 * cos(a), .45 * sin(a))), c + Vector((s * .34, 2.1 * cos(a), 2.1 * sin(a))), .07, 'dark', 8) for s in (-1, 1)]
    for k in range(12):
        a = k * pi / 6; o = c + Vector((0, 2.52 * cos(a), 2.52 * sin(a))); box(o, (1.35, .75, .72), 'steel', .06, (a, 0, 0)); e = Euler((a, 0, 0)).to_matrix(); box(o + e @ Vector((0, .2, .42)), (1.45, .5, .10), 'rust', .02, (a, 0, 0)); [box(o + e @ Vector((x, .30, .56)), (.12, .3, .22), 'rust', .02, (a, 0, 0)) for x in (-.55, -.18, .18, .55)]
def hang(x, y, z, r):
    """A rope wound round a beam, hanging into the dark."""
    twine([(x + .046 * t / (2 * pi), y + (r + .022) * cos(t), z + (r + .022) * sin(t)) for t in [k * pi / 9 - pi / 2 for k in range(18 * 4 + 1)]] , .021); twine([(x, y, z - r - .02), (x - .02, y, z - r - .3), (x - .02, y, z - 6.6)], .023, .13, .03); [knot((x - .02, y, z - r - .35 - k * .56), .023) for k in range(11)]
def shaft4(w, z, mat):
    for k in range(4):
        a = k * pi / 2; R = Euler((0, 0, a)).to_matrix(); n = 9
        for j in range(n): h = -z / n; [box(R @ Vector(((i - 1 + (.5 if j % 2 else 0)) * .96 * w - .0, w + .26 + random.uniform(-.02, .03), -.05 - h * (j + .5))), (.95 * w, .5, h * .97), mat, .03, (0, 0, a)) for i in range(3 if j % 2 == 0 else 2)]
    [box(Euler((0, 0, k * pi / 2)).to_matrix() @ Vector((0, w + .42, z / 2 - .1)), (2 * w + 1, .3, -z), mat, .01, (0, 0, k * pi / 2)) for k in range(4)]; box((0, 0, z), (4, 4, .2), 'hole', .001)
def shaft8(w, z, mat):
    lathe([(w, -.15), (w, -1.6), (w + .03, -1.62), (w + .03, -1.70), (w, -1.72), (w, -3.2), (w + .03, -3.22), (w + .03, -3.3), (w, -3.32), (w, z)], mat, n=8, rot=(0, 0, pi / 8)); inward(cur['objs'][-1][0]); box((0, 0, z + .05), (3, 3, .1), 'hole', .001)
@model
def tombmouth():
    """A square of cut stone round a shaft, with a broken lid and two jackals of stone."""
    part('body'); random.seed(3)
    for k in range(4):
        a = k * pi / 2; R = Euler((0, 0, a)).to_matrix(); [box(R @ Vector((x, 1.66, z)), (.92 + random.uniform(-.03, .03), .56, .42), 'stone', .05, (0, 0, a + random.uniform(-.02, .02))) for x in (-1.0, 0, .98) for z in (-.25, .17, .58)]
    shaft4(1.38, -6.2, 'stone'); box((-1.55, -.2, 1.0), (1.9, 2.6, .24), 'stone', .05, (.05, -.42, .1)); [box((x, 1.95, .58), (.16, .03, .22), 'gold', .006) for x in (-1.0, -.5, 0, .5, 1.0)]
    for s in (-1, 1): x = s * 1.72; box((x, 1.72, .98), (.42, .95, .36), 'stone', .09); box((x, 2.08, 1.32), (.3, .3, .6), 'stone', .08, (.15, 0, 0)); box((x, 2.24, 1.66), (.24, .46, .22), 'stone', .06); [prism([(-.05, 0), (.05, 0), (0, .24)], .05, 'gold', (x + e * .09, 2.08, 1.72), (pi / 2, 0, 0), .005) for e in (-1, 1)]
    tube((-1.75, 1.30, .93), (1.75, 1.34, .93), .065, 'wood', 14); hang(.12, 1.32, .93, .065)
@model
def torch(): part('body'); tube((0, 0, 0), (0, .22, .5), .03, 'wood', 10); lathe([(.05, 0), (.10, .10), (.09, .16)], 'dark', (0, .22, .48), n=16); lathe([(.07, 0), (.10, .08), (.05, .22), (0, .34)], 'glow', (0, .22, .60), n=14); box((0, -.02, .1), (.12, .05, .3), 'gold', .01)
@model
def blade():
    """Hangs from the roof, 3.1 m above the floor; swings about its own z axis (forward)."""
    part('body', (0, 0, 0)); tube((0, 0, 0), (0, 0, -1.9), .045, 'dark', 12); cyl((0, 0, 0), .10, .34, 'steel', (pi / 2, 0, 0), n=20); v = []; n = 14
    prism([(.62 * sin(a), -.62 * cos(a)) for a in [-1.25 + 2.5 * k / n for k in range(n + 1)]] + [(.30, .02), (-.30, .02)], .05, 'rust', (0, .025, -2.05), (pi / 2, 0, 0), .012); prism([(.64 * sin(a), -.64 * cos(a)) for a in [-1.2 + 2.4 * k / n for k in range(n + 1)]] + [(.56 * sin(a), -.56 * cos(a)) for a in [1.2 - 2.4 * k / n for k in range(n + 1)]], .02, 'steel', (0, .01, -2.05), (pi / 2, 0, 0), .004)
@model
def spikes():
    """One row across a passage 3.8 m wide."""
    part('base'); box((0, 0, .015), (3.7, 1.0, .05), 'dark', .01); [cyl((x * .36, y * .3, .045), .07, .02, 'hole', n=14, bevel=0) for x in range(-5, 6) for y in (-1, 0, 1)]
    part('body'); [cyl((x * .36, y * .3, .42), .045, .85, 'steel', r2=.004, n=10, bevel=0) for x in range(-5, 6) for y in (-1, 0, 1)]
@model
def find_piece():
    """A torn piece of an old map, rolled at one side."""
    part('body'); sheet(lambda u, v: ((u - .5) * .52 + .02 * sin(v * 23), (v - .5) * .42 + .02 * sin(u * 19), .10 + .05 * sin(u * 4) + .04 * v * v), 14, 10, ('paper',), .008); cyl((-.27, 0, .13), .035, .42, 'paper', (pi / 2, 0, 0), n=16); cyl((-.27, 0, .13), .02, .52, 'wood', (pi / 2, 0, 0), n=12); [box((-.12 + k * .06, -.10 + .045 * k, .125 + .008 * k), (.045, .016, .004), 'red', 0, (0, 0, .6)) for k in range(5)]; [box((.20, .13, .175), (.10, .02, .004), 'red', 0, (0, 0, s * pi / 4)) for s in (-1, 1)]; lathe([(.05, 0), (.03, .02), (0, .025)], 'relicglow', (-.27, -.27, .13), (pi / 2, 0, 0), 12)
@model
def find_gold():
    """The golden mask of the tomb."""
    part('body'); lathe([(.22, 0), (.24, .04), (.12, .10), (.10, .22)], 'gold', n=28); flesh([((0, 0, .42), (0, 0, .66), .17, .19), ((0, .10, .36), (0, .12, .40), .07, .08), ((0, .17, .50), (0, .19, .56), .03, .025)], 'gold', .012)
    for k in range(9): z = .74 - k * .062; w = .20 + (.018 * k); [box((s * w, -.02, z), (.10, .18, .058), 'gold' if k % 2 == 0 else 'blue', .014, (0, s * .25, 0)) for s in (-1, 1)]
    lathe([(.215, .62), (.225, .70), (.20, .80), (.12, .88), (0, .90)], 'gold', (0, -.03, 0), n=32); lathe([(.222, .66), (.232, .69), (.222, .72)], 'blue', (0, -.03, 0), n=32); pipe(bend([(0, .16, .74), (0, .24, .80), (0, .25, .88), (0, .30, .93)], .04), .02, 'gold')
    for s in (-1, 1): box((s * .075, .175, .60), (.075, .03, .026), 'glassdark', .008); box((s * .075, .178, .635), (.10, .025, .012), 'blue', .004)
    cyl((0, .14, .26), .03, .22, 'gold', (.15, 0, 0), n=14); lathe([(0, 0), (.03, .01), (.028, .03), (0, .04)], 'gem', (0, .215, .74), (-pi / 2, 0, 0), 12)
@model
def sarcophagus():
    part('body'); box((0, 0, .12), (1.5, 2.9, .24), 'stone', .04); box((0, 0, .5), (1.2, 2.5, .6), 'stone', .06); [box((s * .61, -1.05 + k * .42, .5), (.03, .22, .36), 'gold' if k % 2 else 'blue', .01) for s in (-1, 1) for k in range(6)]; box((0, 0, .86), (1.3, 2.6, .16), 'stone', .05); box((0, -.35, .97), (.7, 1.5, .10), 'gold', .04); [box((0, -.95 + k * .2, 1.025), (.62, .05, .02), 'blue', .005) for k in range(7)]; cyl((0, .72, .99), .30, .10, 'gold', n=28)
@model
def shelf():
    """Stands in the tent and carries what the crew has found."""
    part('body'); [box((s * 1.05, 0, .95), (.06, .34, 1.9), 'wood', .012) for s in (-1, 1)]; [box((0, 0, z), (2.1, .36, .045), 'wood', .01) for z in (.12, .72, 1.30, 1.88)]; [tube((-1.02, .15, .15), (1.02, .15, 1.86), .012, 'canvas', 6)]; box((0, -.17, 1.0), (2.1, .012, 1.8), 'stripe', .002)
@model
def pyramid():
    """The buried pyramid from outside: nine courses of cut blocks on the raised rock (World.PyrHigh), a way up, a gate, a gilded top."""
    part('body'); rn = random.Random(5); out = [14.02, 13.02, 11.52, 10.02, 8.52, 7.52, 6.02, 4.52, 3.02]; J = lambda e: rn.uniform(-e, e)
    for k, H in enumerate(out):
        nx = out[k + 1] if k < 8 else 1.2; d = H - nx + .35; z = k * .9
        for x0, x1, y0, y1 in ([(-H, H, -H, H)] if k not in (2, 3) else [(-H, H, -8.35, H), (-H, -2.35, -H, -8.35), (2.35, H, -H, -8.35)]): box(((x0 + x1) / 2, (y0 + y1) / 2, z + .46), (x1 - x0 - .10, y1 - y0 - .10, .925), 'pyr', .01)
        for side in range(4):
            a = side * pi / 2; R = Matrix.Rotation(a, 3, 'Z'); L = 2 * H - d; n = max(1, round(L / 1.55)); cuts = [-H] + [-H + L * (q + J(.16)) / n for q in range(1, n)] + [H - d]
            for q0, q1 in zip(cuts, cuts[1:]):
                spans = [(q0, q1)]
                if side == 0 and k in (2, 3): spans = [(u, v) for u, v in ((q0, min(q1, -2.32)), (max(q0, 2.32), q1)) if v - u > .15]
                if side == 0 and k == 0: spans = [(u, v) for u, v in ((q0, min(q1, -1.72)), (max(q0, 1.72), q1)) if v - u > .15]
                for u, v in spans:
                    gone = rn.random() < .05 and k > 0; h = .945 - rn.uniform(0, .015); w = v - u - .03; box(R @ Vector(((u + v) / 2, -H + d / 2 + J(.03) + (.12 if gone else 0), z + h / 2)), (w, d - .02, h), 'pyr', .05 if w > .3 else .02, (J(.006), J(.006), a + J(.008))); k == 0 and box(R @ Vector(((u + v) / 2, -H + d / 2 + .02, -.9)), (w, d - .02, 1.86), 'pyr', .03, (0, 0, a))
                    if gone and rn.random() < .7: rockish(tuple(R @ Vector(((u + v) / 2, -H - .5 - J(.2), z + .12))), .30, 'pyr', rn.randint(0, 99), .7, 2, 6)
    box((0, 0, 8.0), (2.6, 2.6, .30), 'pyr', .04); q = 1.12; hull([(-q, -q, 8.12), (q, -q, 8.12), (q, q, 8.12), (-q, q, 8.12), (0, 0, 9.62)], [(3, 2, 1, 0), (0, 1, 4), (1, 2, 4), (2, 3, 4), (3, 0, 4)], 'gold', .03); [box((0, 0, 8.36 + e * .34), (2 * (q - .24 - e * .34 / 1.34 * 1.0) + .09,) * 2 + (.05,), 'blue', .008) for e in (0, 1)]
    # the way up: steps between two low walls
    for k in range(-14, 12): box((0, -15.68 + k * .267 + .14, (k + 1) * .152 - .20), (3.0, .32, .50), 'pyr', .02)
    for s in (-1, 1): hull([(s * 1.52, -15.95, -1.9), (s * 1.92, -15.95, -1.9), (s * 1.92, -12.55, -1.9), (s * 1.52, -12.55, -1.9), (s * 1.52, -15.95, .42), (s * 1.92, -15.95, .42), (s * 1.92, -12.55, 2.28), (s * 1.52, -12.55, 2.28)], [(0, 1, 2, 3), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)], 'pyr', .03); box((s * 1.72, -15.95, .05), (.62, .62, 2.0), 'pyr', .05); box((s * 1.72, -15.95, 1.10), (.76, .76, .14), 'pyr', .03)
    box((0, -10.5, 1.76), (4.55, 4.0, .12), 'pyr', .01); [box((x, -10.45 + y, 1.825), (1.46, 1.26, .04), 'pyr', .02) for x in (-1.5, 0, 1.5) for y in (-1.3, 0, 1.3)]
    for s in (-1, 1): [box((s * 2.42, y, 1.8 + h / 2), (.40, 1.25, h), 'pyr', .04) for y, h in ((-11.72, .98), (-10.42, 1.88), (-9.15, 2.76))]
    # the gate: leaning posts, a lintel with a winged sun, a black way in
    for s in (-1, 1): hull([(s * .78, -9.02, 1.8), (s * 1.62, -9.02, 1.8), (s * 1.62, -8.3, 1.8), (s * .78, -8.3, 1.8), (s * .70, -8.92, 4.25), (s * 1.46, -8.92, 4.25), (s * 1.46, -8.3, 4.25), (s * .70, -8.3, 4.25)], [(0, 1, 2, 3), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)], 'pyr', .03); [box((s * (1.19 - .022 * k), -9.03 + .0105 * k, 2.1 + k * .24), (.52 - (k % 2) * .16, .035, .10), ('gold', 'blue')[k % 2], .008) for k in range(9)]
    box((0, -8.62, 4.52), (3.35, .82, .56), 'pyr', .04); box((0, -8.70, 4.90), (3.75, 1.0, .20), 'pyr', .05); cyl((0, -9.06, 4.52), .19, .08, 'gold', (pi / 2, 0, 0), n=32); [box((s * (.30 + j * .17), -9.05, 4.56 - j * .012), (.15, .035, .30 - j * .024), 'gold' if j % 2 == 0 else 'blue', .008, (0, s * .10, 0)) for s in (-1, 1) for j in range(7)]; box((0, -8.52, 3.0), (1.6, .05, 2.5), 'hole', 0); [box((0, -8.62 + j * .10, 1.86 + j * .0), (1.5, .10, .06), 'pyr', .01) for j in range(1)]
    for s in (-1, 1):  # two lions that lie before it
        x = s * 1.66; y = -11.2; box((x, y, 2.0), (.74, 1.9, .36), 'pyr', .03); box((x, y + .15, 2.42), (.46, 1.35, .50), 'pyr', .14); box((x, y - .62, 2.62), (.42, .42, .84), 'pyr', .12); box((x, y - .74, 3.05), (.52, .30, .46), 'pyr', .09); box((x, y - .84, 3.03), (.28, .26, .36), 'pyr', .07); [box((x + e * .14, y - .86, 2.27), (.13, .60, .16), 'pyr', .05) for e in (-1, 1)]; [box((x + e * .22, y + .55, 2.35), (.16, .56, .34), 'pyr', .07) for e in (-1, 1)]; box((x, y - .74, 3.29), (.54, .32, .05), 'gold', .012)
@model
def kingdoor():
    """The slab in front of the king. Three round holes for the seals; slab goes down when all are in."""
    part('body'); [box((s * 2.15, 0, 1.7), (.5, .95, 3.4), 'tomb', .04) for s in (-1, 1)]; box((0, 0, 3.56), (4.8, .95, .5), 'tomb', .04); [box((s * 1.90, e * .485, 1.7), (.10, .03, 3.3), 'gold', .008) for s in (-1, 1) for e in (-1, 1)]
    part('slab'); box((0, 0, 1.68), (3.86, .5, 3.34), 'tomb', .03)
    for e in (-1, 1):
        y = e * .255; [box((x, y, 1.68), (.06, .03, 3.1), 'gold', .006) for x in (-1.72, 1.72)]; [box((0, y, z), (3.5, .03, .06), 'gold', .006) for z in (.16, 3.18)]; lathe([(.60, 0), (.68, .01), (.68, .05), (.60, .06)], 'gold', (0, y, 1.75), (pi / 2 if e < 0 else -pi / 2, 0, 0), 48); [box((.92 * cos(a), y, 1.75 + .92 * sin(a)), (.40, .025, .05), 'gold', .006, (0, -a, 0)) for a in [2 * pi * k / 24 for k in range(24)]]
        for k in range(3): a = pi / 2 + k * 2 * pi / 3; lathe([(0, 0), (.17, 0), (.20, .012), (.20, .04), (.17, .045), (.17, .015), (0, .015)], 'dark', (.32 * cos(a), y, 1.75 + .32 * sin(a)), (pi / 2 if e < 0 else -pi / 2, 0, 0), 28)
    for k in range(3): a = pi / 2 + k * 2 * pi / 3; part('seal%d' % k); [(cyl((.32 * cos(a), e * .29, 1.75 + .32 * sin(a)), .165, .05, 'gold', (pi / 2, 0, 0), n=32), cyl((.32 * cos(a), e * .322, 1.75 + .32 * sin(a)), .07, .02, 'glow', (pi / 2, 0, 0), n=24)) for e in (-1, 1)]
@model
def find_seal():
    """A gold disc of the king: a sun with rays, a ring of blue stones."""
    part('body'); R = (pi / 2 - .22, 0, 0); c = Vector((0, 0, .24)); M3 = Euler(R).to_matrix(); W = lambda x, y, z: tuple(c + M3 @ Vector((x, y, z))); cyl(tuple(c), .21, .045, 'gold', R, n=48, bevel=.012)
    for e in (-1, 1): lathe([(.165, 0), (.205, .0), (.200, .014), (.170, .014)], 'gold', W(0, 0, e * .022), (R[0] if e > 0 else R[0] + pi, 0, 0), 48); [lathe([(0, 0), (.013, .003), (0, .012)], 'blue', W(.186 * cos(a), .186 * sin(a), e * .034), (R[0] if e > 0 else R[0] + pi, 0, 0), 10) for a in [2 * pi * k / 16 for k in range(16)]]; lathe([(0, .02), (.045, .014), (.06, 0)], 'relicglow', W(0, 0, e * .022), (R[0] if e > 0 else R[0] + pi, 0, 0), 28); [box(W(.108 * cos(a), .108 * sin(a), e * .025), (.075, .014, .010), 'gold', .003, (R[0], 0, 0)) if False else tube(W(.07 * cos(a), .07 * sin(a), e * .026), W(.150 * cos(a), .150 * sin(a), e * .026), .008, 'gold', 6) for a in [2 * pi * k / 16 + .19 for k in range(16)]]
    box((0, .03, .02), (.30, .22, .05), 'pyr', .012); box((0, .06, .07), (.10, .06, .10), 'pyr', .01)
@model
def find_crown():
    """The double crown of the king on a red cushion on a stand."""
    part('body'); lathe([(.42, 0), (.42, .06), (.34, .10), (.30, .62), (.36, .68), (.36, .74), (0, .74)], 'tomb', n=8); [box((.325 * cos(a), .325 * sin(a), .36), (.03, .14, .44), 'gold' if k % 2 else 'blue', .008, (0, 0, a)) for k, a in enumerate([2 * pi * j / 8 + pi / 8 for j in range(8)])]; box((0, 0, .80), (.50, .50, .12), 'red', .055); [lathe([(0, -.03), (.022, 0), (0, .03)], 'gold', (x, y, .80), n=12) for x in (-.235, .235) for y in (-.235, .235)]
    lathe([(.168, .87), (.182, .87), (.186, .95), (.172, .95), (.168, .87)], 'gold', n=48); lathe([(.150, .94), (.178, .95), (.190, 1.06), (.196, 1.10), (.186, 1.10), (.172, 1.04), (.150, .98)], 'gold', n=48); lathe([(.150, .94), (.158, 1.04), (.148, 1.20), (.112, 1.34), (.070, 1.41), (.080, 1.46), (.062, 1.53), (0, 1.55)], 'bone', n=40)
    for k in range(12): a = 2 * pi * k / 12; lathe([(0, 0), (.016, .004), (.012, .014), (0, .016)], ('gem', 'red', 'blue')[k % 3], (.183 * cos(a), .183 * sin(a), .91), (0, pi / 2, a), 12)
    pipe(bend([(0, -.180, .94), (0, -.235, .97), (0, -.215, 1.07), (0, -.265, 1.13)], .03, 6), .016, 'gold', 12); lathe([(0, 0), (.022, .01), (.018, .035), (0, .045)], 'gold', (0, -.262, 1.12), (.9, 0, 0), 14); hull([(-.012, .15, 1.0), (.012, .15, 1.0), (.012, .20, 1.0), (-.012, .20, 1.0), (-.010, .19, 1.46), (.010, .19, 1.46), (.010, .23, 1.46), (-.010, .23, 1.46)], [(0, 1, 2, 3), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)], 'gold', .004)
@model
def pharaoh():
    """The king, three metres high, sits with his hands on his knees and looks along +y."""
    part('body'); S = 'tomb'; box((0, 0, .16), (1.5, 2.2, .32), S, .03); box((0, -.42, .86), (1.24, 1.05, 1.10), S, .04); box((0, -.90, 1.75), (1.10, .16, .95), S, .03); [box((s * .625, -.42, .86), (.02, .80, .72), 'blue', .01) for s in (-1, 1)]; [box((s * .635, -.42, .62 + k * .24), (.02, .82, .05), 'gold', .006) for s in (-1, 1) for k in range(3)]
    for s in (-1, 1): capsule((s * .26, -.35, 1.52), (s * .26, .42, 1.50), .20, S, .175); capsule((s * .26, .44, 1.45), (s * .26, .46, .50), .165, S, .12); box((s * .26, .58, .39), (.24, .56, .15), S, .05); capsule((s * .52, -.38, 2.52), (s * .56, -.24, 1.98), .125, S, .105); capsule((s * .56, -.24, 1.96), (s * .34, .28, 1.74), .10, S, .08); box((s * .29, .36, 1.74), (.20, .34, .09), S, .035); capsule((s * .54, -.30, 2.18), (s * .55, -.27, 2.10), .135, 'gold', .13)
    flesh([((0, -.45, 1.55), (0, -.42, 2.0), .34, .30), ((0, -.42, 2.0), (0, -.42, 2.45), .30, .36), ((-.36, -.42, 2.52), (.36, -.42, 2.52), .18, .18), ((0, -.42, 2.6), (0, -.40, 2.86), .13, .12)], S, .02)
    lathe([(.17, 0), (.42, -.10), (.46, -.18), (.44, -.20), (.20, -.03)], 'gold', (0, -.40, 2.74), n=40); lathe([(.36, -.115), (.40, -.125), (.40, -.15), (.36, -.14)], 'blue', (0, -.40, 2.76), n=40); box((0, .22, 1.56), (.34, .50, .05), 'gold', .012); [box((0, .02 + k * .10, 1.59), (.30, .03, .02), 'blue', .004) for k in range(5)]; flesh([((0, -.36, 3.02), (0, -.32, 3.10), .20, .20), ((0, -.24, 2.94), (0, -.20, 2.90), .12, .10), ((0, -.14, 3.04), (0, -.11, 2.98), .035, .045)], S, .014)
    hull([(-.40, -.52, 2.62), (.40, -.52, 2.62), (.40, -.36, 2.62), (-.40, -.36, 2.62), (-.27, -.56, 3.28), (.27, -.56, 3.28), (.25, -.24, 3.30), (-.25, -.24, 3.30)], [(0, 1, 2, 3), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)], 'gold', .05); [box((s * .30, -.28, 2.80), (.15, .10, .52), 'gold', .03, (0, 0, 0)) for s in (-1, 1)]; [box((s * .30, -.225, 2.60 + k * .10), (.16, .02, .04), 'blue', .005) for s in (-1, 1) for k in range(5)]; [box((s * .075, -.138, 3.075), (.085, .03, .030), 'glassdark', .008) for s in (-1, 1)]; [box((s * .08, -.135, 3.125), (.11, .03, .016), 'blue', .005) for s in (-1, 1)]; cyl((0, -.13, 2.76), .035, .24, 'gold', (-.12, 0, 0), n=16); lathe([(.25, 3.27), (.28, 3.45), (.20, 3.75), (.11, 3.92), (.12, 4.0), (0, 4.06)], S, (0, -.38, 0), n=32); pipe([(0, -.16, 3.24), (0, -.10, 3.32), (0, -.12, 3.42), (0, -.05, 3.48)], .03, 'gold', 10)
@model
def lotus():
    """A column of the gallery, eight and a half metres, painted."""
    part('body'); box((0, 0, .10), (1.12, 1.12, .20), 'tomb', .03); lathe([(.50, .2), (.52, .30), (.46, .42), (.42, .5), (.44, 2.5), (.40, 6.6), (.39, 6.75)], 'tomb', n=24); [lathe([(r, z), (r + .02, z + .01), (r + .02, z + .10), (r, z + .11)], 'gold' if k % 2 == 0 else 'blue', n=32) for k, (r, z) in enumerate(((.42, 1.30), (.424, 1.42), (.428, 1.54), (.405, 6.10), (.402, 6.22), (.40, 6.34)))]
    [box((.432 * cos(a), .432 * sin(a), 3.8), (.03, .055, 4.2), 'blue' if k % 2 else 'gold', .008, (0, 0, a)) for k, a in enumerate([2 * pi * j / 12 for j in range(12)])]; lathe([(.39, 6.7), (.43, 6.9), (.62, 7.6), (.70, 7.85), (.62, 7.95), (0, 7.95)], 'tomb', n=36)
    for k in range(12): a = 2 * pi * k / 12; hull([(Vector((cos(a), sin(a), 0)) * r + Vector((-sin(a), cos(a), 0)) * w + Vector((0, 0, z))) for r, w, z in ((.44, -.08, 6.85), (.44, .08, 6.85), (.58, .14, 7.35), (.71, 0, 7.82), (.58, -.14, 7.35), (.40, -.07, 6.86), (.40, .07, 6.86), (.55, .12, 7.35), (.66, 0, 7.80), (.55, -.12, 7.35))], [(0, 1, 2, 3, 4), (9, 8, 7, 6, 5), (0, 5, 6, 1), (1, 6, 7, 2), (2, 7, 8, 3), (3, 8, 9, 4), (4, 9, 5, 0)], 'blue' if k % 2 else 'green2' if False else ('blue' if k % 2 else 'gold'), .006)
    box((0, 0, 8.22), (1.0, 1.0, .56), 'tomb', .03)
@model
def goldheap():
    """Coins, cups and vases in a heap."""
    part('body'); rn = random.Random(8); v = []; n = 26; m = 9
    for j in range(m + 1):
        for i in range(n): q = j / m; a = 2 * pi * i / n; r = (1.05 + .16 * sin(3 * a + 1) + .10 * sin(5 * a)) * q; v.append((r * cos(a), r * sin(a) * .8, .56 * (1 - q ** 1.4) + rn.uniform(-.012, .012) * (0 < j < m)))
    hull(v, [(j * n + i, j * n + n + i, j * n + n + (i + 1) % n, j * n + (i + 1) % n) for j in range(m) for i in range(n)], 'gold', 0, True)
    for k in range(170): a = rn.uniform(0, 6.283); q = rn.random() ** .6; r = (1.05 + .16 * sin(3 * a + 1) + .10 * sin(5 * a)) * q * 1.06; cyl((r * cos(a), r * sin(a) * .8, max(.012, .56 * (1 - min(1, q) ** 1.4)) + .012), .042, .010, 'gold', (rn.uniform(-.5, .5), rn.uniform(-.5, .5), 0), n=12, bevel=0)
    for at, k, r in (((.45, .18, .33), 1.0, (.5, .4, 0)), ((-.42, .22, .34), .8, (-.3, .9, 0)), ((-.1, -.42, .30), .9, (1.0, -.2, 0))): lathe([(0, 0), (.09 * k, .01), (.13 * k, .10 * k), (.14 * k, .20 * k), (.07 * k, .32 * k), (.05 * k, .38 * k), (.08 * k, .44 * k), (.065 * k, .44 * k), (.04 * k, .38 * k)], 'gold', at, r, 24); lathe([(.141 * k, .15 * k), (.147 * k, .18 * k), (.141 * k, .21 * k)], 'blue', at, r, 24)
    [lathe([(0, 0), (.035, .02), (.028, .05), (0, .06)], ('gem', 'red', 'blue')[k % 3], (rn.uniform(-.6, .6), rn.uniform(-.4, .4), .40 - .0 * k), (rn.uniform(0, 3), rn.uniform(0, 3), 0), 6) for k in range(9)]
@model
def garage():
    """Six by seven metres, open to +y. The gantry with its two brushes (gantry, brL, brR, brT) runs along the car while it is cared for."""
    part('body'); P = 'paint'; box((0, 0, .03), (5.9, 6.9, .06), 'concrete', .01); [box((s * 1.55, 0, .064), (.10, 6.5, .012), 'steel', .003) for s in (-1, 1)]; box((0, .0, .062), (.50, 5.0, .010), 'dark', .002); [box((0, -2.4 + k * .16, .068), (.48, .03, .010), 'steel', .002) for k in range(31)]
    for s in (-1, 1):
        [box((s * 2.86, y, 2.0), (.16, .16, 4.0), 'dark', .012) for y in (-3.38, -1.13, 1.13, 3.38)]; box((s * 2.86, 0, 3.98), (.18, 6.94, .20), 'dark', .012); box((s * 2.86, 0, .34), (.10, 6.8, .56), 'concrete', .02)
        [box((s * (2.86 + (.022 if k % 2 else -.022)), -3.27 + k * .1635, 2.24), (.052, .176, 3.26), 'white', .004) for k in range(41)]; box((s * 2.915, 0, 2.62), (.02, 6.7, .34), P, .004); [box((s * 2.80, y, z), (.05, 2.1, .07), 'dark', .008) for y in (-2.25, 0, 2.25) for z in (1.4, 2.9)]
        tube((s * 2.95, 3.44, 3.9), (s * 2.95, 3.44, .1), .045, 'steel', 12); cyl((s * 2.62, 3.52, .45), .09, .90, P, n=20); lathe([(.092, .52), (.097, .53), (.097, .66), (.092, .67)], 'dark', (s * 2.62, 3.52, 0), n=20)
    [box((-2.78 + k * .1635, -3.38 + (.022 if k % 2 else -.022), 2.24), (.176, .052, 3.26), 'white', .004) for k in range(35)]; box((0, -3.38, .34), (5.7, .10, .56), 'concrete', .02); box((0, -3.38, 4.02), (5.9, .18, .24), 'dark', .012)
    # roof on trusses with two windows, a barrel for the shutter, a sign, lamps
    ridge = 4.72; roof = lambda x: ridge - abs(x) * .21
    for s in (-1, 1): [box((s * 1.53, -3.42 + k * .1712, roof(1.53) + (.02 if k % 2 else -.02)), (3.16, .182, .050), 'white', .004, (0, s * .207, 0)) for k in range(41) if not 14 < k < 26 or s > 0 and False]; [box((s * x, 0, roof(x)), (w, 1.98, .026), 'white', .004, (0, s * .207, 0)) for x, w in ((.42, .86), (2.72, .82))]; box((s * 1.56, 0, roof(1.56) + .02), (1.52, 1.98, .02), 'screen', .004, (0, s * .207, 0)); [box((s * 1.56, y, roof(1.56) + .035), (1.56, .05, .05), 'dark', .006, (0, s * .207, 0)) for y in (-1.0, -.33, .33, 1.0)]; box((s * 3.10, 0, 4.03), (.16, 7.1, .12), 'steel', .03)
    box((0, 0, ridge + .03), (.34, 7.0, .05), P, .015); [(tube((-2.80, y, 4.02), (2.80, y, 4.02), .035, 'dark', 10), [tube((s * 2.8, y, 4.04), (0, y, ridge - .06), .035, 'dark', 10) for s in (-1, 1)], [tube((x, y, 4.02), (x, y, roof(x) - .05), .022, 'dark', 8) for x in (-1.4, 0, 1.4)]) for y in (-1.13, 1.13)]; hull([(-2.86, 3.40, 4.02), (2.86, 3.40, 4.02), (0, 3.40, ridge - .02), (-2.86, 3.34, 4.02), (2.86, 3.34, 4.02), (0, 3.34, ridge - .02)], [(0, 1, 2), (5, 4, 3), (0, 3, 4, 1), (1, 4, 5, 2), (2, 5, 3, 0)], 'white', .005); hull([(-2.86, -3.34, 4.02), (2.86, -3.34, 4.02), (0, -3.34, ridge - .02), (-2.86, -3.40, 4.02), (2.86, -3.40, 4.02), (0, -3.40, ridge - .02)], [(0, 1, 2), (5, 4, 3), (0, 3, 4, 1), (1, 4, 5, 2), (2, 5, 3, 0)], 'white', .005)
    cyl((0, 3.22, 3.80), .24, 5.5, 'grey', (0, pi / 2, 0), n=28); box((0, 3.44, 3.60), (5.5, .05, .24), 'grey', .01); box((0, 3.44, 3.47), (5.5, .08, .05), P, .012); box((0, 3.50, 4.10), (1.9, .10, .36), 'dark', .02); lathe([(.10, 0), (.14, .01), (.14, .05), (.10, .06), (.10, 0)], 'white', (-.55, 3.55, 4.10), (-pi / 2, 0, 0), 24); [box((-.55 + .135 * cos(a), 3.58, 4.10 + .135 * sin(a)), (.05, .05, .045), 'white', .006, (0, -a, 0)) for a in [k * pi / 4 for k in range(8)]]; box((.20, 3.57, 4.10), (.62, .03, .07), 'white', .01, (0, -.5, 0)); [box((.20 + e * .28, 3.57, 4.10 + e * .15), (.17, .035, .15), 'white', .03, (0, -.5, 0)) for e in (-1, 1)]; [flood((x, 3.56, 4.0), (.3, 0, 0)) for x in (-1.7, 1.7)]
    [(box((x, y, 3.86), (.16, 1.3, .06), 'dark', .012), box((x, y, 3.825), (.11, 1.24, .02), 'glow', .004)) for x in (-1.0, 1.0) for y in (-2.1, 2.1)]
    # along the walls: a bench with a vice, tools on a board, tyres, drums, a compressor, a hose on its reel
    box((2.52, -2.10, .93), (.52, 2.2, .07), 'wood', .012); [box((2.52, -2.10 + e * 1.0, .48), (.46, .08, .84), 'dark', .012) for e in (-1, 1)]; box((2.52, -2.1, .42), (.44, 1.9, .04), 'steel', .006); [box((2.52, -2.6 + k * .40, .55 + .05 * (k % 2)), (.32, .28, .22 + .1 * (k % 2)), (P, 'red', 'green', 'dark')[k], .02) for k in range(4)]; box((2.40, -1.25, 1.03), (.20, .14, .13), 'dark', .02); box((2.24, -1.25, 1.09), (.07, .16, .12), 'dark', .012); tube((2.32, -1.42, 1.06), (2.32, -1.10, 1.06), .012, 'steel', 8)
    box((2.79, -2.10, 1.78), (.03, 2.1, 1.05), 'wood', .008)
    for k in range(8): y = -3.0 + k * .26; l = .22 + .05 * (k % 3); (box((2.755, y, 1.95), (.02, .035, l), 'steel', .006), box((2.755, y, 1.95 + l / 2), (.025, .08, .06), 'steel', .010)) if k % 2 else (box((2.755, y, 1.98), (.025, .035, l), 'wood', .008), box((2.755, y, 1.98 + l / 2), (.05, .13, .06), 'dark', .010))
    [lathe([(.20, -.10), (.36, -.12), (.42, -.07), (.42, .07), (.36, .12), (.20, .10), (.20, -.10)], 'rubber', (-2.38, -2.85, .19 + k * .25), n=30) for k in range(4)]; [cyl((-2.42, -1.95 + k * .62, .50), .27, .86, ('green', 'red')[k], n=30, bevel=.015) for k in range(2)]; [lathe([(.272, z), (.285, z + .015), (.272, z + .03)], ('green', 'red')[k], (-2.42, -1.95 + k * .62, 0), n=30) for k in range(2) for z in (.34, .64)]; cyl((-2.46, .30, .42), .22, 1.0, P, (pi / 2, 0, 0), n=28, bevel=.04); box((-2.46, .18, .76), (.26, .36, .28), 'dark', .03); cyl((-2.30, .50, .76), .13, .05, 'steel', (0, pi / 2, 0), n=22); lathe([(.10, -.06), (.24, -.07), (.24, -.05), (.13, -.04), (.13, .04), (.24, .05), (.24, .07), (.10, .06)], 'red', (-2.72, 1.30, 1.95), (0, pi / 2, 0), 32); [lathe([(.14 + j * .03, -.03), (.165 + j * .03, 0), (.14 + j * .03, .03)], 'rubber', (-2.72, 1.30, 1.95), (0, pi / 2, 0), 30) for j in range(3)]
    part('gantry', (0, -2.6, 0)); [box((s * 2.02, -2.6, 1.72), (.18, .34, 3.30), P, .03) for s in (-1, 1)]; [box((s * 1.98, -2.6, .13), (.34, .70, .14), 'dark', .03) for s in (-1, 1)]; [cyl((s * 1.98, -2.6 + e * .25, .10), .07, .10, 'steel', (0, pi / 2, 0), n=18) for s in (-1, 1) for e in (-1, 1)]; box((0, -2.6, 3.46), (4.22, .40, .22), P, .03); [box((s * 1.92, -2.44, 1.8), (.03, .03, 2.7), 'steel', .004) for s in (-1, 1)]; pipe(bend([(-1.86, -2.36, .5), (-1.86, -2.36, 3.28), (1.86, -2.36, 3.28), (1.86, -2.36, .5)], .16), .028, 'copper', 10); [cyl((s * 1.80, -2.36, .7 + k * .36), .022, .08, 'steel', (0, pi / 2, 0), n=10) for s in (-1, 1) for k in range(7)]; [box((s * 1.65, -2.6, 3.28), (.24, .24, .20), 'dark', .03) for s in (-1, 1)]; lamp((0, -2.6, 3.60))
    def brush(at, h, rot):
        cyl(at, .05, h, 'steel', rot, n=14); q = 9; Rm = Euler(rot).to_matrix(); [lathe([(.05, 0), (.27 + .02 * (k % 2), .02), (.28, h / q * .45), (.27, h / q * .86), (.05, h / q * .9)], 'blue' if k % 2 else 'canvas', tuple(Vector(at) + Rm @ Vector((0, 0, -h / 2 + k * h / q))), rot, 14) for k in range(q)]
    part('brL', (-1.66, -2.6, 0)); brush((-1.66, -2.6, 1.75), 2.7, (0, 0, 0)); part('brR', (1.66, -2.6, 0)); brush((1.66, -2.6, 1.75), 2.7, (0, 0, 0)); part('brT', (0, -2.6, 3.05)); brush((0, -2.6, 3.05), 2.7, (0, pi / 2, 0))
@model
def campt():
    """A bandit tent: a ragged black cloth over poles, open to +y, with rugs."""
    part('body'); rn = random.Random(3); T = [(-1.5, -1.2, .75), (-1.55, 1.25, 1.35), (0, -1.0, 1.75), (0, 1.35, 2.25), (1.5, -1.2, .75), (1.55, 1.25, 1.35)]; [tube((x, y, 0), (x, y, z + .10), .035, 'wood', 10) for x, y, z in T]
    def top(u, v): x = -1.95 + 3.9 * u; y = -1.75 + 3.4 * v; k = 1 - abs(2 * u - 1); z = (.36 + (1.42 * k ** .8)) * (.72 + .30 * v) + .22 * v - .10 * sin(pi * u * 2) ** 2; b = .02 * sin(u * 34) * (1 - k) + .012 * sin(v * 29); return (x, y + .06 * sin(u * 41) * (v > .97), z + b + .02)
    sheet(top, 40, 26, ('dark', 'dark', 'cloth', 'dark'), .02, 9); [sheet(lambda u, v, s=s: (s * (1.92 + .20 * v + .04 * sin(u * 26)), -1.7 + 2.9 * u, (.36 + .10 * u) * (1 - v) + .02), 20, 6, ('dark',), .02) for s in (-1, 1)]; sheet(lambda u, v: (-1.9 + 3.8 * u, -1.72 - .14 * v + .03 * sin(u * 30), ((.30 + 1.42 * (1 - abs(2 * u - 1)) ** .8) * .72) * (1 - v) + .02), 30, 6, ('dark',), .02)
    for x, y, z in T:
        if abs(x) > 1: s = 1 if x > 0 else -1; e = 1 if y > 0 else -1; tube((x * 1.22, y * 1.2, z * .62 if e < 0 else z * .8), (x + s * 1.25, y + e * .75, .02), .010, 'canvas', 6); tube((x + s * 1.20, y + e * .72, .20), (x + s * 1.30, y + e * .78, -.10), .022, 'wood', 8)
    box((0, .1, .02), (2.5, 2.3, .03), 'red', .006); [box((0, .1 + e * 1.05, .037), (2.4, .10, .006), 'canvas', .002) for e in (-1, 1)]; [box((x, .1, .037), (.26, .26, .006), 'blue', .002, (0, 0, pi / 4)) for x in (-.8, 0, .8)]; box((-.75, -.75, .14), (.95, .60, .20), 'cloth', .09); box((.80, -.80, .12), (.80, .55, .16), 'red', .07); box((1.0, .1, .22), (.50, .36, .40), 'wood', .02); lathe([(0, 0), (.09, .01), (.11, .10), (.05, .20), (.06, .24)], 'copper', (1.0, .1, .42), n=20); box((-.35, .62, .10), (.24, .24, .16), 'cloth', .07)
@model
def camploot():
    """What they have stolen, under a net: chest, crates, sacks. The lid opens when it is taken."""
    part('body'); box((0, 0, .30), (1.10, .66, .50), 'wood', .02); [box((x, 0, .30), (.08, .70, .54), 'dark', .012) for x in (-.40, .40)]; box((0, .345, .46), (.16, .03, .18), 'gold', .01); box((0, 0, .53), (.98, .54, .06), 'gold', .02)
    rn = random.Random(4); [cyl((rn.uniform(-.44, .44), rn.uniform(-.24, .24), .575 + rn.uniform(0, .03)), .05, .012, 'gold', (rn.uniform(-.4, .4), rn.uniform(-.4, .4), 0), n=12, bevel=0) for k in range(40)]
    [box(at, sz, 'wood', .015, (0, 0, r)) for at, sz, r in (((-1.25, -.35, .36), (.80, .70, .72), .2), ((-1.15, -.30, 1.02), (.62, .55, .56), -.15), ((1.20, -.45, .30), (.70, .62, .60), -.3))]; [box((at[0], at[1], at[2] + e * sz[2] * .42), (sz[0] + .03, sz[1] + .03, .07), 'dark', .008, (0, 0, r)) for at, sz, r in (((-1.25, -.35, .36), (.80, .70, .72), .2), ((-1.15, -.30, 1.02), (.62, .55, .56), -.15), ((1.20, -.45, .30), (.70, .62, .60), -.3)) for e in (-1, 1)]
    [lathe([(0, 0), (.24 * k, .02), (.30 * k, .16 * k), (.27 * k, .40 * k), (.10 * k, .56 * k), (.13 * k, .64 * k), (.04, .65 * k)], m, at, (r, 0, k), 18) for at, k, r, m in (((1.05, .35, 0), 1.0, 0, 'cloth'), ((1.55, .25, 0), .85, .12, 'canvas'), ((-.75, .62, 0), .8, -.1, 'cloth'), ((.45, -.75, 0), 1.0, 0, 'canvas'), ((1.22, -.42, .60), .7, .2, 'cloth'))]; [cyl((-.35 + k * .30, -.80, .30), .14, .55, 'green', n=22, bevel=.02) for k in range(2)]
    part('lid', (0, -.33, .55)); prism([(.33 * cos(a), .33 * sin(a) * .8) for a in [pi * k / 12 for k in range(13)]], 1.12, 'wood', (-.56, 0, .56), (pi / 2, 0, pi / 2), .012); [prism([(.35 * cos(a), .35 * sin(a) * .82) for a in [pi * k / 12 for k in range(13)]], .08, 'dark', (x - .04, 0, .555), (pi / 2, 0, pi / 2), .006) for x in (-.40, .40)]
@model
def campmast():
    """A look-out on four legs with the black flag of the band."""
    part('body'); [tube((x * 1.05, y * 1.05, -.2), (x * .62, y * .62, 3.6), .06, 'wood', 10) for x in (-1, 1) for y in (-1, 1)]; [tube((x0 * k, y0 * k, z), (x1 * k1, y1 * k1, z1), .03, 'wood', 8) for x0, y0, x1, y1 in ((-1, -1, 1, -1), (1, -1, 1, 1), (1, 1, -1, 1), (-1, 1, -1, -1)) for k, z, k1, z1 in ((.98, .5, .80, 2.1), (.80, 2.1, .66, 3.3))]; [box((-.70 + k * .20, 0, 3.55), (.185, 1.55, .05), 'wood', .008) for k in range(8)]; [tube((x * .72, y * .72, 3.5), (x * .72, y * .72, 5.2), .035, 'wood', 8) for x in (-1, 1) for y in (-1, 1)]; [pipe([(x * .72, y * .72, z) for x, y in ((-1, 1), (-1, -1), (1, -1), (1, 1))], .025, 'wood', 6) for z in (4.05, 4.45)]
    sheet(lambda u, v: (-1.05 + 2.1 * u, -1.05 + 2.1 * v, 5.45 - .9 * max(abs(u - .5), abs(v - .5)) ** 1.3 + .02 * sin(u * 23 + v * 17)), 20, 20, ('dark', 'cloth'), .02, 4); ladder(0, 1.02, 0, 3.6, .5); tube((-.72, -.72, 4.6), (-.72, -.72, 7.4), .03, 'wood', 8); lathe([(0, 0), (.05, .02), (0, .10)], 'gold', (-.72, -.72, 7.4), n=12); lathe([(.05, 0), (.10, .02), (.08, .20), (.03, .26), (0, .27)], 'copper', (.45, .45, 3.58), n=16); box((.35, -.35, 3.70), (.40, .40, .24), 'cloth', .08)
    part('flag', (-.72, -.72, 6.7)); sheet(lambda u, v: (-.70 + 1.55 * u, -.72 + .10 * sin(u * 6) * u, 6.28 + .85 * v * (1 - .12 * u) + .05 * sin(u * 5)), 22, 8, ('dark',), .012); sheet(lambda u, v: (-.70 + 1.55 * (.32 + .30 * u), -.735 + .10 * sin((.32 + .30 * u) * 6) * (.32 + .30 * u), 6.28 + .85 * (.30 + .40 * v) + .05 * sin((.32 + .30 * u) * 5)), 8, 6, ('red',), .012)
@model
def potfire():
    part('body'); [tube((.55 * cos(a), .55 * sin(a), 0), (.03 * cos(a), .03 * sin(a), 1.35), .022, 'wood', 8) for a in (.4, 2.5, 4.6)]; tube((0, 0, 1.30), (0, 0, .82), .008, 'dark', 6); lathe([(0, 0), (.14, .02), (.20, .12), (.19, .24), (.21, .27), (.19, .28), (.17, .24), (0, .22)], 'dark', (0, 0, .46), n=28); pipe([(-.19, 0, .72), (-.10, 0, .82), (0, 0, .84), (.10, 0, .82), (.19, 0, .72)], .008, 'dark', 6); [box((1.25 * cos(a), 1.25 * sin(a), .13), (.62, .34, .26), 'wood', .05, (0, 0, a + pi / 2)) for a in (.2, 1.9, 3.7)]
@model
def pump():
    """Sand pump: a riveted drum, two engines that drive it with belts and wheels, a beam on top. pulL, pulR turn, rodL, rodR go up and down."""
    part('body'); box((0, 0, .11), (2.9, 2.9, .22), 'concrete', .04); [box((x, y, .235), (.34, .34, .03), 'steel', .006) for x in (-1.2, 1.2) for y in (-1.2, 1.2)]; bolts([(x + a, y + b, .255) for x in (-1.2, 1.2) for y in (-1.2, 1.2) for a in (-.11, .11) for b in (-.11, .11)], .020, 'dark'); lathe([(.86, .22), (.92, .26), (.92, .34), (.86, .38), (.86, 1.40), (.92, 1.43), (.92, 1.51), (.80, 1.60), (.40, 1.72), (.40, 1.80), (0, 1.80)], 'paint', n=52)
    for z in (.62, .90, 1.18): lathe([(.862, z - .035), (.874, z - .03), (.874, z + .03), (.862, z + .035)], 'dark', n=52); bolts([(.878 * cos(a), .878 * sin(a), z) for a in [2 * pi * k / 30 for k in range(30)]], .010, 'steel')
    bolts([(.89 * cos(a), .89 * sin(a), z) for a in [2 * pi * k / 20 for k in range(20)] for z in (.395, 1.52)], .020, 'steel'); [box((.90 * cos(a), .90 * sin(a), .80), (.10, .035, .92), 'dark', .010, (0, 0, a)) for a in [k * pi / 3 + .52 for k in range(6)]]; lathe([(0, -.03), (.21, -.03), (.23, 0), (.21, .035), (0, .06)], 'steel', (0, -.87, .88), (pi / 2, 0, 0), 32); bolts([(.19 * cos(a), -.915, .88 + .19 * sin(a)) for a in [k * pi / 4 for k in range(8)]], .016, 'dark', (pi / 2, 0, 0))
    for s in (-1, 1):
        x = s * .98; box((x, .92, .30), (.62, .90, .14), 'dark', .02); box((x, .98, .58), (.44, .56, .42), 'paint', .04); [box((x, .98 + (k - 2.5) * .085, .82), (.40, .030, .16), 'steel', .005) for k in range(6)]; cyl((x, .98, .94), .10, .10, 'dark', n=20); [box((x + s * .225, .98 + (k - 1.5) * .11, .56), (.02, .06, .24), 'dark', .005) for k in range(4)]; lathe([(.035, 0), (.045, .01), (.045, .24), (.062, .26), (.062, .60), (.04, .64), (.035, .80), (.027, .80), (.027, .62)], 'rust', (x + s * .12, 1.24, .74), n=18); box((x, 1.30, .60), (.26, .10, .22), 'dark', .02); cyl((x, 1.36, .60), .075, .02, 'steel', (pi / 2, 0, 0), n=20)
        lathe([(.24, -.02), (.30, -.02), (.30, .02), (.24, .02), (.24, -.02)], 'dark', (s * .70, .62, 1.0), (0, pi / 2, 0), 30); box((s * .70, .62, .60), (.08, .16, .80), 'dark', .015); box((s * .60, 0, 1.92), (.10, .14, .40), 'dark', .015)
    pipe(bend([(0, -.8, .55), (0, -1.28, .55), (0, -1.28, 1.42)], .26), .16, 'steel', 20); [lathe([(.16, -.03), (.23, -.03), (.23, .03), (.16, .03)], 'copper', at, r, 28) for at, r in (((0, -.93, .55), (pi / 2, 0, 0)), ((0, -1.28, .95), (0, 0, 0)), ((0, -1.28, 1.40), (0, 0, 0)))]; lathe([(.12, 0), (.15, .015), (.12, .03), (.095, .015), (.12, 0)], 'red', (0, -1.50, .95), (pi / 2, 0, 0), 24); tube((0, -1.44, .95), (0, -1.52, .95), .018, 'steel', 10); panel((-1.02, -1.10, .75), rot=(0, 0, .0)); cyl((.45, -.80, 1.32), .085, .05, 'steel', (pi / 2, 0, .5), n=26); cyl((.462, -.826, 1.32), .07, .012, 'bone', (pi / 2, 0, .5), n=26, bevel=0); ladder(-1.0, 0, .24, 1.5, .34); rail([(-.66, -.42, 1.62), (-.66, .42, 1.62)], .34, 'steel')
    for s, n in ((-1, 'pulL'), (1, 'pulR')): x = s * .82; part(n, (x, .62, 1.0)); lathe([(.29, -.035), (.33, -.045), (.33, .045), (.29, .035), (.27, 0), (.29, -.035)], 'steel', (x, .62, 1.0), (0, pi / 2, 0), 36); [box((x, .62 + .16 * cos(a), 1.0 + .16 * sin(a)), (.035, .26, .05), 'paint', .008, (a, 0, 0)) for a in [k * pi / 3 for k in range(6)]]; cyl((x, .62, 1.0), .07, .16, 'dark', (0, pi / 2, 0), n=20); cyl((x + s * .05, .62, 1.17), .03, .10, 'steel', (0, pi / 2, 0), n=14)
    for s, n in ((-1, 'rodL'), (1, 'rodR')): part(n, (s * .60, .22, 1.75)); tube((s * .60, .22, 1.55), (s * .60, .22, 2.12), .030, 'steel', 14); cyl((s * .60, .22, 2.12), .05, .09, 'dark', (0, pi / 2, 0), n=16); cyl((s * .60, .22, 1.66), .075, .10, 'copper', n=20)
    part('turret', (0, 0, 1.8)); cyl((0, 0, 1.88), .36, .16, 'steel', n=36); bolts([(.29 * cos(a), .29 * sin(a), 1.965) for a in [k * pi / 5 for k in range(10)]], .020, 'dark'); pipe(bend([(0, 0, 1.9), (0, 0, 2.35), (0, .75, 2.45)], .26), .19, 'paint', 20); [lathe([(.19, 0), (.255, 0), (.255, .05), (.19, .05)], 'dark', (0, 0, z), n=28) for z in (2.02,)]; lathe([(.27, 0), (.27, .07), (.2, .07)], 'copper', (0, .62, 2.43), (-pi / 2 + .13, 0, 0), 28); lamp((0, .40, 2.58), 'glow', .05); part('fan', (0, 0, 1.8)); [box((.30 * cos(a), .30 * sin(a), 1.99), (.05, .05, .05), 'glow', .01) for a in (0, pi)]
@model
def nozzle():
    """The mouth of the hose, lying in the sand with its feet spread"""
    part('body'); lathe([(.20, .95), (.22, .70), (.24, .55), (.46, .12), (.50, .02), (.44, .02), (.40, .12), (.18, .55)], 'dark', n=32); lathe([(.47, .06), (.53, .06), (.53, .12), (.47, .12)], 'paint', n=32); lathe([(.28, .72), (.28, .80), (.20, .80)], 'copper', n=24)
    for k in range(3): a = k * 2 * pi / 3 + .5; tube((.24 * cos(a), .24 * sin(a), .6), (.85 * cos(a), .85 * sin(a), .02), .03, 'steel'); cyl((.85 * cos(a), .85 * sin(a), .02), .13, .03, 'steel', n=16)
@model
def pipefoot():
    part('body'); [tube((s * .34, 0, -1.4), (s * .10, 0, .02), .035, 'dark', 8) for s in (-1, 1)]; box((0, 0, -.02), (.42, .12, .08), 'dark', .02); lathe([(.185, -.05), (.20, -.05), (.20, .05), (.185, .05), (.185, -.05)], 'copper', (0, 0, .17), (pi / 2, 0, 0), 24)
@model
def outlet():
    part('body'); box((0, 0, .09), (1.9, 1.9, .18), 'concrete', .03); lathe([(.62, .18), (.66, .24), (.66, 1.0), (.50, 1.28), (.28, 1.42), (.28, 1.62), (0, 1.62)], 'paint', (0, -.15, 0), n=36); [lathe([(.66, z - .03), (.70, z - .02), (.70, z + .02), (.66, z + .03)], 'dark', (0, -.15, 0), n=36) for z in (.36, .9)]; lathe([(.27, 0), (.27, .07), (.19, .07)], 'copper', (0, -.15, 1.60), n=24); [box((sx * .78, sy * .78, .55), (.09, .09, .8), 'dark', .015) for sx in (-1, 1) for sy in (-1, 1)]; [tube((-.78, y, .92), (.78, y, .92), .028, 'dark') for y in (-.78, .78)]; [tube((x, -.78, .92), (x, .78, .92), .028, 'dark') for x in (-.78, .78)]
    part('out'); chute(1.0)
@model
def charge():
    part('body'); [cyl((x, y, .20), .052, .40, 'red', n=20, bevel=.008) for x, y in ((0, 0), (.105, 0), (-.105, 0), (.052, .091), (-.052, .091), (.052, -.091), (-.052, -.091))]; [cyl((x, y, .405), .044, .012, 'canvas', n=16, bevel=.003) for x, y in ((0, 0), (.105, 0), (-.105, 0), (.052, .091), (-.052, .091), (.052, -.091), (-.052, -.091))]; [lathe([(.150, z - .02), (.166, z - .018), (.166, z + .018), (.150, z + .02)], 'leather', n=6) for z in (.11, .29)]; box((0, .165, .22), (.17, .05, .14), 'dark', .012); cyl((-.04, .195, .24), .014, .012, 'glow', (pi / 2, 0, 0), n=12); pipe(bend([(0, 0, .40), (.02, 0, .50), (.10, .04, .56), (.16, .02, .50)], .04), .009, 'canvas', 8); box((0, 0, .012), (.46, .46, .024), 'wood', .006)
    part('spark', (.16, .02, .50)); lathe([(0, -.03), (.03, 0), (0, .03)], 'heat', (.16, .02, .50), n=12)
def fur(bones, mat, voxel=.022, fold=.012, scale=.10, ratio=.4): return drape(bones, mat, voxel, fold, scale, ratio, .5)
@model
def camel():
    """A dromedary, 2.25 m at the hump, faces +y. bags = its saddle and baskets, load = the sand in them."""
    part('body', (0, 0, 1.35)); fur([((0, -.60, 1.42), (0, -.12, 1.36), .225, .30), ((0, -.12, 1.36), (0, .44, 1.31), .30, .285), ((0, -.30, 1.56), (0, .06, 1.60), .19, .22), ((0, -.17, 1.74), (0, -.08, 1.93), .175, .085), ((0, .40, 1.36), (0, .68, 1.42), .25, .212), ((0, .38, 1.16), (0, .58, 1.18), .175, .13), ((-.12, -.60, 1.34), (-.14, -.63, 1.08), .185, .150), ((.12, -.60, 1.34), (.14, -.63, 1.08), .185, .150), ((-.13, .44, 1.30), (-.14, .45, 1.06), .160, .125), ((.13, .44, 1.30), (.14, .45, 1.06), .160, .125), ((0, -.45, 1.17), (0, -.05, 1.10), .13, .20)], 'camel', .026, .010, .13, .5); fur([((0, -.13, 1.900), (0, -.075, 1.975), .092, .058)], 'hide', .012, .012, .028); flesh([((0, .50, 1.02), (0, .56, 1.02), .060, .055)], 'leather', .010)
    part('tail', (0, -.80, 1.44)); fur([((0, -.79, 1.45), (0, -.91, 1.20), .036, .022), ((0, -.91, 1.20), (0, -.93, .98), .020, .018)], 'camel', .008, .004); fur([((0, -.93, 1.00), (0, -.935, .80), .024, .040), ((0, -.935, .80), (0, -.93, .72), .038, .012)], 'hide', .007, .012, .03)
    part('neck', (0, .68, 1.42)); fur([((0, .68, 1.42), (0, .92, 1.19), .200, .138), ((0, .90, 1.19), (0, 1.16, 1.22), .140, .112), ((0, 1.16, 1.22), (0, 1.33, 1.46), .112, .092), ((0, 1.33, 1.46), (0, 1.39, 1.84), .092, .080)], 'camel', .020, .008, .12, .5); fur([((0, .94, 1.085), (0, 1.02, 1.055), .070, .078), ((0, 1.02, 1.055), (0, 1.20, 1.14), .078, .070), ((0, 1.20, 1.14), (0, 1.38, 1.42), .066, .052), ((0, 1.38, 1.42), (0, 1.44, 1.70), .050, .040)], 'hide', .016, .022, .045)
    part('head', (0, 1.38, 1.84)); fur([((0, 1.36, 1.91), (0, 1.48, 1.955), .092, .098), ((0, 1.48, 1.94), (0, 1.72, 1.865), .080, .056), ((0, 1.72, 1.865), (0, 1.845, 1.825), .056, .060), ((0, 1.50, 1.85), (0, 1.76, 1.785), .050, .036), ((0, 1.76, 1.785), (0, 1.80, 1.765), .036, .034)], 'camel', .010, .004, .08, .55); fur([((0, 1.33, 1.99), (0, 1.44, 2.035), .052, .046)], 'hide', .008, .014, .03)
    flesh([((-.028, 1.875, 1.835), (.028, 1.875, 1.835), .030, .030), ((-.02, 1.822, 1.775), (.02, 1.822, 1.775), .024, .024)], 'hide', .006)
    for s in (-1, 1): flesh([((s * .078, 1.35, 1.995), (s * .128, 1.325, 2.075), .026, .019), ((s * .128, 1.325, 2.075), (s * .140, 1.32, 2.095), .019, .008)], 'camel', .007); lathe([(0, -.026), (.018, -.018), (.026, 0), (.018, .018), (0, .026)], 'dark', (s * .080, 1.545, 1.955), n=18); flesh([((s * .062, 1.505, 1.992), (s * .080, 1.590, 1.984), .022, .016), ((s * .072, 1.520, 1.926), (s * .076, 1.580, 1.924), .014, .012)], 'camel', .006); box((s * .096, 1.55, 1.975), (.022, .062, .005), 'dark', .001, (0, s * .35, 0)); flesh([((s * .030, 1.892, 1.858), (s * .042, 1.878, 1.870), .008, .006)], 'dark', .003)
    [wrap((0, 1.70, 1.852), .072, .070, pi / 2 - .3, .010, 'rug', 0, 28, 0), wrap((0, 1.42, 1.93), .112, .116, pi / 2 - .2, .010, 'rug', 0, 28, 0)]; [tube((s * .070, 1.69, 1.86), (s * .108, 1.43, 1.95), .009, 'rug', 6) for s in (-1, 1)]; [lathe([(0, -.016), (.014, -.004), (.004, .012)], 'red', (s * .085, 1.63, 1.80), n=12) for s in (-1, 1)]
    for s, a in ((-1, 'L'), (1, 'R')):
        for y, b in ((.46, 'F'), (-.62, 'B')):
            back = b == 'B'; k = -.05 if back else 0; part('leg' + b + a, (s * .15, y, 1.12)); fur([((s * .15, y, 1.13), (s * .16, y + .03 + k * .4, .90), .145 if back else .112, .092 if back else .078), ((s * .16, y + .03 + k * .4, .90), (s * .16, y + k, .66), .080 if back else .070, .056)], 'camel', .019, .007, .10, .5)
            part('shin' + b + a, (s * .16, y + k, .62)); fur([((s * .16, y + k, .655), (s * .16, y + k * .9, .575), .066, .062), ((s * .16, y + k * .9, .56), (s * .16, y + k * .3, .30), .048, .037), ((s * .16, y + k * .3, .30), (s * .16, y, .16), .037, .042), ((s * .16, y, .15), (s * .16, y + .015, .060), .048, .064)], 'camel', .015, .004, .08, .5); flesh([((s * .16, y + k + .045, .650), (s * .16, y + k + .045, .600), .030, .028)], 'leather', .007) if not back else None; [flesh([((s * .16 + t * .034, y - .015, .034), (s * .16 + t * .040, y + .100, .032), .046, .036)], 'hide', .008) for t in (-1, 1)]; [flesh([((s * .16 + t * .040, y + .135, .036), (s * .16 + t * .041, y + .150, .026), .014, .008)], 'dark', .004) for t in (-1, 1)]
    part('bags', (0, 0, 1.35)); M_ = [((s * .355, y, 1.42), (s * .40, y, .98), .20, .22) for s in (-1, 1) for y in (-.28, .16)]; [drape([b], 'hide', .024, .012, .10) for b in M_]; drape([((0, -.38, 1.42), (0, .24, 1.37), .335, .352), ((0, -.27, 1.60), (0, .06, 1.64), .245, .268), ((0, -.20, 1.72), (0, -.06, 1.74), .215, .215)], 'rug', .014, .008, .08); [flesh([((-.17, y, 1.66), (0, y, 1.86 + k), .020, .020), ((.17, y, 1.66), (0, y, 1.86 + k), .020, .020), ((0, y, 1.84 + k), (0, y, 1.93 + k), .021, .024)], 'wood', .007) for y, k in ((-.36, 0), (.22, -.02))]; [tube((s * .175, -.40, 1.66), (s * .175, .27, 1.66), .017, 'wood', 8) for s in (-1, 1)]; [tube((s * .40, y, 1.62), (s * .42, y, 1.20), .018, 'leather', 8) for s in (-1, 1) for y in (-.28, .16)]; [wrap((s * .39, y, 1.55), .155, .165, 0, .022, 'leather', 0, 28, 0) for s in (-1, 1) for y in (-.28, .16)]; [tube((s * (.12 + .05 * k), .40, 1.15 - .0 * k), (s * (.12 + .05 * k), .40, 1.02), .010, 'red', 6) for s in () for k in range(3)]
    part('load', (0, 0, 1.52)); [lathe([(.150, 0), (.12, .06), (.06, .10), (0, .12)], 'sand', (s * .39, y, 1.52), n=20) for s in (-1, 1) for y in (-.28, .16)]
@model
def sweeper():
    """The truck with a closed hopper, two round brooms in front and a roller underneath. 800 loads."""
    frame(); [lathe([(0, -.08), (.05, -.07), (.075, -.01), (.08, .02), (.068, .024), (.068, .01), (0, .01)], 'dark', (x, 1.72, 2.62), (-pi / 2, 0, 0), 24) for x in (-.5, 0, .5)]; [cyl((x, 1.735, 2.62), .066, .01, 'lamp', (pi / 2, 0, 0), n=24, bevel=0) for x in (-.5, 0, .5)]; lathe([(.045, 0), (.055, .01), (.055, .9), (.075, .92), (.075, 1.42), (.050, 1.46), (.045, 1.72), (.036, 1.72), (.036, 1.5)], 'rust', (1.05, .24, .92), n=24)
    [box((s * 1.225, -1.57, 1.10), (.04, 3.2, .05), 'steel', .008) for s in (-1, 1)]; [bolts([(s * 1.222 + s * (z - 1.6) * .05, y + d, z) for z in (1.15, 1.6, 2.1) for d in (-.07, .07)], .013, 'steel', (0, pi / 2, 0)) for s in (-1, 1) for y in (-2.9, -1.95, -1.15, -.25)]; [slab4([(s * .78, -3.42, .30), (s * 1.24, -3.42, .30), (s * 1.24, -3.36, .80), (s * .78, -3.36, .80)][::s], 'rubber', .012, .003) for s in (-1, 1)]; ladder(1.27, -2.45, .9, 2.4, .3); pipe(bend([(s, -3.1, 2.40) if False else (1.1, -3.1, 2.40), (1.1, -3.1, 2.95), (1.1, -.2, 2.95), (1.1, -.2, 2.40)], .1, 5), .018, 'steel', 8)
    # the hopper: ribs outside, a slit of glass on each side
    hull([(-1.12, -3.15, .92), (1.12, -3.15, .92), (1.12, .10, .92), (-1.12, .10, .92), (-1.22, -3.32, 2.35), (1.22, -3.32, 2.35), (1.22, .18, 2.35), (-1.22, .18, 2.35)], [(0, 1, 2, 3), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)], 'paint', .05); [box((0, y, 2.36), (2.5, .10, .10), 'dark', .02) for y in (-3.30, .16)]; [box((s * 1.21, -1.57, 2.36), (.10, 3.5, .10), 'dark', .02) for s in (-1, 1)]
    [box((s * 1.20, y, 1.62), (.07, .10, 1.36), 'dark', .02, (0, s * .05, 0)) for s in (-1, 1) for y in (-2.9, -1.95, -1.15, -.25)]; [box((s * 1.185, -1.55, 1.66), (.03, .62, .92), 'glass', .01, (0, s * .05, 0)) for s in (-1, 1)]; box((0, -3.30, 1.40), (1.9, .08, .74), 'white', .03, (-.10, 0, 0)); [cyl((s * .7, -3.36, 1.03), .07, .04, 'red', (pi / 2, 0, 0), n=14) for s in (-1, 1)]; [box((x, -3.345, 1.42), (.10, .04, .70), 'dark', .01, (-.10, 0, 0)) for x in (-.62, 0, .62)]
    pipe(bend([(-.62, 2.55, .52), (-.62, 1.2, .40), (-.62, .25, .62), (-.62, .05, 1.35), (-.62, -.25, 2.30)], .28), .15, 'dark', 18); pipe(bend([(.62, 2.55, .52), (.62, 1.2, .40), (.62, .25, .62), (.62, .05, 1.35), (.62, -.25, 2.30)], .28), .15, 'dark', 18); box((0, .55, .80), (2.0, .85, .12), 'dark', .03); [box((s * 1.12, .55, .60), (.06, .80, .42), 'steel', .015) for s in (-1, 1)]; motor((0, .02, 2.62), (0, 0, pi / 2), 1.5); box((0, .05, 2.45), (.9, .5, .10), 'dark', .02)
    part('beacon', (.72, 1.35, 2.50)); cyl((.72, 1.35, 2.56), .085, .13, 'glow', n=18, bevel=.03)
    part('fill', (0, -1.55, .98)); box((0, -1.55, 1.62), (2.20, 3.30, 1.28), 'sand', .02); bm = bmesh.new(); bmesh.ops.create_grid(bm, x_segments=12, y_segments=18, size=1)
    for v in bm.verts: x, y = v.co.x, v.co.y; v.co = Vector((x * 1.12, y * 1.62 - 1.55, 2.24 + .16 * (1 - x * x) * (1 - y ** 4) + .02 * sin(x * 9 + y * 4)))
    add(bm, 'sand', 0, True)
    part('front', (0, 2.9, .85)); [tube((s * .55, 2.95, .85), (s * 1.10, 3.62, .62), .06, 'steel', 14) for s in (-1, 1)]; tube((-1.15, 3.62, .62), (1.15, 3.62, .62), .055, 'steel', 14); [cyl((s * 1.16, 3.62, .55), .17, .34, 'paint', n=24, bevel=.03) for s in (-1, 1)]; [pipe([(s * 1.16 + 1.10 * cos(a), 3.62 + 1.10 * sin(a), .30) for a in [pi * k / 14 for k in range(15)]], .025, 'dark') for s in (-1, 1)]; [box((s * .62, 2.62, .46), (.62, .24, .34), 'dark', .05) for s in (-1, 1)]
    for s, n in ((-1, 'brushL'), (1, 'brushR')):
        c = Vector((s * 1.16, 3.62, 0)); part(n, (c.x, c.y, .2)); lathe([(0, .36), (.40, .34), (.56, .28), (.56, .22), (0, .22)], 'dark', tuple(c), n=32); lathe([(0, .375), (.10, .375), (.10, .34)], 'steel', tuple(c), n=16)
        for ring, (r0, r1, num) in enumerate(((.50, 1.06, 60), (.44, .92, 48))):
            for k in range(num): a = k * 2 * pi / num + ring * .05; b = a + .16; tube((c.x + r0 * cos(a), c.y + r0 * sin(a), .24), (c.x + r1 * cos(b), c.y + r1 * sin(b), .015), .017, 'wrap' if (k // 4) % 2 else 'rug2', 5)
    part('roller', (0, .55, .36)); cyl((0, .55, .36), .15, 2.15, 'dark', (0, pi / 2, 0), n=20)
    for k in range(9):
        for j in range(26): x = -1.02 + j * .0816; a = k * 2 * pi / 9 + j * .11; box((x, .55 + .25 * cos(a), .36 + .25 * sin(a)), (.06, .22, .035), 'rug2' if j % 6 < 3 else 'wrap', 0, (a, 0, 0))
    [tyre6(n, (x, y, .56)) for n, x, y in SIX]

@model
def gametable():
    """A low round table with a backgammon board, a tea pot and two glasses. Unity looks at the board from the back of the tent."""
    part('body'); lathe([(0, .50), (.50, .50), (.53, .515), (.53, .545), (.50, .56), (0, .56)], 'wood', n=56); lathe([(.44, .5605), (.475, .5605), (.475, .5635), (.44, .5635)], 'copper', n=56); [tube((.34 * cos(a), .34 * sin(a), .50), (.42 * cos(a), .42 * sin(a), .06), .024, 'wood') for a in [k * pi / 3 for k in range(6)]]; pipe([(.375 * cos(a), .375 * sin(a), .26) for a in [k * pi / 12 for k in range(25)]], .014, 'wood')
    box((0, 0, .572), (.62, .50, .022), 'wood', .004); [box((0, s * .243, .592), (.62, .016, .036), 'wood', .004) for s in (-1, 1)]; [box((s * .303, 0, .592), (.016, .50, .036), 'wood', .004) for s in (-1, 1)]; box((0, 0, .590), (.022, .47, .030), 'wood', .003); [box((s * .152, 0, .5838), (.274, .466, .003), 'canvas', 0) for s in (-1, 1)]
    for i in range(24):
        col = 11 - i if i < 12 else i - 12; x = (col - 5.5) * .044 + (.014 if col > 5 else -.014); t = -1 if i < 12 else 1; y0 = t * .232; hull([(x - .019, y0, .5855), (x + .019, y0, .5855), (x, y0 - t * .19, .5855), (x - .019, y0, .5868), (x + .019, y0, .5868), (x, y0 - t * .19, .5868)], [(0, 1, 2), (3, 4, 5), (0, 1, 4, 3), (1, 2, 5, 4), (2, 0, 3, 5)], 'rust' if i % 2 else 'red', 0)
    lathe([(0, 0), (.045, .003), (.062, .035), (.058, .07), (.030, .095), (.032, .10), (0, .115)], 'copper', (-.39, .16, .56), n=28); pipe([(-.335, .165, .60), (-.30, .17, .625), (-.285, .172, .655)], .008, 'copper'); pipe([(-.445, .155, .645), (-.485, .15, .635), (-.49, .15, .60), (-.45, .155, .585)], .006, 'copper'); [lathe([(0, .002), (.018, .004), (.022, .05), (.020, .05), (.016, .008), (0, .007)], 'glassitem', p, n=20) for p in ((-.40, -.08, .56), (.40, .12, .56))]
    part('man', (0, 0, 0)); lathe([(0, .010), (.010, .010), (.012, .0085), (.0155, .0105), (.0172, .008), (.0172, .002), (.0155, 0), (0, 0)], 'white', n=24)
    for n in ('die1', 'die2'):
        part(n, (0, 0, 0)); h = .0125; box((0, 0, 0), (2 * h, 2 * h, 2 * h), 'white', .003)
        # unity: up = 1, front (z) = 2, right (x) = 3; blender z up, y front, x right
        for v, ax, sg in ((1, 'z', 1), (6, 'z', -1), (2, 'y', 1), (5, 'y', -1), (3, 'x', 1), (4, 'x', -1)):
            P = {1: [(0, 0)], 2: [(-1, -1), (1, 1)], 3: [(-1, -1), (0, 0), (1, 1)], 4: [(-1, -1), (1, 1), (-1, 1), (1, -1)], 5: [(-1, -1), (1, 1), (-1, 1), (1, -1), (0, 0)], 6: [(-1, -1), (1, 1), (-1, 1), (1, -1), (-1, 0), (1, 0)]}[v]
            for a, b in P: a, b = a * .0062, b * .0062; c = (a, b, sg * h) if ax == 'z' else (a, sg * h, b) if ax == 'y' else (sg * h, a, b); cyl(c, .0021, .0008, 'dark', {'z': (0, 0, 0), 'y': (pi / 2, 0, 0), 'x': (0, pi / 2, 0)}[ax], n=10, bevel=0)
@model
def nest():
    """A bowl of straw and cloth on a warm stone, big enough for the egg of a worm."""
    random.seed(8); part('body'); lathe([(0, .02), (.34, .02), (.40, .06), (.42, .12), (.38, .15), (.30, .10), (0, .07)], 'copper', n=40); [tube((.36 * cos(a), .36 * sin(a), .05), (.40 * cos(a), .40 * sin(a), 0), .03, 'dark') for a in (0, pi / 2, pi, 3 * pi / 2)]
    for k in range(150): a = random.random() * 2 * pi; r = .24 + random.random() * .14; z = .11 + random.random() * .09; d = a + pi / 2 + random.uniform(-.5, .5); l = random.uniform(.10, .20); tube((r * cos(a) - l * cos(d) / 2, r * sin(a) - l * sin(d) / 2, z + random.uniform(-.02, .02)), (r * cos(a) + l * cos(d) / 2, r * sin(a) + l * sin(d) / 2, z + random.uniform(-.02, .03)), .006, 'rug2' if k % 3 else 'canvas', 5)
    [lathe([(0, .045), (.06, .042), (.09, .02), (.09, 0)], 'heat' if k % 2 else 'glow', (.12 * cos(k * 2.1), .12 * sin(k * 2.1), .06), n=12) for k in range(3)]
    part('egg', (0, 0, .12)); lathe([(.19 * sin(t) * (1 - .12 * cos(t)), .28 - .24 * cos(t) - .03) for t in [k * pi / 18 for k in range(19)]], 'egg', (0, 0, .06), n=36); random.seed(3)
@model
def funnel():
    """Underground funnel, 4 x 4 m: a derrick with a drill string that goes down into the sand, a round bin that the sand comes up into, three chutes."""
    part('body'); box((0, 0, .14), (3.86, 3.86, .28), 'concrete', .05); [box((x, y, .30), (.62, .62, .08), 'steel', .015) for x in (-1.45, 1.45) for y in (-1.45, 1.45)]; bolts([(x + dx, y + dy, .345) for x in (-1.45, 1.45) for y in (-1.45, 1.45) for dx in (-.22, .22) for dy in (-.22, .22)])
    lathe([(.95, .28), (1.22, .34), (1.26, .42), (1.26, 1.22), (1.18, 1.30), (.62, 1.62), (.50, 1.66), (.50, 1.78), (.40, 1.78), (.40, 1.60)], 'paint', n=48); [lathe([(1.26, z - .045), (1.315, z - .035), (1.315, z + .035), (1.26, z + .045)], 'dark', n=48) for z in (.52, 1.14)]; [box((1.285 * cos(a), 1.285 * sin(a), .83), (.06, .09, .60), 'dark', .01, (0, 0, a)) for a in [k * pi / 6 + pi / 12 for k in range(12)]]
    # the derrick
    T = 3.02; [tube((sx * 1.45, sy * 1.45, .30), (sx * .46, sy * .46, T), .062, 'paint', 12) for sx in (-1, 1) for sy in (-1, 1)]
    for z in (1.02, 1.72, 2.40): k = 1.45 - (z - .30) / (T - .30) * .99; [tube((sx * k, -k, z), (sx * k, k, z), .030, 'steel', 8) for sx in (-1, 1)]; [tube((-k, sy * k, z), (k, sy * k, z), .030, 'steel', 8) for sy in (-1, 1)]
    def K(z): return 1.45 - (z - .30) / (T - .30) * .99
    for a, b in ((1.72, 2.40), (2.40, 3.0)): [tube((sx * K(a), -K(a), a), (sx * K(b), K(b), b), .020, 'steel', 6) for sx in (-1, 1)]; [tube((-K(a), sy * K(a), a), (K(b), sy * K(b), b), .020, 'steel', 6) for sy in (-1, 1)]
    box((0, 0, T + .06), (1.12, 1.12, .12), 'dark', .02); [box((x, 0, T + .22), (.12, .50, .24), 'paint', .02) for x in (-.30, .30)]; cyl((0, 0, T + .28), .17, .44, 'steel', (0, pi / 2, 0), n=28); lamp((.45, .45, T + .12), 'glow', .05); lamp((-.45, -.45, T + .12), 'glow', .05)
    motor((-1.0, -1.62, .56), (0, 0, 0), 1.5); motor((1.0, -1.62, .56), (0, 0, 0), 1.5); panel((-1.62, .95, .80), rot=(0, 0, -pi / 2)); pipe(bend([(.80, -1.05, 1.05), (.80, -1.52, 1.05), (.80, -1.52, .40)], .16), .085, 'copper', 14); pipe(bend([(-.80, -1.05, 1.05), (-.80, -1.52, 1.05), (-.80, -1.52, .40)], .16), .085, 'copper', 14); ladder(-.0, -1.40, .28, 1.30, .36)
    part('drill', (0, 0, 1.7)); cyl((0, 0, 2.30), .135, 1.55, 'steel', n=28); [lathe([(.135, z), (.185, z + .02), (.185, z + .11), (.135, z + .13)], 'dark', n=28) for z in (1.80, 2.25, 2.70)]; [box((.165 * cos(a), .165 * sin(a), 2.0), (.05, .05, .16), 'glow', .008) for a in (0, pi)]
    for k in range(26): a = k * .55; z = 1.72 + k * .046; box((.20 * cos(a), .20 * sin(a), z), (.17, .125, .022), 'steel', .004, (.32 * sin(a), -.32 * cos(a), a))
    part('fill', (0, 0, 1.60)); lathe([(.40, 0), (.30, .05), (.12, .11), (0, .13)], 'sand', (0, 0, 1.60), n=28)
    part('out', (0, 0, 0)); chute(2.0)
    for a, r in (('outR', -pi / 2), ('outL', pi / 2)):
        part(a, (0, 0, 0)); chute(2.0); turn(parts[-1], r)
def turn(p, a):
    """Turns what has just been put into a part round the middle of the machine."""
    R_ = Matrix.Rotation(a, 4, 'Z')
    for o, _ in p['objs']: o.data.transform(R_) if hasattr(o, 'data') and o.data else None
@model
def funnelhead():
    """The mouth at the bottom of the dune: an iron ring with teeth, and the screw that turns in it."""
    part('body'); lathe([(1.55, -.40), (1.72, -.06), (1.98, .10), (2.06, .10), (2.06, .02), (1.80, -.12), (1.66, -.40)], 'steel', n=56); lathe([(1.98, .10), (2.02, .15), (2.10, .15), (2.12, .08), (2.06, .04)], 'paint', n=56)
    [box((1.90 * cos(a), 1.90 * sin(a), .10), (.26, .10, .12), 'dark', .02, (0, .35, a)) for a in [k * pi / 8 for k in range(16)]]; lathe([(1.60, -.40), (0, -.40)], 'hole', n=40)
    part('drill', (0, 0, 0)); lathe([(0, .52), (.10, .42), (.22, .10), (.30, -.38)], 'steel', n=28)
    for w in range(3):
        for k in range(12): a = w * 2 * pi / 3 + k * .15; r = .28 + k * .108; z = .10 - k * .030; box((r * cos(a), r * sin(a), z), (.17, .34 - k * .010, .035), 'steel' if k < 10 else 'dark', .006, (.45, 0, a))
def ear(s, k, f, t, mat, n=18):
    """One big ear: a leaf, hollow in front. `k` = how wide, `f` = how far in front, `t` = how thick."""
    B = Vector((s * .040, .234, .484)); U = Vector((s * .066, -.010, .182)); W = Vector((.95, 0, -s * .30)); P = []
    for i in range(n):
        q = i / n * 2; up = q if q <= 1 else 2 - q; w = (sin(pi * min(1, up ** .72 * .97 + .03)) * .040 + .017 * (1 - up) ** 2) * k; h = (up - .06) * (.93 if k < 1 else 1) + .06 * (1 if k == 1 else 1.4)
        x = w if q <= 1 else -w; P.append(B + U * h + W * x + Vector((0, f + abs(x) * .30, 0)))
    hull([tuple(p - Vector((0, t, 0))) for p in P] + [tuple(p) for p in P], [tuple(range(n)), tuple(range(2 * n - 1, n - 1, -1))] + [(i, (i + 1) % n, n + (i + 1) % n, n + i) for i in range(n)], mat, .002, True)
@model
def fox():
    """A desert fox with ears far too big for it, 36 cm at the shoulder. Faces +y."""
    part('body', (0, 0, .30)); fur([((0, -.19, .305), (0, .02, .300), .078, .088), ((0, .02, .300), (0, .16, .315), .088, .080), ((0, .16, .315), (0, .215, .350), .072, .056)], 'fox', .009, .0018, .03, .6); fur([((0, -.10, .245), (0, .12, .240), .050, .062), ((0, .13, .255), (0, .215, .300), .058, .046)], 'foxw', .009, .0018, .03, .6)
    part('head', (0, .215, .385)); fur([((0, .205, .345), (0, .235, .430), .048, .052), ((0, .232, .452), (0, .258, .455), .066, .060), ((-.028, .272, .436), (.028, .272, .436), .036, .036), ((0, .285, .440), (0, .350, .425), .036, .021)], 'fox', .0062, .002, .03, .6); fur([((-.034, .278, .420), (-.010, .315, .413), .026, .017), ((.034, .278, .420), (.010, .315, .413), .026, .017), ((0, .300, .413), (0, .352, .414), .020, .012), ((0, .222, .350), (0, .240, .392), .042, .036)], 'foxw', .0055, .002, .03, .6)
    flesh([((0, .3715, .431), (0, .3725, .429), .0095, .0090)], 'dark', .0025); [lathe([(0, -.0115), (.0082, -.0082), (.0115, 0), (.0082, .0082), (0, .0115)], 'dark', (s * .0330, .3010, .4530), n=16) for s in (-1, 1)]; [lathe([(0, 0), (.0026, .0008), (0, .0022)], 'white', (s * .0370, .3105, .4575), (-pi / 2, 0, 0), 8) for s in (-1, 1)]
    for s, a in ((-1, 'L'), (1, 'R')):
        part('ear' + a, (s * .038, .235, .495)); ear(s, 1, 0, .012, 'fox'); ear(s, .76, .0075, .004, 'foxw')
    part('tail', (0, -.245, .325)); fur([((0, -.235, .320), (0, -.330, .300), .030, .044), ((0, -.330, .300), (0, -.450, .270), .046, .056), ((0, -.450, .270), (0, -.500, .264), .056, .048)], 'fox', .009, .004, .02, .55); fur([((0, -.500, .264), (0, -.590, .268), .050, .018)], 'dark', .008, .004, .02, .55)
    for s, a in ((-1, 'L'), (1, 'R')):
        for y, b in ((.135, 'F'), (-.185, 'B')):
            back = b == 'B'; part('leg' + b + a, (s * .048, y, .275)); fur([((s * .048, y, .280), (s * .052, y + (.020 if back else 0), .195), .054 if back else .035, .030 if back else .022), ((s * .052, y + (.020 if back else 0), .195), (s * .052, y - (.018 if back else 0), .140), .028 if back else .021, .016)], 'fox', .0070, .003, .03, .55)
            q = y - (.018 if back else 0); part('shin' + b + a, (s * .052, q, .135)); fur([((s * .052, q, .145), (s * .052, y, .035), .016, .0125)], 'fox', .0055, .002, .03, .6); fur([((s * .052, y, .026), (s * .052, y + .028, .019), .0165, .0165)], 'foxw', .0055, .002, .03, .6)
@model
def scorpion():
    """80 cm of bad temper. Faces +y."""
    part('body', (0, 0, .16)); C = 'chitin'
    for k in range(8): y = .19 - k * .066; r = .158 - abs(k - 2.6) * .017; hull([(x * r, y + dy, .165 + z * .062 + .004 * k) for dy in (-.044, .040) for x, z in ((-1, -.2), (-.86, .45), (-.42, .92), (.42, .92), (.86, .45), (1, -.2), (.7, -.7), (-.7, -.7))], [tuple(range(8)), tuple(range(8, 16))] + [(i, (i + 1) % 8, 8 + (i + 1) % 8, 8 + i) for i in range(8)], C, .012, True)
    flesh([((-.055, .245, .170), (.055, .245, .170), .062, .062), ((0, .20, .180), (0, .32, .160), .078, .048)], C, .012); [lathe([(0, -.015), (.015, 0), (0, .015)], 'glow', (s * .030, .318, .204), n=10) for s in (-1, 1)]; [lathe([(0, -.007), (.007, 0), (0, .007)], 'glow', (s * (.060 + .012 * k), .300 - .016 * k, .196), n=8) for s in (-1, 1) for k in range(2)]; [flesh([((s * .030, .335, .150), (s * .024, .390, .125), .024, .010)], C, .005) for s in (-1, 1)]
    q = [(0, -.31, .19), (0, -.425, .245), (0, -.515, .345), (0, -.555, .475), (0, -.520, .600), (0, -.425, .680)]
    part('tail', (0, -.28, .19)); [(flesh([(tuple(Vector(q[i]).lerp(Vector(q[i + 1]), .12)), tuple(Vector(q[i]).lerp(Vector(q[i + 1]), .80)), .060 - .003 * i, .070 - .004 * i)], C, .012), [tube(Vector(q[i]).lerp(Vector(q[i + 1]), .1) + Vector((s * .040, 0, .030)), Vector(q[i]).lerp(Vector(q[i + 1]), .85) + Vector((s * .046, 0, .036)), .010, 'dark', 6) for s in (-1, 1)]) for i in range(5)]; flesh([((0, -.400, .695), (0, -.335, .690), .062, .050)], C, .011); pipe(bend([(0, -.32, .705), (0, -.235, .690), (0, -.190, .575)], .07), .016, 'dark', 8); hull([(-.016, -.196, .60), (.016, -.196, .60), (0, -.176, .60), (0, -.182, .520)], [(0, 1, 2), (0, 1, 3), (1, 2, 3), (2, 0, 3)], 'dark', .002)
    for s, a in ((-1, 'L'), (1, 'R')):
        part('claw' + a, (s * .09, .22, .17)); flesh([((s * .09, .22, .17), (s * .21, .27, .205), .036, .036), ((s * .21, .27, .205), (s * .255, .42, .180), .042, .046)], C, .012); flesh([((s * .262, .455, .175), (s * .272, .545, .172), .066, .078), ((s * .310, .570, .172), (s * .322, .690, .165), .040, .026), ((s * .322, .690, .165), (s * .285, .770, .160), .026, .010), ((s * .235, .580, .172), (s * .222, .680, .165), .030, .020), ((s * .222, .680, .165), (s * .250, .755, .160), .020, .008)], C, .012); [lathe([(0, -.008), (.010, 0), (0, .008)], 'dark', (s * (.292 - .002 * k), .600 + .035 * k, .168), n=8) for k in range(4)]
        for g, ys in (('0', (.14, -.02)), ('1', (.05, -.13))):
            part('leg' + g + a, (s * .10, .0, .17)); [(flesh([((s * .11, y, .165), (s * .20, y + (y - .02) * .25, .235), .030, .027)], C, .011), flesh([((s * .20, y + (y - .02) * .25, .240), (s * .325, y + (y - .02) * .75, .215), .026, .020)], C, .011), flesh([((s * .325, y + (y - .02) * .75, .212), (s * .42, y + (y - .02) * 1.15, .060), .019, .013), ((s * .42, y + (y - .02) * 1.15, .060), (s * .455, y + (y - .02) * 1.3, .010), .013, .006)], C, .009)) for y in ys]
@model
def plane():
    """An old mail plane that came down hard: nose in the sand, one wing broken off, the tail in the air. Origin at the ground, nose to +y."""
    part('body'); R = Matrix.Rotation(-.16, 4, 'X'); T = lambda x, y, z: tuple(Matrix.Translation((0, 0, .75)) @ R @ Vector((x, y, z))); ro = (-pi / 2 - .16, 0, 0)
    lathe([(0, 3.35), (.42, 3.3), (.66, 3.05), (.74, 2.5), (.80, 1.4), (.80, -.3), (.62, -2.0), (.36, -3.9), (.20, -4.6), (0, -4.65)], 'white', T(0, 0, .0), ro, 40); lathe([(.745, 2.55), (.765, 2.5), (.80, 1.95), (.78, 1.93)], 'red', T(0, 0, 0), ro, 40); lathe([(.70, 2.9), (.80, 2.86), (.80, 2.4), (.72, 2.38)], 'dark', T(0, 0, 0), ro, 40); [cyl(T(.60 * cos(a), 2.95, .60 * sin(a)), .13, .5, 'steel', ro, n=16) for a in [k * 2 * pi / 7 for k in range(7)]]
    box(T(0, .55, .86), (.95, 1.35, .42), 'glass', .12, (-.16, 0, 0)); [box(T(x, .55, .88), (.05, 1.4, .46), 'white', .01, (-.16, 0, 0)) for x in (-.48, 0, .48)]; [box(T(s * .80, y, .12), (.03, .34, .34), 'glass', .05, (-.16, 0, 0)) for s in (-1, 1) for y in (-.5, -1.1)]
    prism([(0, -.75), (4.4, -.45), (4.6, .25), (4.3, .55), (0, .85)], .20, 'white', T(.55, .75, -.34), (-.16, -.20, .06), .06); prism([(3.4, -.55), (3.9, -.50), (3.9, .56), (3.4, .60)], .215, 'red', T(.55, .75, -.345), (-.16, -.20, .06), .02)
    prism([(0, -.7), (3.2, -.5), (3.5, .1), (3.0, .5), (2.1, .42), (.2, .8)], .20, 'white', (-2.2, -1.6, .10), (.10, .16, 2.55), .06); [tube((-2.3, -1.4 + k * .3, .2), (-1.8 - .1 * k, -1.0 + k * .3, .45), .03, 'steel') for k in range(3)]; [tube(T(-.7, .4 + k * .35, -.25), T(-1.25 - .12 * k, .45 + k * .3, -.35), .03, 'steel') for k in range(4)]
    prism([(0, 0), (1.5, -.25), (1.5, .35), (0, .75)], .09, 'white', T(.05, -4.35, .12), (-.16, 0, 0), .03); prism([(0, 0), (-1.5, -.25), (-1.5, .35), (0, .75)], .09, 'white', T(-.05, -4.35, .12), (-.16, 0, 0), .03); prism([(-4.5, .1), (-3.4, .25), (-3.95, 1.45), (-4.55, 1.55)], .09, 'red', T(-.045, 0, 0), (pi / 2 - .16, 0, pi / 2), .03)
    lathe([(0, 3.72), (.14, 3.6), (.2, 3.35), (0, 3.3)], 'dark', T(0, 0, 0), ro, 24); [box(T(.62 * cos(a), 3.52, .62 * sin(a)), (1.15, .05, .16), 'dark', .02, (-.16, -a, 0)) for a in (.5, .5 + pi)]; pipe(bend([T(-.4, 1.5, -.7), T(-.7, 1.6, -1.1), T(-.9, 1.9, -1.0)], .1), .05, 'steel'); cyl(T(-.95, 2.0, -.85), .30, .16, 'rubber', (0, pi / 2 + .5, .3), n=24)
@model
def probe():
    """A satellite that fell from the sky."""
    part('body'); hull([(sx * .42, sy * .42, z) for z in (.10, 1.05) for sx, sy in ((-1, -1), (1, -1), (1, 1), (-1, 1))], [(0, 1, 2, 3), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)], 'gold', .06); [box((sx * .43, sy * .43, .57), (.05, .05, 1.0), 'steel', .01) for sx in (-1, 1) for sy in (-1, 1)]; box((0, -.44, .6), (.5, .03, .4), 'dark', .02); lathe([(0, 0), (.20, .03), (.42, .14), (.56, .30), (.54, .31), (.40, .17), (0, .05)], 'white', (0, 0, 1.12), (.3, .2, 0), 36); tube((0, 0, 1.1), (.10, -.14, 1.62), .015, 'steel')
    [box((.44 + .62 * (k + .5), 0, .62 - .16 * k), (.60, .92, .035), 'solar', .006, (0, .27, 0)) for k in (0, 1)]; [box((.44 + .62 * (k + .5), y, .62 - .16 * k), (.62, .03, .05), 'steel', .004, (0, .27, 0)) for k in (0, 1) for y in (-.46, 0, .46)]; box((-.80, .15, .30), (.7, .85, .035), 'solar', .006, (0, .75, .2)); cyl((0, 0, .06), .16, .10, 'dark', n=24)
    part('light', (0, -.47, .68)); lamp((0, -.46, .62), 'heat', .05)
@model
def hawk():
    part('body'); flesh([((0, -.20, 0), (0, .12, .01), .045, .075), ((0, .14, .02), (0, .24, .045), .055, .042), ((0, -.20, 0), (0, -.30, 0), .045, .03)], 'pants', .008); hull([(-.012, .275, .05), (.012, .275, .05), (0, .275, .065), (0, .325, .025)], [(0, 1, 2), (0, 1, 3), (1, 2, 3), (2, 0, 3)], 'gold', .002); prism([(-.05, 0), (.05, 0), (.13, -.27), (0, -.31), (-.13, -.27)], .012, 'pants', (0, -.26, 0), (0, 0, 0), .003)
    for s, a in ((-1, 'L'), (1, 'R')): part('wing' + a, (s * .05, .05, .03)); prism([(0, .10), (s * .34, .17), (s * .74, .06), (s * .82, -.05), (s * .70, -.05), (s * .74, -.12), (s * .60, -.09), (s * .60, -.17), (s * .46, -.12), (s * .20, -.16), (0, -.14)], .014, 'pants', (s * .04, .03, .03), (0, 0, 0), .003); prism([(0, .09), (s * .33, .155), (s * .55, .10), (s * .40, .05), (0, .02)], .02, 'camel', (s * .04, .03, .026), (0, 0, 0), .003)
@model
def radio():
    part('body'); box((0, 0, .36), (.72, .42, .72), 'wood', .02); [box((x, y, .36), (.05, .05, .74), 'dark', .008) for x in (-.34, .34) for y in (-.19, .19)]; box((0, .02, .92), (.58, .32, .38), 'green', .03); box((-.12, .185, .95), (.24, .012, .2), 'screen', .004); [cyl((.10 + .1 * (k % 2), .19, .86 + .1 * (k // 2)), .028, .03, 'dark', (pi / 2, 0, 0), n=16) for k in range(4)]; cyl((.24, 0, 1.45), .008, .75, 'steel', n=6, bevel=0); pipe(bend([(-.30, .15, .82), (-.42, .22, .76), (-.38, .26, .72)], .03), .012, 'rubber', 8); box((-.36, .24, .755), (.10, .10, .05), 'dark', .015)
    part('light', (.22, .19, 1.05)); lamp((.22, .185, 1.05), 'heat', .018)
@model
def lantern(): part('body'); lathe([(.075, 0), (.08, .02), (.06, .035)], 'dark', n=20); lathe([(.05, .035), (.058, .09), (.045, .15)], 'lamp', n=20); lathe([(.05, .15), (.072, .16), (.03, .21), (0, .215)], 'dark', n=20); pipe([(-.05, 0, .16), (-.055, 0, .24), (0, 0, .29), (.055, 0, .24), (.05, 0, .16)], .006, 'steel', 8)
@model
def sack(): part('body', (0, -.24, 1.2)); drape([((-.08, -.30, 1.12), (.08, -.30, 1.12), .17, .17), ((0, -.30, 1.10), (0, -.26, 1.38), .19, .12), ((0, -.24, 1.42), (.03, -.20, 1.50), .05, .07)], 'canvas', .014, .014, .10); wrap((0, -.245, 1.435), .062, .062, .2, .012, 'leather', 0, 20, 0)
# ---------------- 0.10: airship, lost ship, what lies in it
@model
def airship():
    """Hangs from its envelope. z 0 is the keel of the basket; the pilot stands at (0, 1.9, .55). The ladder and the hose are drawn by the game."""
    part('body'); c = 7.2; L = 11.5; R = 3.5
    pr = [(R * max(0, (1 - abs(t) ** 2.4)) ** .62 * (1 if t < 0 else 1), t * L) for t in [-1 + k / 14 for k in range(29)]]; n = 40; mats = ('canvas', 'canvas', 'stripe', 'canvas')
    for g in range(16):  # sixteen gores, a little fuller between the seams
        bm = bmesh.new(); rows = []
        for r, y in pr:
            rows.append([bm.verts.new(((r + .055 * sin(pi * k / 4) * min(1, r)) * cos(2 * pi * (g + k / 4) / 16), y, c + (r + .055 * sin(pi * k / 4) * min(1, r)) * sin(2 * pi * (g + k / 4) / 16))) for k in range(5)] if r > .02 else [bm.verts.new((0, y, c))])
        for A, B in zip(rows, rows[1:]):
            for k in range(4):
                vs = list(dict.fromkeys([A[min(k, len(A) - 1)], A[min(k + 1, len(A) - 1)], B[min(k + 1, len(B) - 1)], B[min(k, len(B) - 1)]]))
                if len(vs) > 2: bm.faces.new(vs)
        add(bm, 'stripe' if g % 4 == 1 else 'canvas', 0, True)
    for t in (-.72, -.35, 0, .35, .72): r = R * (1 - abs(t) ** 2.4) ** .62; pipe([((r + .06) * cos(a), t * L, c + (r + .06) * sin(a)) for a in [2 * pi * k / 40 for k in range(41)]], .035, 'leather', 8)
    lathe([(0, .25), (.35, .2), (.75, -.35), (.8, -.6)], 'copper', (0, L - .25, c), (-pi / 2, 0, 0), 28); lathe([(0, .3), (.25, .2), (.5, -.3)], 'copper', (0, -L + .25, c), (pi / 2, 0, 0), 24)
    for a in (pi / 2, pi * 7 / 6, -pi / 6):  # fins
        u = Vector((cos(a), 0, sin(a))); s = Vector((-sin(a), 0, cos(a))) * .06; q = [(1.35, -L + 1.2), (3.6, -L - .9), (3.75, -L + 1.1), (2.55, -L + 4.2)]; V = [u * r + Vector((0, y, c)) + k * s for k in (-1, 1) for r, y in q]; hull(V, [(0, 1, 2, 3), (4, 7, 6, 5), (0, 4, 5, 1), (1, 5, 6, 2), (2, 6, 7, 3), (3, 7, 4, 0)], 'stripe', .02); pipe([V[1] + s * -1, V[2] + s * -1, V[3] + s * -1], .05, 'wood', 8)
    # the basket: a boat of planks round a steel bin
    def half(y): t = abs(y) / 4.1; return 1.35 * (1 - t ** 3.2) + .12
    ys = [-4.0 + k * .5 for k in range(17)]
    for z, k in ((.28, .80), (.52, .90), (.76, .96), (1.0, 1.0), (1.24, 1.0)):
        for s in (-1, 1): bm = bmesh.new(); A = [bm.verts.new((s * (half(y) * k + o), y, z + dz)) for o, dz in ((0, -.115), (.05, -.115), (.05, .115), (0, .115)) for y in ys]; m = len(ys); [bm.faces.new((A[a * m + i], A[a * m + i + 1], A[(a + 1) % 4 * m + i + 1], A[(a + 1) % 4 * m + i])) for a in range(4) for i in range(m - 1)]; add(bm, 'wood', 0)
    prism([(half(y) * .80, y) for y in ys] + [(-half(y) * .80, y) for y in reversed(ys)], .1, 'wood', (0, 0, .42)); [pipe([(s * (half(y) + .03), y, 1.40) for y in ys], .06, 'leather', 10) for s in (-1, 1)]; [box((0, y, 1.0), (.5, .10, 1.0), 'wood', .02) for y in (-4.05, 4.05)]
    H = lambda y, s, z=0, o=0: (s * (half(y) + o), y, z)
    frustum((0, -1.2, -.55), (.7, .7), (1.7, 2.9), 1.0, 'steel', .02); box((0, -1.2, .95), (1.9, 3.1, 1.0), 'steel', .05); [box((s * .96, -1.2 + k * .75, .95), (.06, .10, 1.04), 'dark', .01) for s in (-1, 1) for k in (-2, -1, 0, 1, 2)]; [lathe([(.28, -.73), (.34, -.71), (.34, -.55), (.28, -.51)], 'dark', (0, -1.2, 0), n=28)]; bolts([(.355 * cos(a), -1.2 + .355 * sin(a), -.62) for a in [k * pi / 6 for k in range(12)]], .02, 'steel', (0, 0, 0)); box((0, -1.2, 1.48), (2.0, 3.2, .06), 'dark', .02)
    for s in (-1, 1): box((s * .48, -1.2, 1.53), (.86, 2.7, .05), 'paint', .015); [bolts([(s * .48 + e * .36, -1.2 + k * .42, 1.56) for k in range(-3, 4) for e in (-1, 1)], .018, 'steel')]; [cyl((s * .05, -1.2 + q, 1.55), .035, .16, 'steel', (pi / 2, 0, 0), n=14) for q in (-.8, 0, .8)]; box((s * .80, -1.2, 1.59), (.05, .30, .04), 'steel', .012)
    # deck planks, ribs, a rope along the side, sand bags that hang outside
    for k in range(11): x = -.95 + k * .19; e = 4.1 * max(.01, 1 - ((abs(x) + .10) / .85 - .12) / 1.35) ** .3125 - .12; box((x, (e + .5) / 2, .485), (.178, e - .5, .03), 'wood', .006)
    [pipe([(s * (half(y) * k + .065), y, z) for k, z in ((.78, .20), (.90, .52), (.96, .76), (1.0, 1.0), (1.0, 1.38))], .028, 'dark', 8) for s in (-1, 1) for y in (-3.5, -2.5, -1.5, -.5, .5, 1.7, 2.7, 3.4)]; [pipe([H(y0 + (y1 - y0) * k / 8, s, 1.20 - .22 * sin(pi * k / 8), .11) for k in range(9)], .018, 'canvas', 6) for s in (-1, 1) for y0, y1 in ((-3.5, -2.0), (-2.0, -.5), (1.7, 3.0))]
    for s in (-1, 1):
        for n, y in enumerate((-3.5, -3.1, -.9, -.45, 2.0, 2.45, 2.9)):
            q = H(y, s, 1.02, .15); lathe([(0, -.26), (.10, -.235), (.135, -.12), (.125, .04), (.06, .14), (.045, .18), (.075, .22), (.03, .23)], 'cloth', q, (0, 0, n), 16); tube((q[0], y, 1.20), H(y, s, 1.42, .04), .010, 'canvas', 6); lathe([(.052, .150), (.060, .165), (.052, .18)], 'leather', q, n=14)
    # the helm: a post with the wheel in front, a board of brass clocks, two engine levers, a compass on a stand
    box((0, 2.86, .98), (.50, .30, .98), 'wood', .03); box((0, 2.86, .53), (.60, .40, .08), 'dark', .02); prism([(-.70, 0), (.70, 0), (.70, .18), (.60, .29), (-.60, .29), (-.70, .18)], .07, 'wood', (0, 2.73, 1.47), (pi / 2 - .45, 0, 0), .014); RB = Euler((-.45, 0, 0)).to_matrix(); O = Vector((0, 2.73, 1.47)); F = lambda x, z, d=0: tuple(O + RB @ Vector((x, -.072 - d, z)))
    for x, z, r in ((0, .15, .105), (-.25, .14, .082), (.25, .14, .082), (-.45, .13, .066), (.45, .13, .066)):
        lathe([(r, 0), (r + .016, .004), (r + .018, .024), (r + .004, .032), (r, .02)], 'copper', F(x, z), (pi / 2 - .45, 0, 0), 32); cyl(F(x, z, .004), r, .012, 'bone', (pi / 2 - .45, 0, 0), n=32, bevel=0)
        for k in range(10): a = -.7 + k * (pi + 1.4) / 9; box(F(x + r * .82 * cos(a), z + r * .82 * sin(a), .012), (r * .20, .003, r * (.09 if k % 3 == 0 else .04)), 'dark', 0, (-.45, -a, 0))
        a = 1.1 + x * 3; box(F(x + r * .32 * cos(a), z + r * .32 * sin(a), .015), (r * .78, .003, r * .07), 'red', 0, (-.45, -a, 0)); cyl(F(x, z, .016), r * .10, .008, 'dark', (pi / 2 - .45, 0, 0), n=12, bevel=0)
    [cyl(F(x, .255, .004), .015, .02, m, (pi / 2 - .45, 0, 0), n=12, bevel=0) for x, m in ((-.33, 'green2'), (-.12, 'glow'), (.12, 'glow'), (.33, 'red'))]
    box((.60, 2.42, .94), (.16, .34, .86), 'dark', .02); lathe([(.13, -.05), (.155, -.05), (.155, .05), (.13, .05), (.13, -.05)], 'copper', (.60, 2.42, 1.38), (0, pi / 2, 0), 28); box((-.60, 2.50, .92), (.14, .14, .82), 'wood', .02); lathe([(0, -.10), (.08, -.09), (.115, -.02), (.12, .02), (.105, .025), (.105, .012), (0, .012)], 'copper', (-.60, 2.50, 1.44), n=28); cyl((-.60, 2.50, 1.455), .10, .006, 'bone', n=28, bevel=0); hull([(-.612, 2.50, 1.462), (-.588, 2.50, 1.462), (-.60, 2.585, 1.462), (-.60, 2.50, 1.467)], [(0, 1, 2), (0, 3, 1), (1, 3, 2), (2, 3, 0)], 'red', 0); pipe([(-.60 + .125 * cos(a), 2.50, 1.45 + .13 * sin(a)) for a in [pi * k / 10 for k in range(11)]], .008, 'copper', 6)
    # a low windscreen in a brass frame, two lanterns, a seat for the mate, crates, a coil of rope, the anchor on the bow
    pipe(bend([(-.95, 3.02, 1.46), (-.95, 3.10, 1.98), (.95, 3.10, 1.98), (.95, 3.02, 1.46)], .14, 6), .020, 'copper', 10); slab4([(-.93, 3.03, 1.50), (.93, 3.03, 1.50), (.93, 3.095, 1.96), (-.93, 3.095, 1.96)], 'tubeglass', .008, 0); tube((0, 3.03, 1.48), (0, 3.10, 1.98), .010, 'copper', 8)
    for s in (-1, 1): q = Vector((s * 1.20, 3.02, 1.62)); tube((s * 1.12, 3.0, 1.40), (s * 1.12, 3.0, 2.02), .018, 'dark', 8); pipe(bend([(s * 1.12, 3.0, 2.02), (s * 1.20, 3.02, 2.06), (s * 1.20, 3.02, 1.86)], .03, 4), .010, 'dark', 6); lathe([(.075, 0), (.085, .01), (.075, .03), (.06, .035)], 'copper', q, n=18); cyl(q + Vector((0, 0, .11)), .052, .15, 'glow', n=18, bevel=.01); lathe([(.062, .185), (.085, .19), (.05, .235), (.02, .25)], 'copper', q, n=18); [tube(q + Vector((.068 * cos(a), .068 * sin(a), .02)), q + Vector((.068 * cos(a), .068 * sin(a), .19)), .005, 'copper', 5) for a in [k * pi / 2 + .4 for k in range(4)]]
    box((.86, .92, .72), (.42, .60, .42), 'wood', .03); box((.86, .92, .96), (.42, .60, .08), 'leather', .035); box((-.88, 1.55, .70), (.42, .52, .40), 'wood', .02); [box((-.88, 1.55 + e * .19, .70), (.44, .06, .42), 'dark', .008) for e in (-1, 1)]; [pipe([(-.86 + (.17 - .008 * k) * cos(a), .86 + (.17 - .008 * k) * sin(a), .53 + .036 * k) for a in [2 * pi * m / 20 for m in range(21)]], .020, 'canvas', 6) for k in range(5)]
    tube((0, 4.28, 1.30), (0, 4.28, .62), .03, 'dark', 12); pipe([(-.30, 4.28, .86), (-.24, 4.28, .68), (0, 4.28, .58), (.24, 4.28, .68), (.30, 4.28, .86)], .035, 'dark', 10); tube((-.17, 4.28, 1.20), (.17, 4.28, 1.20), .02, 'dark', 8); lathe([(.03, -.012), (.055, 0), (.03, .012)], 'dark', (0, 4.28, 1.34), (pi / 2, 0, 0), 16); box((0, 4.16, 1.46), (.24, .36, .10), 'dark', .02); lathe([(0, -.14), (.11, -.12), (.165, -.02), (.17, .03), (.15, .035), (.15, .015), (0, .015)], 'copper', (0, 4.40, 1.62), (-pi / 2, 0, 0), 28); cyl((0, 4.416, 1.62), .148, .012, 'lamp', (pi / 2, 0, 0), n=28, bevel=0); tube((0, 4.30, 1.48), (0, 4.30, 1.56), .03, 'dark', 10)
    # a net of rope over the hull, more stays
    for g in range(8): a = 2 * pi * g / 8 + pi / 8; pipe([((r + .075) * cos(a), y, c + (r + .075) * sin(a)) for r, y in pr[2:-2]], .016, 'canvas', 5)
    box((0, .4, c - R - .12), (.44, 9.0, .16), 'wood', .03); [box((0, .4 + k * 1.4, c - R - .22), (.60, .10, .06), 'dark', .01) for k in range(-3, 4)]; [tube((s * .16, y, 1.55 if abs(y + 1.2) < 1.5 else .55), (s * .16, y, c - R - .2), .010, 'canvas', 5) for s in (-1, 1) for y in (-2.4, .1)]
    for s in (-1, 1):
        for y, t2 in ((-3.4, -5.6), (-2.3, -3.8), (-1.2, -2.0), (1.0, 1.8), (2.2, 3.6), (3.4, 5.4)): r = R * (1 - abs(t2 / L) ** 2.4) ** .62; a = -.95; tube((s * half(y), y, 1.4), (s * r * cos(a), t2, c + r * sin(a)), .018, 'canvas', 6); cyl((s * half(y), y, 1.52), .03, .12, 'steel', n=10); box((s * r * cos(a), t2, c + r * sin(a)), (.16, .22, .05), 'leather', .012, (0, s * .62, 0))
        # an engine on a truss: cowl with slots, cylinders with ribs, exhausts, an oil tank
        x = s * 2.6; [tube((s * 1.05, y, z), (s * 2.36, -2.62 + (y + 2.6) * .4, z2), .032, 'dark', 10) for y, z, z2 in ((-3.0, 1.40, 1.32), (-2.2, 1.40, 1.32), (-3.0, .74, .96), (-2.2, .74, .96))]; [tube((s * 1.05, a1, z), (s * 2.3, a2, z2), .016, 'steel', 8) for a1, z, a2, z2 in ((-3.0, .74, -2.78, 1.32), (-2.2, 1.40, -2.46, .98))]; lathe([(.05, -.62), (.20, -.58), (.27, -.38), (.29, -.10), (.29, .46), (.25, .56), (.23, .57), (.23, .50), (0, .50)], 'paint', (x, -2.72, 1.15), (-pi / 2, 0, 0), 36); [box((x + .292 * cos(a), -2.98, 1.15 + .292 * sin(a)), (.02, .20, .035), 'dark', .004, (0, -a, 0)) for a in [k * pi / 7 for k in range(14)]]; lathe([(.293, 0), (.302, .01), (.302, .05), (.293, .06)], 'copper', (x, -2.60, 1.15), (-pi / 2, 0, 0), 36); [box((x + .13 * cos(a), -2.19, 1.15 + .13 * sin(a)), (.20, .02, .035), 'dark', .004, (0, -a, 0)) for a in [k * pi / 4 for k in range(8)]]; cyl((x, -2.18, 1.15), .06, .08, 'copper', (pi / 2, 0, 0), n=20)
        for a in (.35, pi / 2, pi - .35): u = Vector((cos(a), 0, sin(a))); o = Vector((x, -2.45, 1.15)); [cyl(o + u * (.33 + k * .032), .085 if k % 2 else .066, .030, 'steel', (0, pi / 2 - a, 0), n=18, bevel=0) for k in range(6)]; cyl(o + u * .54, .05, .06, 'copper', (0, pi / 2 - a, 0), n=14); pipe(bend([tuple(o + u * .42 + Vector((0, -.08, 0))), tuple(o + u * .46 + Vector((0, -.26, 0))), tuple(o + u * .36 + Vector((0, -.72, 0)))], .06, 4), .028, 'rust', 10)
    for s, nm in ((-1, 'propL'), (1, 'propR')):
        part(nm, (s * 2.6, -3.42, 1.15)); lathe([(.12, 0), (.13, .04), (.12, .12), (.05, .26), (0, .28)], 'copper', (s * 2.6, -3.34, 1.15), (pi / 2, 0, 0), 24)
        for k in range(3):
            n = 10; v = []
            for i in range(n + 1): q = i / n; r = .06 + 1.02 * q; ch = (.10 + .16 * sin(pi * min(1, q * .85 + .08))) * (1 if q < .92 else .75); tw = s * (.95 - .60 * q); v += [(px * ch * cos(tw) - py * sin(tw), -3.43 + px * ch * sin(tw) + py * cos(tw), r) for px, py in ((-.5, 0), (-.15, .022), (.25, .016), (.5, 0), (.25, -.010), (-.15, -.012))]
            for lo, hi, mt in ((0, 8, 'wood'), (8, 10, 'copper')): vv = v[lo * 6:(hi + 1) * 6]; h = hi - lo; o = hull(vv, [(i * 6 + j, i * 6 + (j + 1) % 6, i * 6 + 6 + (j + 1) % 6, i * 6 + 6 + j) for i in range(h) for j in range(6)] + ([tuple(range(6))] if lo == 0 else [tuple(h * 6 + j for j in range(6))]), mt, 0, True); o.data.transform(Matrix.Translation((s * 2.6, 0, 1.15)) @ Matrix.Rotation(k * 2 * pi / 3, 4, 'Y'))
    part('helm', (0, 2.44, 1.34)); q = (0, 2.44, 1.34); lathe([(.265, -.022), (.300, -.022), (.306, 0), (.300, .022), (.265, .022), (.259, 0), (.265, -.022)], 'wood', q, (pi / 2, 0, 0), 40); lathe([(.276, -.028), (.290, -.028), (.290, .028), (.276, .028), (.276, -.028)], 'copper', q, (pi / 2, 0, 0), 40); cyl(q, .058, .09, 'copper', (pi / 2, 0, 0), n=24); tube((0, 2.44, 1.34), (0, 2.74, 1.34), .024, 'steel', 12)
    for k in range(8): a = k * pi / 4; e = Vector((cos(a), 0, sin(a))); b = Vector(q); tube(b + e * .05, b + e * .27, .013, 'wood', 10); tube(b + e * .30, b + e * .325, .012, 'wood', 8); tube(b + e * .32, b + e * .42, .019, 'wood', 10)
    for s, nm in ((-1, 'levL'), (1, 'levR')): x = .60 + s * .045; part(nm, (x, 2.42, 1.38)); tube((x, 2.42, 1.38), (x + s * .015, 2.42, 1.70), .012, 'steel', 10); lathe([(0, -.03), (.026, -.02), (.03, .01), (.018, .035), (0, .04)], 'red' if s < 0 else 'dark', (x + s * .016, 2.42, 1.72), n=16)
@model
def airladder():
    """Twelve and a half metres of rope ladder, down from its hook."""
    part('body'); [tube((s * .22, 0, 0), (s * .22, 0, -12.5), .016, 'canvas', 6) for s in (-1, 1)]; [cyl((0, 0, -.35 - k * .34), .019, .48, 'wood', (0, pi / 2, 0), n=8, bevel=0) for k in range(36)]
def swide(s):
    if abs(s) >= 23: return 0
    if s > 6: return 4.7 * (1 - ((s - 6) / 17) ** 2)
    if s < -16: return 4.7 * math.sqrt(max(0, 1 - ((-16 - s) / 7) ** 2 * .55))
    return 4.7
def sdeck(s): return 3.6 + s * .055
@model
def lostship():
    """An old steamer, 46 m. Its deck is where the rules raise the ground (World.Deck, ShipWide), so everything here stands a little outside or above."""
    part('body'); random.seed(9); S = [-23.9, -23.0, -22, -20.5, -19, -17, -14, -11, -8, -5, -2, 1, 4, 6, 8, 10, 12, 14, 16, 18, 19.5, 21, 22, 22.8, 23.6]; H = [(-8, .62), (-5, .80), (-2.2, .92), (-.4, .985), (.12, 1.0), (.95, 1.03)]
    W = lambda s: max(.12, swide(max(-22.9, min(22.6, s))) + .55) if -23.2 < s < 23.2 else (3.6 if s < 0 else .12)
    def strip(z0, k0, z1, k1, mat, off=0):
        for sd in (-1, 1):
            bm = bmesh.new(); A = [bm.verts.new((sd * (W(s) * k0 + off), s + (.5 * max(0, z0 + 1) * .3 if s > 20 else 0), sdeck(s) + z0)) for s in S]; B = [bm.verts.new((sd * (W(s) * k1 + off), s + (.5 * max(0, z1 + 1) * .3 if s > 20 else 0), sdeck(s) + z1)) for s in S]
            for i in range(len(S) - 1): bm.faces.new((A[i], A[i + 1], B[i + 1], B[i]))
            add(bm, mat, 0, True)
        v = [(W(-23.9) * k0 + off, z0), (W(-23.9) * k1 + off, z1)]; hull([(-v[0][0], -23.9, sdeck(-23.9) + v[0][1]), (v[0][0], -23.9, sdeck(-23.9) + v[0][1]), (v[1][0], -23.9, sdeck(-23.9) + v[1][1]), (-v[1][0], -23.9, sdeck(-23.9) + v[1][1])], [(0, 1, 2, 3)], mat, 0)
    for (z0, k0), (z1, k1) in zip(H, H[1:]): strip(z0, k0, z1, k1, 'red' if z1 <= -2.2 else 'white' if z0 == .12 else 'rust')
    strip(.95, 1.03, .12, .97, 'rust', -.10)  # inside of the bulwark
    [pipe([(sd * W(s) * 1.03 - sd * .05, s + (.3 if s > 20 else 0), sdeck(s) + .98) for s in S], .085, 'wood', 10) for sd in (-1, 1)]; pipe([(-3.3, -23.9, sdeck(-23.9) + .98), (3.3, -23.9, sdeck(-23.9) + .98)], .085, 'wood', 10); [pipe([(sd * (W(s) * 1.005), s, sdeck(s) - .02) for s in S], .07, 'dark', 8) for sd in (-1, 1)]
    # planks, cut to the outline
    for k in range(-15, 16):
        x = k * .32; ys = [s / 2 for s in range(-46, 47) if swide(s / 2) + .35 > abs(x) + .1]
        if len(ys) < 2: continue
        bm = bmesh.new(); a, b = ys[0], ys[-1]; NS = max(12, int((b - a) / .25)); q = [a + (b - a) * i / NS for i in range(NS + 1)]; V = [[bm.verts.new((x + u, y, sdeck(y) + .055 + random.uniform(0, .012))) for y in q] for u in (-.15, .15)]; [bm.faces.new((V[0][i], V[1][i], V[1][i + 1], V[0][i + 1])) for i in range(NS) if not (abs(x) < 1.75 and abs((q[i] + q[i + 1]) / 2 - 2.5) < 1.75)]; add(bm, 'wood', 0)
    # the bridge
    z = sdeck(-13.7); box((0, -13.75, z + 1.62), (6.3, 8.6, 3.5), 'white', .08); box((0, -13.6, z + 3.46), (6.9, 9.4, .16), 'wood', .03); box((0, -9.35, z + 2.35), (5.4, .08, .85), 'glassdark', .01); [box((-2.2 + k * .88, -9.30, z + 2.35), (.10, .08, .95), 'wood', .01) for k in range(6)]
    for sd in (-1, 1): [(cyl((sd * 3.17, -16.8 + k * 1.5, z + 2.0), .27, .06, 'copperold', (0, pi / 2, 0), n=24), cyl((sd * 3.19, -16.8 + k * 1.5, z + 2.0), .20, .05, 'glassdark', (0, pi / 2, 0), n=20)) for k in range(5)]; rail([(sd * 3.35, -18.2, z + 3.5), (sd * 3.35, -9.1, z + 3.75)], .95)
    box((0, -18.10, z + 1.1), (1.1, .08, 2.0), 'wood', .02); cyl((.4, -18.16, z + 1.1), .04, .05, 'copper', (pi / 2, 0, 0), n=12); lathe([(.30, -.07), (.38, 0), (.30, .07), (.23, 0), (.30, -.07)], 'stripe', (-1.7, -9.26, z + 1.3), (pi / 2, 0, 0), 28)
    lathe([(1.0, 0), (.95, 3.9), (1.02, 4.0), (1.02, 4.2), (.9, 4.2), (.85, 3.4)], 'stripe', (0, -15.6, z + 3.4), (.10, 0, 0), 36); lathe([(1.0, 2.4), (1.0, 3.1), (.96, 3.1)], 'dark', (0, -15.6, z + 3.4), (.10, 0, 0), 36); [lathe([(.16, 0), (.16, .8), (.32, 1.0), (.34, 1.3), (.28, 1.3)], 'copperold', (sd * 2.1, -12.2, z + 3.5), n=22) for sd in (-1, 1)]
    # masts with their ropes, a derrick, winch, anchor, boat, crates of the deck
    for y, h in ((8.2, 10.5), (-20.4, 8.2)): b = sdeck(y); cyl((0, y, b + h / 2), .19, h, 'wood', (.02, 0, 0), .10, 18); lathe([(.10, 0), (.34, .05), (.40, .55), (.36, .55), (.30, .08)], 'wood', (0, y - .1, b + h * .72), n=20); tube((-1.7, y - .1, b + h * .62), (1.7, y - .1, b + h * .62), .07, 'wood', 10); [tube((sd * swide(y - 1.2) * .98, y - 1.2, b + .9), (0, y - .1, b + h * .72), .022, 'canvas', 6) for sd in (-1, 1)]; [tube((sd * swide(y + 1.0) * .98, y + 1.0, b + .9), (0, y - .1, b + h * .72), .022, 'canvas', 6) for sd in (-1, 1)]
    prism([(0, 0), (1.5, -.35), (1.1, -.72), (1.6, -1.15), (0, -.95)], .02, 'stripe', (.1, 8.05, sdeck(8.2) + 10.2), (pi / 2, 0, 0), .002); tube((.3, 8.0, sdeck(8) + 1.6), (2.2, 3.4, sdeck(5) + 5.6), .09, 'rust', 10); tube((0, 8.1, sdeck(8) + 7.6), (2.2, 3.4, sdeck(5) + 5.6), .02, 'canvas', 6)
    b = sdeck(17); [cyl((0, 17, b + .5), .42, 1.5, 'rust', (0, pi / 2, 0), n=28)]; [cyl((sd * .8, 17, b + .5), .62, .10, 'dark', (0, pi / 2, 0), n=28) for sd in (-1, 1)]; box((0, 17, b + .15), (2.0, .9, .3), 'dark', .04)
    for sd in (-1, 1): x = sd * (W(19.5) * .99 + .10); y = 19.5; zz = sdeck(19.5) - 1.3; tube((x, y, zz + .7), (x, y, zz - .5), .08, 'dark', 10); tube((x, y - .55, zz - .15), (x, y, zz - .6), .08, 'dark', 10); tube((x, y + .55, zz - .15), (x, y, zz - .6), .08, 'dark', 10); tube((x, y - .3, zz + .55), (x, y + .3, zz + .55), .06, 'dark', 10)
    for at, sz, r in (((-3.0, 5.6, 0), 1.0, .2), ((-2.9, 6.8, 0), .8, .7), ((3.1, 10.2, 0), .9, .4), ((-2.4, -3.0, 0), 1.0, .1), ((-3.4, -3.6, 0), .7, .5)): b = sdeck(at[1]) + .06; box((at[0], at[1], b + sz / 2), (sz, sz, sz), 'wood', .02, (0, 0, r)); [box((at[0], at[1], b + zz), (sz * 1.04, sz * 1.04, .09), 'dark', .01, (0, 0, r)) for zz in (.10, sz - .10)]
    bm_y = -5.6; lathe([(.02, -1.9), (.45, -1.5), (.72, -.6), (.75, .4), (.55, 1.4), (.04, 2.0)], 'white', (3.35, bm_y, sdeck(bm_y) + .75), (-pi / 2, 0, 0), 24); [tube((3.35, bm_y + k, sdeck(bm_y)), (3.35, bm_y + k, sdeck(bm_y) + 1.9), .06, 'rust', 10) for k in (-1.4, 1.4)]
@model
def shiphatch():
    """The way in: a rim of steel like the mouth of a cave, a lid thrown open, a ladder down."""
    part('body'); lathe([(1.30, -.2), (1.30, .74), (1.36, .82), (1.98, .82), (2.06, .74), (2.06, -.2)], 'rust', n=8, rot=(0, 0, pi / 8)); [cyl((1.68 * cos(a), 1.68 * sin(a), .84), .06, .05, 'steel', n=8) for a in [k * pi / 8 for k in range(16)]]; shaft8(1.30, -6.0, 'rust'); box((-2.35, 0, 1.35), (.12, 2.4, 2.3), 'rust', .03, (0, -.28, 0)); [box((-2.27, y, 1.35), (.10, .14, 2.2), 'dark', .02, (0, -.28, 0)) for y in (-.7, .7)]; lathe([(.18, -.02), (.22, 0), (.18, .02), (.15, 0), (.18, -.02)], 'red', (-2.18, 0, 1.4), (0, pi / 2 - .28, 0), 24)
    tube((-1.72, 1.02, .885), (1.72, 1.06, .885), .055, 'steel', 14); hang(.10, 1.04, .885, .055)
@model
def bunk():
    part('body')
    for z in (.45, 1.45): box((0, 0, z), (.9, 1.95, .08), 'wood', .02); box((0, .0, z + .12), (.8, 1.85, .16), 'cloth', .07); box((0, .72, z + .24), (.5, .32, .12), 'canvas', .05); box((0, -.35, z + .215), (.86, 1.1, .06), 'rug' if z < 1 else 'stripe', .03)
    [box((sx * .45, sy * .96, 1.0), (.07, .07, 2.0), 'wood', .01) for sx in (-1, 1) for sy in (-1, 1)]; box((.47, .2, 1.72), (.03, 1.2, .12), 'wood', .01)
@model
def shipengine():
    part('body'); box((0, 0, .25), (1.7, 3.2, .5), 'dark', .05); [(cyl((0, -1.05 + k * 1.05, 1.25), .40, 1.5, 'green', n=32), lathe([(.43, 0), (.46, .05), (.43, .12)], 'copper', (0, -1.05 + k * 1.05, 1.95), n=32), cyl((0, -1.05 + k * 1.05, 2.12), .16, .3, 'steel', n=20), [cyl((.40 * cos(a), -1.05 + k * 1.05 + .40 * sin(a), 2.04), .035, .06, 'steel', n=8) for a in [q * pi / 4 for q in range(8)]]) for k in range(3)]
    pipe(bend([(.75, -1.4, .45), (.75, -1.4, 1.7), (.75, 1.4, 1.7), (.75, 1.4, 3.4)], .25), .09, 'copperold'); pipe(bend([(-.75, 1.3, .45), (-.75, 1.3, 1.5), (-.75, -1.6, 1.5), (-.75, -1.6, 3.4)], .25), .07, 'copper'); [cyl((-.86, y, 1.5), .13, .05, 'white', (0, pi / 2, 0), n=24) for y in (-.5, .3)]; lathe([(.26, -.02), (.30, 0), (.26, .02), (.23, 0), (.26, -.02)], 'red', (.90, .3, 1.7), (0, pi / 2, 0), 24); cyl((0, 1.95, .62), .75, .16, 'rust', (pi / 2, 0, 0), n=36); cyl((0, 2.2, .62), .12, .9, 'steel', (pi / 2, 0, 0), n=20)
@model
def shipdesk():
    part('body'); box((0, 0, .78), (1.8, .85, .07), 'wood', .02); [box((s * .62, 0, .38), (.48, .75, .74), 'wood', .02) for s in (-1, 1)]; [cyl((s * .62, -.39, z), .03, .04, 'copper', (pi / 2, 0, 0), n=12) for s in (-1, 1) for z in (.22, .55)]; box((.1, .0, .82), (.75, .52, .012), 'paper', .002, (0, 0, .15)); [tube((-.1, .1, .83), (.3, -.12, .83), .008, 'copper', 6)]; lathe([(.08, 0), (.09, .02), (.03, .05), (.03, .16), (.11, .2), (.10, .34), (.04, .38)], 'copper', (-.65, .15, .815), n=20); lathe([(.045, .20), (.06, .27), (.045, .33)], 'glow', (-.65, .15, .815), n=14)
    lathe([(.0, -.17), (.12, -.12), (.17, 0), (.12, .12), (0, .17)], 'blue', (.66, .12, 1.05), (0, .4, 0), 24); lathe([(.185, -.01), (.2, 0), (.185, .01), (.175, 0), (.185, -.01)], 'copper', (.66, .12, 1.05), (pi / 2, 0, 0), 28); cyl((.66, .12, .84), .10, .05, 'wood', n=20); box((0, -.95, .45), (.5, .5, .07), 'wood', .02); [box((x, -.95 + y, .22), (.05, .05, .44), 'wood', .01) for x in (-.2, .2) for y in (-.2, .2)]; box((0, -1.18, .85), (.5, .05, .75), 'wood', .02)
@model
def barrel(): part('body'); lathe([(0, 0), (.27, 0), (.33, .22), (.35, .45), (.33, .68), (.27, .9), (.25, .9), (.25, .87), (0, .87)], 'wood', n=26); [lathe([(r, z), (r + .012, z + .01), (r + .012, z + .05), (r, z + .06)], 'dark', n=26) for r, z in ((.30, .10), (.345, .32), (.345, .54), (.30, .74))]
@model
def shipdoor():
    """The captain's door, two leaves. 2 m wide."""
    for s, nm in ((-1, 'left'), (1, 'right')): part(nm, (s * 1.0, 0, 0)); box((s * .5, 0, 1.1), (.98, .09, 2.2), 'wood', .02); [box((s * .5, -.055, z), (.70, .03, h), 'wood', .015) for z, h in ((.55, .7), (1.55, .9))]; [box((s * .5, -.075, z), (.98, .02, .07), 'copperold', .005) for z in (.12, 1.05, 2.1)]; lathe([(.03, 0), (.055, .03), (.03, .07), (0, .075)], 'copper', (s * .1, -.06, 1.05), (pi / 2, 0, 0), 18)
@model
def find_key(): part('body'); lathe([(.05, -.012), (.068, 0), (.05, .012), (.038, 0), (.05, -.012)], 'gold', (0, .14, .10), (0, pi / 2, 0), 24); tube((0, .08, .10), (0, -.16, .10), .013, 'gold', 14); [box((0, y, .065), (.014, .025, .06), 'gold', .003) for y in (-.15, -.10)]; box((.0, .14, .02), (.03, .02, .04), 'dark', .003)
@model
def find_page(): part('body'); box((0, 0, .035), (.24, .32, .05), 'leather', .012); box((.004, 0, .036), (.225, .305, .036), 'paper', .003); box((0, 0, .064), (.25, .05, .008), 'gold', .002); box((.10, -.18, .035), (.03, .08, .004), 'stripe', .001)
@model
def find_chest():
    part('body'); box((0, 0, .28), (1.0, .62, .55), 'wood', .02); lathe([(.31, -.5), (.31, .5)], 'wood', (0, 0, .55), (0, pi / 2, 0), 32); [lathe([(.318, x), (.33, x), (.33, x + .08), (.318, x + .08)], 'gold', (0, 0, .55), (0, pi / 2, 0), 32) for x in (-.5, -.04, .42)]; [box((x, 0, .28), (.08, .645, .56), 'gold', .008) for x in (-.46, 0, .46)]; box((0, -.33, .56), (.2, .05, .2), 'gold', .01); cyl((0, -.36, .55), .022, .03, 'dark', (pi / 2, 0, 0), n=12); [lathe([(.05, 0), (.05, .012), (0, .012)], 'gold', (x, y, z), (.3 * x, .4 * y, 0), 14) for x, y, z in ((.62, -.35, .01), (.50, -.48, .01), (-.58, -.40, .01), (.18, -.52, .01), (-.2, -.55, .01))]
@model
def tool5():
    """The storm vacuum: a third barrel, a drum of dust on top, a wide mouth."""
    vac(True); cur_ = cur
    part('body2'); cyl((0, .43, .145), .036, .24, 'steel', (pi / 2, 0, 0), n=24); lathe([(.045, 0), (.135, .15), (.128, .15), (.040, 0)], 'copper', (0, .56, .085), (-pi / 2, 0, 0), 32); lathe([(.137, .135), (.146, .143), (.137, .152)], 'glow', (0, .56, .085), (-pi / 2, 0, 0), 32); [box((.10 * cos(a), .66, .085 + .10 * sin(a)), (.012, .10, .012), 'dark', .002) for a in [k * pi / 4 for k in range(8)]]; lathe([(0, 0), (.032, .006), (.037, .03), (.037, .06), (.030, .08), (0, .085)], 'copper', (0, .27, .112), n=28); [lathe([(.0375, z), (.040, z + .004), (.0375, z + .008)], 'dark', (0, .27, .112), n=28) for z in (.026, .056)]
# ---------------- 0.13: cableway, what machines get with a new level, birds
@model
def cable():
    """A station of the cableway. The rope runs 3.35 m up round a wheel that lies flat; the head turns to face the line, the sand waits in a round bin below."""
    part('body'); cyl((0, 0, .12), 1.46, .24, 'concrete', n=48, bevel=.04); lathe([(1.28, .30), (1.36, 1.22), (1.40, 1.24), (1.40, 1.30), (1.30, 1.30), (1.22, .95), (.50, .62), (0, .60)], 'paint', n=48); [lathe([(1.31 + z * .06, z), (1.36 + z * .06, z + .015), (1.36 + z * .06, z + .065), (1.31 + z * .06, z + .08)], 'dark', n=48) for z in (.34, .78)]
    lattice((0, 0, .24), (0, 0, 3.0), .46, .46, 5, 'dark', .045); cyl((0, 0, 1.6), .11, 2.9, 'steel', n=20); lathe([(.42, 0), (.42, .05), (.20, .16), (.17, .16)], 'steel', (0, 0, 2.98), n=32); [box((1.34 * cos(a), 1.34 * sin(a), .52), (.09, .09, .7), 'dark', .012, (0, 0, a)) for a in [pi / 8 + k * pi / 4 for k in range(8)]]
    chute(1.5, .3); panel((1.12, -1.12, .85), .36, .5, (0, 0, .78)); tube((1.12, -1.12, .2), (1.12, -1.12, .62), .05, 'dark'); motor((-1.08, -1.08, .5), (0, pi / 2, .8), 1.3)
    part('fill', (0, 0, .70)); lathe([(0, .30), (.35, .22), (.85, .06), (1.20, 0), (0, 0)], 'sand', (0, 0, .70), n=32)
    part('head', (0, 0, 3.35)); box((0, .25, 3.86), (.34, 2.3, .22), 'paint', .04); [box((s * .22, .25, 3.86), (.05, 2.34, .30), 'dark', .012) for s in (-1, 1)]; cyl((0, 0, 3.64), .15, .34, 'dark', n=24); box((0, -.55, 4.12), (.62, .72, .34), 'white', .05); motor((0, .12, 4.14), (pi / 2, 0, 0), 1.7); [box((s * .33, -.55, 4.10 + k * .07), (.03, .56, .03), 'dark', .004) for s in (-1, 1) for k in range(-1, 2)]; lamp((0, 1.30, 3.97), 'glow', .06); [box((s * .95, 1.35, 3.62), (.10, .46, .10), 'steel', .02) for s in (-1, 1)]; box((0, 1.35, 3.72), (2.1, .12, .10), 'dark', .02); [cyl((s * .95, 1.35 + y, 3.42), .10, .05, 'steel', (0, pi / 2, 0), n=20) for s in (-1, 1) for y in (-.16, .16)]
    part('wheel', (0, 0, 3.35)); lathe([(.90, -.07), (.99, -.07), (.99, -.045), (.945, -.02), (.945, .02), (.99, .045), (.99, .07), (.90, .07), (.90, -.07)], 'steel', (0, 0, 3.35), n=56); [box((.50 * cos(a), .50 * sin(a), 3.35), (.86, .09, .07), 'paint', .015, (0, 0, a)) for a in [k * pi / 3 for k in range(6)]]; cyl((0, 0, 3.35), .19, .16, 'dark', n=24)
@model
def skip():
    """A bucket of the cableway; its origin is the rope, it hangs on the outer side."""
    part('body'); box((0, 0, .02), (.07, .34, .11), 'dark', .015); [cyl((0, y, .075), .055, .05, 'steel', (0, pi / 2, 0), n=16) for y in (-.11, .11)]; pipe(bend([(.02, 0, .0), (.30, 0, -.02), (.30, 0, -.52)], .12), .032, 'steel'); tube((.30, -.37, -.55), (.30, .37, -.55), .030, 'steel'); [tube((.30, y, -.55), (.30, y, -1.18), .026, 'steel') for y in (-.37, .37)]; [cyl((.30, y, -1.18), .055, .05, 'dark', (pi / 2, 0, 0), n=16) for y in (-.355, .355)]
    frustum((.30, 0, -1.62), (.40, .46), (.66, .68), .62, 'paint', .015, True); box((.30, 0, -1.62), (.42, .48, .03), 'dark', .008); [box((.30 + s * .335, 0, -1.0), (.035, .74, .05), 'dark', .008) for s in (-1, 1)]; [box((.30, s * .345, -1.0), (.70, .035, .05), 'dark', .008) for s in (-1, 1)]
    part('fill', (.30, 0, -1.22)); hull([(.30 + sx * .29, sy * .30, -1.22) for sx, sy in ((-1, -1), (1, -1), (1, 1), (-1, 1))] + [(.30, 0, -1.22)] + [(.30 + sx * .27, sy * .28, -1.02) for sx, sy in ((-1, -1), (1, -1), (1, 1), (-1, 1))] + [(.30, 0, -.86)], [(0, 1, 6, 5), (1, 2, 7, 6), (2, 3, 8, 7), (3, 0, 5, 8), (5, 6, 9), (6, 7, 9), (7, 8, 9), (8, 5, 9), (0, 1, 4), (1, 2, 4), (2, 3, 4), (3, 0, 4)], 'sand', .03, True)
@model
def pylon():
    """The top of a pylon; the rope lies at z .1, the lanes at x -+.95."""
    part('body'); box((0, 0, -.38), (2.5, .16, .20), 'paint', .03); [hull([(s * .25, -.07, -1.05), (s * .25, .07, -1.05), (s * .33, .07, -1.05), (s * .33, -.07, -1.05), (s * .86, -.07, -.47), (s * .86, .07, -.47), (s * .96, .07, -.47), (s * .96, -.07, -.47)], [(0, 1, 2, 3), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)], 'dark', .01) for s in (-1, 1)]; box((0, 0, -.72), (.62, .62, .5), 'dark', .04)
    [box((s * .90, 0, -.20), (.05, 1.1, .16), 'dark', .012) for s in (-1, 1)]; [cyl((s * .95, y, -.03), .10, .06, 'steel', (0, pi / 2, 0), n=22) for s in (-1, 1) for y in (-.42, -.14, .14, .42)]; lamp((0, 0, -.28), 'red', .05); rail([(-1.2, .22, -.28), (-.35, .22, -.28)], .55); rail([(.35, .22, -.28), (1.2, .22, -.28)], .55); box((0, .22, -.29), (2.4, .34, .03), 'steel', .005)
@model
def mast(): part('body'); lattice((0, 0, -4), (0, 0, 0), .56, .56, 5, 'dark', .04); box((0, 0, -.04), (.66, .66, .06), 'dark', .01); [box((x, y, -.04), (.13, .13, .12), 'steel', .01) for x in (-.28, .28) for y in (-.28, .28)]
@model
def grouse():
    """A sand bird, 32 cm, faces +y, stands on z 0."""
    part('body', (0, 0, .12)); flesh([((0, -.09, .125), (0, .06, .135), .055, .062), ((0, .06, .135), (0, .11, .165), .050, .034), ((0, -.09, .125), (0, -.17, .115), .040, .014)], 'camel', .012); flesh([((0, -.02, .098), (0, .05, .108), .050, .052)], 'canvas', .012); prism([(-.022, 0), (.022, 0), (.040, -.09), (0, -.15), (-.040, -.09)], .008, 'hide', (0, -.13, .115), (.12, 0, 0), .002); [tube((s * .022, .0, .08), (s * .024, .01, .008), .0045, 'bone', 6) for s in (-1, 1)]; [box((s * .024, .022, .004), (.028, .042, .006), 'bone', .002) for s in (-1, 1)]; lathe([(.052, -.006), (.055, 0), (.052, .006)], 'dark', (0, .072, .138), (-1.1, 0, 0), 24)
    part('head', (0, .11, .175)); flesh([((0, .108, .17), (0, .122, .215), .027, .028), ((0, .122, .218), (0, .138, .220), .028, .022)], 'camel', .0085); hull([(-.009, .158, .222), (.009, .158, .222), (0, .158, .208), (0, .186, .211)], [(0, 1, 2), (0, 1, 3), (1, 2, 3), (2, 0, 3)], 'dark', .001); [lathe([(0, -.005), (.005, 0), (0, .005)], 'dark', (s * .0225, .138, .224), n=8) for s in (-1, 1)]; box((0, .150, .205), (.024, .018, .012), 'dark', .004)
    for s, a in ((-1, 'L'), (1, 'R')): part('wing' + a, (s * .045, .045, .155)); prism([(0, .035), (s * .10, .055), (s * .20, .015), (s * .235, -.03), (s * .19, -.03), (s * .20, -.055), (s * .15, -.045), (s * .14, -.07), (s * .06, -.075), (0, -.06)], .010, 'hide', (s * .040, .045, .150), (0, 0, 0), .003); prism([(0, .034), (s * .10, .053), (s * .15, .030), (s * .08, .0), (0, -.01)], .014, 'camel', (s * .040, .045, .149), (0, 0, 0), .003)

def ring(r, z, mat='dark', at=(0, 0), w=.05, h=.07, n=48): lathe([(r, 0), (r + w, .015), (r + w, h - .015), (r, h)], mat, (*at, z), n=n)
def tank(x, y, z0, r, h, mat='white', band='paint'): lathe([(0, 0), (r * .8, .01), (r, .10), (r, h - .14), (r * .7, h - .03), (0, h)], mat, (x, y, z0), n=28); [ring(r, z0 + h * k, band, (x, y), .018, .05, 28) for k in (.25, .7)]
def flood(at, rot=(0, 0, 0), s=1): box(at, (.26 * s, .12 * s, .18 * s), 'dark', .02, rot); M4 = Matrix.Translation(at) @ Euler(rot).to_matrix().to_4x4(); box(M4 @ Vector((0, .064 * s, 0)), (.21 * s, .012, .13 * s), 'lamp', .003, rot)
def turbine_blades(angles, mat='white', R0=.15, L=3.3, y0=.62, tip=None):
    for a in angles:
        v = []; n = 10
        for i in range(n + 1):
            t = i / n; r = R0 + L * t; ch = (.16 + .34 * min(1, t * 6)) * (1 - .78 * t); tw = .6 * (1 - t) + .05
            for (px, py) in ((-.35, 0), (.0, .11), (.65, 0), (.0, -.05)): x = px * ch; y = py * ch; v.append((x * cos(tw) - y * sin(tw), y0 + x * sin(tw) + y * cos(tw), r))
        f = [(i * 4 + j, i * 4 + (j + 1) % 4, i * 4 + 4 + (j + 1) % 4, i * 4 + 4 + j) for i in range(n) for j in range(4)] + [(0, 1, 2, 3), (n * 4, n * 4 + 1, n * 4 + 2, n * 4 + 3)]
        o = hull(v, f, mat, 0, True); o.data.transform(Matrix.Translation((0, 0, 8.4)) @ Matrix.Rotation(a, 4, 'Y'))
UP = {}
def grows(f): UP[f.__name__[3:]] = f; return f
@grows
def up_digger(l):
    part('turret', (0, -.1, .84)); box((0, -1.18, 1.62), (1.15, .62, .34), 'dark', .05); [box((x, -1.18, 1.81), (.035, .56, .05), 'steel', .004) for x in [-.45 + k * .15 for k in range(7)]]; cyl((.62, -.98, 2.0), .06, .75, 'rust', n=14); cyl((.62, -.98, 2.39), .075, .05, 'dark'); box((-.28, .02, 2.17), (.78, .10, .06), 'dark', .012); [flood((-.28 + x, .06, 2.27), (-.15, 0, 0)) for x in (-.26, .02, .28)]; [tank(s * .80, -.35, .98, .14, .62, 'steel', 'dark') for s in (-1, 1)]
    if l > 1: [box((s * .735, -.30, 1.28), (.07, 1.30, .50), 'paint', .025) for s in (-1, 1)]; box((0, -1.56, 1.22), (1.45, .24, .80), 'dark', .06); [bolts([(x, -1.69, z) for x in (-.6, -.2, .2, .6) for z in (.95, 1.48)], .035, 'steel', (pi / 2, 0, 0))]; tube((-.50, -.80, 2.0), (-.50, -.80, 3.05), .022, 'steel'); lamp((-.50, -.80, 3.03), 'red', .045); box((0, -.72, 2.02), (.44, .34, .36), 'white', .05); cyl((-.12, -1.25, 2.02), .06, .5, 'rust', n=14)
    part('body'); [box((s * 1.02, 0, .70), (.50, 2.9, .045), 'paint', .012) for s in (-1, 1)]; [box((s * 1.25, y, .60), (.04, .30, .22), 'dark', .01) for s in (-1, 1) for y in (-1.1, 1.1)]
    if l > 1: [box((s * 1.285, 0, .47), (.05, 2.3, .36), 'dark', .02) for s in (-1, 1)]; [flood((s * .62, 1.12, .82)) for s in (-1, 1)]
@grows
def up_silo(l):
    part('body'); C = [(-1.13, -1.13), (1.13, -1.13)] + ([(1.13, 1.13), (-1.13, 1.13)] if l > 1 else []); [(cyl((x, y, .12), .35, .24, 'concrete', n=24), tank(x, y, .24, .31, 2.5 if l < 2 else 3.0), pipe(bend([(x, y, 2.7 if l < 2 else 3.2), (x, y, 3.05 if l < 2 else 3.55), (x * .62, y * .62, 3.05 if l < 2 else 3.55)], .14), .055, 'copper')) for x, y in C]; lathe([(.34, 4.05), (.34, 4.5), (.44, 4.52), (.44, 4.6), (0, 4.78)], 'white', n=28)
    if l > 1: ring(1.22, 2.05, 'glow', w=.02, h=.05); lathe([(1.18, 3.38), (1.44, 3.38), (1.44, 3.43), (1.18, 3.43)], 'steel', n=40); [box((0, s * .34, 4.52), (.05, .05, .9), 'dark', .01) for s in (-1, 1)]; box((0, 0, 5.0), (.40, .95, .30), 'paint', .05); motor((0, .20, 5.24), s=1.2); lamp((0, -.3, 5.14), 'red', .05); [flood((1.20 * cos(a), 1.20 * sin(a), 3.62), (-.6, 0, a - pi / 2)) for a in (pi / 2 - .5, pi / 2 + .5)]
@grows
@grows
def up_outlet(l):
    part('body'); [tank(x, -.72, .18, .20, 1.25, 'white') for x in (-.72, .72)]; [pipe(bend([(s * .72, -.72, 1.4), (s * .72, -.72, 1.62), (s * .30, -.40, 1.62)], .1), .045, 'copper') for s in (-1, 1)]; ring(.66, .62, 'dark', (0, -.15), .05, .06, 36)
    if l > 1: lathe([(.30, 0), (.40, .05), (.40, .50), (.28, .62), (0, .66)], 'paint', (0, -.15, 1.70), n=32); ring(.40, 1.90, 'glow', (0, -.15), .015, .05, 32); motor((0, -.15, 2.46), (0, 0, 0), 1.0); [flood((s * .74, .74, 1.12), (-.3, 0, -s * .4)) for s in (-1, 1)]
@grows
@grows
def up_solar(l):
    part('panel', (0, 0, 1.15)); R = (-.5, 0, 0); RM = Euler(R).to_matrix(); c = Vector((0, 0, 1.22)); [box(c + RM @ Vector((s * 1.03, 0, .13)), (.03, 1.85, .32), 'mirror', .004, (-.5, s * .45, 0)) for s in (-1, 1)]; [tube(c + RM @ Vector((s * .92, y, -.02)), c + RM @ Vector((s * 1.06, y, .12)), .014, 'dark', 6) for s in (-1, 1) for y in (-.7, .7)]; [box(c + RM @ Vector((s * .955, 0, .015)), (.03, 1.88, .07), 'paint', .006, R) for s in (-1, 1)]
    if l > 1: [box(c + RM @ Vector((0, s * 1.03, .15)), (1.85, .03, .36), 'mirror', .004, (-.5 - s * .45, 0, 0)) for s in (-1, 1)]; [box(c + RM @ Vector((0, s * .945, .015)), (1.92, .03, .07), 'paint', .006, R) for s in (-1, 1)]; cyl(c + RM @ Vector((0, 0, -.18)), .16, .20, 'dark', R, n=24)
    part('body'); box((-.30, .28, .34), (.34, .34, .48), 'white', .04); [box((-.30, .28 + .172, .22 + k * .09), (.24, .012, .03), 'green2', .003) for k in range(3 if l > 1 else 2)]
    if l > 1: box((-.30, -.26, .34), (.34, .34, .48), 'white', .04); tube((.62, .62, 0), (.62, .62, 1.0), .02, 'steel'); lathe([(0, 0), (.07, .01), (.05, .06), (0, .07)], 'white', (.62, .62, 1.0), n=18)
@grows
def up_turbine(l):
    part('rotor', (0, .62, 8.4)); lathe([(.22, 0), (.23, .10), (.22, .14)], 'paint', (0, .50, 8.4), (-pi / 2, 0, 0)); [turbine_blades([k * 2 * pi / 3 + pi / 3 for k in range(3)], 'white', .15, 2.1 if l < 2 else 3.3, .72)]
    if l > 1: lathe([(1.30, -.05), (1.34, -.05), (1.34, .05), (1.30, .05), (1.30, -.05)], 'paint', (0, .68, 8.4), (-pi / 2, 0, 0), 48)
    part('head', (0, 0, 8.3)); box((0, -.62, 8.42), (.70, .72, .62), 'white', .10); [box((s * .36, -.62, 8.30 + k * .10), (.02, .56, .04), 'dark', .004) for s in (-1, 1) for k in range(3)]
    if l > 1: prism([(-.95, .1), (-1.75, .30), (-1.85, 1.15), (-1.45, 1.15), (-.95, .35)], .06, 'paint', (-.03, 0, 8.45), (pi / 2, 0, pi / 2), .02)
    part('body'); [(box((x, y, .48), (.42, .42, .72), 'grey', .04), box((x, y, .88), (.30, .30, .08), 'copper', .02)) for x, y in ([(-.70, -.70), (.70, -.70)] + ([(.70, .70), (-.70, .70)] if l > 1 else []))]; [ring(r, z, 'paint', w=.03, h=.14, n=28) for r, z in ((.306, 2.3), (.280, 4.0))][:l]
@grows
def up_battery(l):
    part('body'); [(box((x, y, 1.98 + .62 * k), (.74 - .10 * k, .74 - .10 * k, .56), 'white', .05), box((x, y, 1.98 + .62 * k), (.76 - .10 * k, .76 - .10 * k, .05), 'paint', .01), box((x * 1.0 + (.375 - .05 * k) * (1 if x > 0 else -1), y, 1.98 + .62 * k), (.02, .10, .38), 'green2', .004)) for k in range(l) for x in (-.48, .48) for y in (-.48, .48)]; top = 2.28 + .62 * (l - 1); pipe(bend([(-.48, -.48, top), (-.48, -.48, top + .18), (.48, .48, top + .18), (.48, .48, top)], .08), .035, 'copper'); lamp((0, 0, top), 'green2', .06)
    if l > 1: [tube((s * .02, y, 1.6), (s * .02, y, top + .2), .05, 'dark') for s in (1,) for y in (-.92, .92)]
@grows
def up_funnel(l):
    part('body'); ring(1.26, .83, 'glow', w=.02, h=.05); motor((-1.0, 1.30, .56), (0, 0, 0), 1.3); motor((1.0, 1.30, .56), (0, 0, 0), 1.3); [cyl((x, -1.62, .98), .06, .55, 'rust', n=14) for x in (-1.0, 1.0)]
    if l > 1: [tank(x, y, .30, .20, 1.2, 'white') for x, y in ((-1.62, -.45), (1.62, -.45))]; lathe([(.50, 1.80), (.74, 1.88), (.74, 1.98), (.50, 2.0)], 'steel', n=40); [tube((s * .62, s * .62, 2.42), (s * .30, s * .30, 3.10), .05, 'copper', 10) for s in (-1, 1)]
    part('drill', (0, 0, 1.7)); lathe([(.19, 2.42), (.27, 2.45), (.27, 2.58), (.19, 2.60)], 'copper', n=28); lathe([(.19, 2.08), (.25, 2.10), (.25, 2.16), (.19, 2.18)], 'glow', n=28) if l > 1 else None
@grows
def up_pump(l):
    part('body'); motor((-.95, -.80, .62), (0, 0, 0), 2.0); cyl((-.95, -.80, .34), .30, .20, 'steel', n=28); [cyl((x, .95, 1.42), .07, .9, 'rust', n=14) for x in (-.95, .95)]; ring(1.05, .80, 'glow', w=.02, h=.04)
    if l > 1: [tank(x, .30, 1.02 + .50, .20, 1.0, 'white') for x in (-1.12, 1.12)]; pipe(bend([(1.12, .30, 2.5), (1.12, .30, 2.8), (.40, .20, 2.8), (.40, .20, 1.7)], .18), .06, 'copper'); pipe(bend([(-1.12, .30, 2.5), (-1.12, .30, 2.8), (-.40, .20, 2.8), (-.40, .20, 1.7)], .18), .06, 'copper'); lathe([(.96, 1.52), (1.20, 1.60), (1.20, 1.66), (.96, 1.66)], 'steel', n=44)
    part('turret', (0, 0, 1.8)); lathe([(.27, 0), (.30, .02), (.30, .10), (.27, .12)], 'paint', (0, .30, 2.47), (-pi / 2, 0, 0), 28); lathe([(.36, 2.02), (.46, 2.04), (.46, 2.14), (.36, 2.16)], 'dark', n=32)
@grows
@grows
@grows
@grows
def up_harpoon(l):
    part('gun', (0, 0, 2.68)); [(cyl((s * .24, .85, 2.62), .055, 1.1, 'steel', (pi / 2, 0, 0), n=16), box((s * .24, .20, 2.62), (.14, .7, .16), 'dark', .03)) for s in (-1, 1)]; [lathe([(.06, 0), (.075, .02), (.06, .04)], 'paint', (s * .24, 1.32, 2.62), (-pi / 2, 0, 0), 16) for s in (-1, 1)]
    if l > 1: [box((s * .46, .34, 2.76), (.36, .05, .62), 'paint', .015, (0, 0, s * .22)) for s in (-1, 1)]; flood((0, .30, 2.98)); box((0, -.62, 2.92), (.34, .42, .20), 'paint', .04)
    part('turret', (0, 0, 2.04)); cyl((-.46, 0, 2.62), .17, .20, 'copper', (0, pi / 2, 0), n=24); tube((-.40, -.34, 2.1), (-.40, -.34, 3.15 if l > 1 else 2.95), .022, 'steel'); lamp((-.40, -.34, 3.13 if l > 1 else 2.93), 'red', .04)
    if l > 1: lathe([(0, 0), (.14, .03), (.22, .10), (.20, .11), (0, .03)], 'white', (.42, -.34, 3.0), (.7, 0, 0), 24); tube((.42, -.34, 2.4), (.42, -.34, 3.0), .02, 'steel')
@grows
@grows
def up_cable(l):
    part('body'); ring(1.40, 1.02, 'paint', w=.03, h=.10); [lathe([(1.37, 0), (1.47, .22), (1.42, .22), (1.30, .02)], 'paint', (0, 0, 1.29), n=48)]; motor((-1.10, .95, .5), (0, pi / 2, -.7), 1.3); [tube((.24 * x, .24 * y, 2.9), (.95 * x, .95 * y, 1.28), .035, 'dark') for x in (-1, 1) for y in (-1, 1)]
    part('head', (0, 0, 3.35)); [flood((s * .30, 1.42, 3.92), (-.35, 0, 0)) for s in (-1, 1)]; box((0, -1.05, 3.92), (.60, .30, .46), 'dark', .04)
    if l > 1: hull([(-1.30, -1.05, 4.36), (1.30, -1.05, 4.36), (1.30, 1.65, 4.36), (-1.30, 1.65, 4.36), (0, -1.05, 4.72), (0, 1.65, 4.72)], [(0, 3, 5, 4), (1, 4, 5, 2), (0, 4, 1), (3, 2, 5), (0, 1, 2, 3)], 'paint', .02); [box((s * .16, y, 4.18), (.06, .06, .46), 'dark', .01) for s in (-1, 1) for y in (-.95, 1.2)]; lamp((0, .3, 4.70), 'red', .06)
for _k, _f in UP.items():
    for _l in (1, 2): M['%s_up%d' % (_k, _l)] = (lambda f, l: lambda: f(l))(_f, _l)

def bake(name):
    global parts, LEAN; LEAN = name in LEANS
    for o in list(bpy.data.objects): bpy.data.objects.remove(o)
    for m in list(bpy.data.meshes): bpy.data.meshes.remove(m)
    parts = []; random.seed(1); M[name](); lean() if LEAN else None; dg = bpy.context.evaluated_depsgraph_get(); allv, allf, data, odd = [], [], [], []
    for p in parts:
        mats = {}
        for o, mat in p['objs']:
            e = o.evaluated_get(dg); me = e.to_mesh(); me.calc_loop_triangles(); W = o.matrix_world; off = len(allv); odd += [p['name'][:3] in ('gap', 'sta', 'sto') or name == 'camel' and p['name'] in ('bags', 'load') or name[:4] == 'tent' and p['name'][:4] in ('tied', 'shut')] * len(me.vertices); allv += [W @ v.co for v in me.vertices]
            conv = [0.] * len(me.vertices); cnt = [0] * len(me.vertices)
            for ed in me.edges:
                a, b = ed.vertices; d = me.vertices[b].co - me.vertices[a].co; L = d.length
                if L < 1e-6: continue
                d /= L; conv[a] -= me.vertices[a].normal.dot(d); conv[b] += me.vertices[b].normal.dot(d); cnt[a] += 1; cnt[b] += 1
            cn = me.corner_normals
            for t in me.loop_triangles: allf.append([off + i for i in t.vertices]); mats.setdefault(mat, []).append([(W @ me.vertices[me.loops[l].vertex_index].co, cn[l].vector.copy(), max(0, min(1, conv[me.loops[l].vertex_index] / max(1, cnt[me.loops[l].vertex_index]) * 1.9 - .25))) for l in t.loops])
            e.to_mesh_clear()
        data.append((p, mats))
    bvh = BVHTree.FromPolygons(allv, allf if name not in ('belt', 'camel', 'tent', 'tent1', 'tent2') else [f for f in allf if not odd[f[0]]]); dirs = []  # ends and openings of a belt are not always there
    for k in range(20): z = (k + .5) / 20; r = math.sqrt(1 - z * z); a = k * 2.39996; dirs.append(Vector((r * cos(a), r * sin(a), z)))
    grounded = not name.startswith(('tool', 'suit', 'drone', 'find', 'hat', 'buggy', 'dozer', 'rocket', 'camel', 'fox', 'funnelhead', 'hawk', 'sack', 'lantern', 'nozzle', 'pipefoot', 'grouse', 'folk', 'face', 'skip', 'pylon', 'mast', 'airship', 'airladder', 'cavemouth', 'tombmouth', 'shiphatch', 'caverope', 'cavesky', 'fprope')) or name in ('droneport', 'rocketworks'); cache = {}
    def ao(p, n):
        k = (round(p.x, 3), round(p.y, 3), round(p.z, 3), round(n.x, 1), round(n.y, 1), round(n.z, 1))
        if k in cache: return cache[k]
        q = n.to_track_quat('Z', 'Y'); s = 0; R = .25 if name.startswith(('tool', 'hat', 'suit', 'folk', 'face', 'scorpion', 'charge', 'hawk', 'fox', 'grouse', 'radio')) else 1.3; w = 0
        for d in dirs:
            v = q @ d; w += d.z; h = bvh.ray_cast(p + n * .004, v, R)
            if h[0] is None and not (grounded and v.z < 0 and (p.z / -v.z) < R): s += d.z
            elif h[0] is not None: s += d.z * (h[3] / R) ** 1.5
        if name in ('cavemouth', 'tombmouth', 'shiphatch') and p.z < 0: s *= math.exp(p.z * .42)
        cache[k] = s / w if name not in ('suit', 'folk', 'camel', 'fox', 'scorpion') and not name.startswith('face') else .55 + .45 * s / w; return cache[k]   # the joints move, so nothing in them may be black
    buf = bytearray(struct.pack('<4sH', b'SBM1', len(data))); tv = tt = 0
    def st(s): b = s.encode(); return struct.pack('<B', len(b)) + b
    for p, mats in data:
        pv = p['pivot']; buf += st(p['name']) + struct.pack('<3fB', pv.x, pv.z, pv.y, len(mats))
        for mat, tris in mats.items():
            idx = {}; vs = []; ii = []
            for t in tris:
                for q, n, w in (t[0], t[2], t[1]):
                    k = (round(q.x, 4), round(q.y, 4), round(q.z, 4), round(n.x, 2), round(n.y, 2), round(n.z, 2))
                    if k not in idx: idx[k] = len(vs); vs.append((q.x - pv.x, q.z - pv.z, q.y - pv.y, n.x, n.z, n.y, ao(q, n), w))
                    ii.append(idx[k])
            buf += st(mat) + struct.pack('<II', len(vs), len(ii)); tv += len(vs); tt += len(ii) // 3
            for v in vs: buf += struct.pack('<6f2B', *v[:6], int(v[6] * 255), int(v[7] * 255))
            buf += struct.pack('<%dI' % len(ii), *ii)
    os.makedirs(OUT, exist_ok=True); open(os.path.join(OUT, name.rstrip('_') + '.bytes'), 'wb').write(buf); print(name, tv, 'verts', tt, 'tris', len(buf) // 1024, 'KB', flush=True)
@model
def tunnel():
    """Mouth of a worm tunnel, 3 x 3 m: a ring of worm-bored rock with timber, a dark throat that slopes down, a belt end on the front and one at the back."""
    part('body'); box((0, 0, .06), (2.9, 2.9, .14), 'concrete', .04); random.seed(5)
    for k in range(15):
        a = pi * (k + .5) / 15; r = 1.16; c = Vector((r * cos(a), 0, .14 + r * sin(a) * 1.02)); box(c, (.34, 2.3 + random.uniform(-.12, .12), .30 + random.uniform(-.03, .05)), 'stone', .05, (0, -a + pi / 2 + random.uniform(-.05, .05), 0))
    for y in (-.95, 0, .95):
        [box((s * .93, y, .74), (.13, .16, 1.30), 'wood', .02, (0, -s * .10, 0)) for s in (-1, 1)]; box((0, y, 1.40), (1.75, .18, .15), 'wood', .02); [box((s * .62, y, 1.20), (.09, .12, .52), 'wood', .015, (0, s * .85, 0)) for s in (-1, 1)]
    bm = bmesh.new(); ring = [[bm.verts.new((1.02 * cos(a) * (1 - .05 * j), -.95 + .38 * j, .15 + 1.12 * sin(a))) for a in [pi * k / 16 for k in range(17)]] for j in range(6)]
    for A, B in zip(ring, ring[1:]): [bm.faces.new((A[q], A[q + 1], B[q + 1], B[q])) for q in range(16)]
    add(bm, 'rock', 0, True); prism([(1.0 * cos(a), .15 + 1.10 * sin(a)) for a in [pi * k / 18 for k in range(19)]], .04, 'hole', (0, .10, 0), (pi / 2, 0, 0), 0)
    box((0, -.10, .165), (1.9, 2.5, .03), 'dark', .005); [box((s * .98, 1.22, .36), (.10, .55, .46), 'paint', .03) for s in (-1, 1)]; box((0, 1.2, .24), (.86, .62, .10), 'dark', .02); [cyl((0, 1.0 + k * .13, .30), .045, .80, 'steel', (0, pi / 2, 0), n=14, bevel=0) for k in range(4)]
    [lamp((s * .80, 1.02, 1.36), 'glow', .05) for s in (-1, 1)]; box((0, 1.10, 1.72), (.70, .05, .26), 'paint', .02); box((0, 1.13, 1.72), (.52, .02, .09), 'cleanglow', .004); [tube((s * .28, 1.08, 1.60), (s * .28, 1.02, 1.42), .02, 'dark') for s in (-1, 1)]
    for k in range(12): a = random.uniform(.2, 2.94); lathe([(0, .09), (.10, .05), (.13, 0)], 'stone', (1.42 * cos(a) * random.uniform(.9, 1.0), random.choice((-1, 1)) * random.uniform(.5, 1.35), .13), (0, 0, random.random() * 6), 7)
    part('fill', (0, 1.05, .30)); lathe([(.34, 0), (.24, .10), (.12, .17), (0, .19)], 'sand', (0, 1.02, .32), n=18)
@model
def fire():
    """A camp fire: a ring of stones, crossed logs, embers and a kettle on a tripod."""
    part('body'); random.seed(4)
    for k in range(11): a = k * 2 * pi / 11; lathe([(0, .13), (.06, .125), (.10, .08), (.11, .03), (.09, -.04)], 'stone', (.40 * cos(a), .40 * sin(a), 0), (random.uniform(-.15, .15), random.uniform(-.15, .15), a), 9)
    lathe([(0, .05), (.22, .04), (.34, .0)], 'dark', n=24); [tube((.30 * cos(a), .30 * sin(a), .05), (-.05 * cos(a), -.05 * sin(a), .30), .034, 'wood', 10) for a in [k * 2 * pi / 6 + .3 for k in range(6)]]
    for k in range(3): a = k * 2 * pi / 3 + .1; tube((.46 * cos(a), .46 * sin(a), 0), (.03 * cos(a), .03 * sin(a), 1.02), .014, 'dark', 8)
    tube((0, 0, 1.0), (0, 0, .82), .006, 'steel', 6); lathe([(0, .54), (.09, .55), (.12, .60), (.115, .68), (.07, .73), (.075, .74), (0, .77)], 'copperold', n=24); pipe([(-.09, 0, .72), (-.07, 0, .80), (0, 0, .83), (.07, 0, .80), (.09, 0, .72)], .006, 'dark'); pipe([(.11, 0, .62), (.16, 0, .66), (.18, 0, .72)], .014, 'copperold')
    part('embers'); [lathe([(0, .035), (.03, .03), (.045, .008), (.045, 0)], 'heat' if k % 3 else 'glow', (random.uniform(-.17, .17), random.uniform(-.17, .17), .045), n=8) for k in range(13)]
@model
def boat():
    """An old wooden rowing boat, 3.4 m, with a lantern on its bow. y forward."""
    part('hull'); n = 18; bm = bmesh.new(); rows = []
    def W(t): return .62 * (1 - max(0, (t - .45) / .55) ** 2.2) * (1 - .22 * max(0, (.25 - t) / .25) ** 1.5)
    def K(t): return -.20 + .30 * max(0, (t - .62) / .38) ** 2 + .05 * max(0, (.18 - t) / .18)
    def G(t): return .36 + .20 * abs(t - .42) ** 2 * 3
    for sgn, thick in ((1, 0), (0, .035)):
        g = []
        for i in range(n + 1):
            t = i / n; y = -1.65 + 3.4 * t; w = max(.012, W(t) - thick); k = K(t) + thick * 1.2; h = G(t); g.append([bm.verts.new((sx * w * f, y - (thick if i == n else 0), k + (h - k) * e)) for sx, f, e in ((-1, 1, 1), (-1, .97, .62), (-1, .82, .28), (-1, .45, .05), (1, 0, 0), (1, .45, .05), (1, .82, .28), (1, .97, .62), (1, 1, 1))])
        for A, B in zip(g, g[1:]): [bm.faces.new((A[q], A[q + 1], B[q + 1], B[q])) for q in range(8)]
        rows.append(g)
    a, b = rows
    for i in range(n): [bm.faces.new((a[i][q], a[i + 1][q], b[i + 1][q], b[i][q])) for q in (0, 8)]
    [bm.faces.new([bm.verts.new(v.co + Vector((0, d, 0))) for v in g[0]]) for g, d in ((a, 0), (b, .035))]; bm.faces.new([bm.verts.new(p) for p in ((-W(0), -1.65, G(0)), (W(0), -1.65, G(0)), (W(0), -1.61, G(0)), (-W(0), -1.61, G(0)))]); add(bm, 'wood', 0, False)
    [pipe([(s * W(i / n), -1.65 + 3.4 * i / n, G(i / n) + .01) for i in range(n + 1)], .028, 'trunk') for s in (-1, 1)]
    [box((0, y, .20), (2 * w, .26, .04), 'wood', .01) for y, w in ((-1.05, .54), (-.10, .58), (.80, .50))]; [box((0, y, -.02 + .02 * k), (.12, .95, .02), 'trunk', .004) for k, y in ((0, -.6), (0, .4))]; [box((x, -.1, -.06), (.14, 2.1, .02), 'trunk', .004) for x in (-.24, .24)]
    [tube((s * .60, .22, .40), (s * .60, .22, .50), .016, 'dark') for s in (-1, 1)]; tube((0, 1.55, .50), (0, 1.62, 1.12), .018, 'dark'); pipe([(0, 1.62, 1.12), (0, 1.72, 1.18), (0, 1.80, 1.12)], .012, 'dark'); lathe([(.05, 0), (.06, .02), (.06, .03)], 'dark', (0, 1.80, .90), n=12); lathe([(.045, .02), (.055, .08), (.045, .15)], 'lamp', (0, 1.80, .90), n=12); lathe([(.065, .15), (.03, .20), (0, .22)], 'dark', (0, 1.80, .90), n=12)
    pipe([(.1 * cos(k * .7) * (1 + .02 * k), -1.32 + .1 * sin(k * .7), -.03 + .006 * k) for k in range(40)], .013, 'canvas', 8)
    for s, q in ((-1, 'oarL'), (1, 'oarR')):
        part(q, (s * .60, .22, .47)); tube((s * .16, .22, .56), (s * 1.95, .22, .10), .022, 'trunk'); hull([(s * 1.90, .22 - .08, .10), (s * 2.42, .22 - .10, -.03), (s * 2.42, .22 + .10, -.03), (s * 1.90, .22 + .08, .10), (s * 1.90, .22 - .08, .125), (s * 2.42, .22 - .10, -.005), (s * 2.42, .22 + .10, -.005), (s * 1.90, .22 + .08, .125)], [(0, 1, 2, 3), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)], 'trunk', .006)
@model
def find_pearl():
    """A pearl as big as a head in its open shell."""
    part('body')
    for sgn, tilt in ((1, 0), (-1, 1.25)):
        bm = bmesh.new(); g = []
        for i in range(9):
            r = .04 + .30 * i / 8; g.append([bm.verts.new((r * sin(a) * 1.05, -.05 + r * cos(a) * .95, (.10 * (i / 8) ** 2 + .012 * cos(a * 17) * i / 8) * 1.0)) for a in [-1.75 + 3.5 * k / 34 for k in range(35)]])
        for A, B in zip(g, g[1:]): [bm.faces.new((A[q], A[q + 1], B[q + 1], B[q])) for q in range(34)]
        ex = bmesh.ops.extrude_face_region(bm, geom=bm.faces[:]); bmesh.ops.translate(bm, vec=(0, 0, -.03), verts=[v for v in ex['geom'] if isinstance(v, bmesh.types.BMVert)]); place(bm, (0, -.14 if tilt else 0, .05 if tilt else .02), (tilt, 0, 0)); add(bm, 'bone' if not tilt else 'eyew', 0, True)
    lathe([(.155 * sin(t), -.155 * cos(t)) for t in [k * pi / 18 for k in range(19)]], 'pearl', (0, .08, .22), n=36)
@model
def fishglow():
    part('body'); lathe([(0, -.16), (.02, -.14), (.045, -.06), (.05, .02), (.035, .10), (0, .15)], 'fishy', (0, 0, 0), (-pi / 2, 0, 0), 14)
    part('tail', (0, -.14, 0)); hull([(-.003, -.13, 0), (-.003, -.26, .07), (-.003, -.22, 0), (-.003, -.26, -.07), (.003, -.13, 0), (.003, -.26, .07), (.003, -.22, 0), (.003, -.26, -.07)], [(0, 1, 2, 3), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)], 'fishy', 0)
@model
def lakeplant():
    """Pale lily pads with a glowing bud, for the water in the dark."""
    random.seed(2); part('body')
    for k in range(6):
        a = k * 1.1; r = .30 * (k > 0) + .16 * (k % 2); c = (r * cos(a), r * sin(a), .012 + .004 * k); R = random.uniform(.13, .22); bm = bmesh.new(); m = bm.verts.new((c[0], c[1], c[2] - .004)); v = [bm.verts.new((c[0] + R * cos(q + a), c[1] + R * sin(q + a), c[2] + .012)) for q in [.25 + (2 * pi - .5) * i / 22 for i in range(23)]]; [bm.faces.new((m, v[i], v[i + 1])) for i in range(22)]; add(bm, 'green', 0, True)
    tube((0, 0, 0), (.02, 0, .16), .008, 'leafstem', 6); [lathe([(0, 0), (.022, .02), (.016, .06), (0, .09)], 'shroom', (.02, 0, .15), (.5 * cos(k * 1.257), .5 * sin(k * 1.257), 0), 8) for k in range(5)]; lathe([(0, 0), (.02, .02), (.012, .055), (0, .07)], 'lamp', (.02, 0, .16), n=8)

# ---------------- things for the tent. All stand on the floor at the origin and look along +y
def cushion(at, w, d, h, mat, yaw=0):
    bm = bmesh.new(); N = 12; M_ = Matrix.Translation(at) @ Euler((0, 0, yaw)).to_matrix().to_4x4()
    for s in (1, -1):
        g = [[bm.verts.new(M_ @ Vector((w / 2 * x * (1 - .06 * (1 - y * y)), d / 2 * y * (1 - .06 * (1 - x * x)), h / 2 + s * h / 2 * ((1 - x ** 4) * (1 - y ** 4)) ** .5))) for x in [-1 + 2 * i / N for i in range(N + 1)]] for y in [-1 + 2 * j / N for j in range(N + 1)]]
        [bm.faces.new((g[j][i], g[j][i + 1], g[j + 1][i + 1], g[j + 1][i])) for j in range(N) for i in range(N)]
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=.002); add(bm, mat, 0, True)
@model
def deco0():
    part('body'); lathe([(0, .012), (.92, .012), (.95, .006), (.95, 0)], 'rug', n=56); [lathe([(a, .0135), (b, .0135)], m, n=56) for a, b, m in ((.80, .86, 'rug2'), (.52, .56, 'rug2'), (.20, .30, 'canvas'))]
    for k in range(16): a = k * pi / 8; prism([(0, -.045), (.10, 0), (0, .045), (-.10, 0)], .003, 'rug2' if k % 2 else 'canvas', (.68 * cos(a), .68 * sin(a), .012), (0, 0, a), 0)
    for k in range(64): a = k * pi / 32; tube((.94 * cos(a), .94 * sin(a), .005), (1.01 * cos(a), 1.01 * sin(a), .003), .005, 'canvas', 4)
@model
def deco1():
    part('body'); cushion((0, 0, 0), .62, .62, .20, 'rug'); cushion((.50, .12, 0), .52, .52, .17, 'rug2', .5); cushion((.12, .10, .17), .46, .46, .16, 'canvas', .8); [lathe([(0, .03), (.02, .02), (.02, 0)], 'gold', p, n=10) for p in ((0, 0, .19), (.50, .12, .16), (.12, .10, .32))]
@model
def deco2():
    part('body'); box((0, 0, .11), (1.70, .72, .10), 'wood', .02); [cyl((x, y, .04), .035, .10, 'wood', n=12) for x in (-.76, .76) for y in (-.28, .28)]; [cushion((x, .02, .15), .80, .68, .18, 'rug') for x in (-.41, .41)]; [cushion((x, -.16, .30), .50, .28, .24, m) for x, m in ((-.55, 'rug2'), (0, 'canvas'), (.55, 'rug2'))]; [box((s * .84, 0, .26), (.07, .74, .26), 'wood', .02) for s in (-1, 1)]; box((0, -.36, .34), (1.74, .06, .44), 'wood', .02); [prism([(0, -.05), (.05, 0), (0, .05), (-.05, 0)], .01, 'gold', (x, -.39, .36), (pi / 2, 0, 0), 0) for x in (-.6, -.3, 0, .3, .6)]
@model
def deco3():
    part('body'); [lathe(p, m, n=8) for p, m in (([(0, 0), (.10, 0), (.11, .02), (.09, .05), (.09, .06)], 'copper'), ([(.10, .28), (.12, .30), (.06, .38), (.03, .42), (0, .43)], 'copper'))]; [tube((.093 * cos(a), .093 * sin(a), .05), (.103 * cos(a), .103 * sin(a), .29), .008, 'copper', 6) for a in [k * pi / 4 for k in range(8)]]; lathe([(.03, .055), (.03, .16), (.012, .18), (0, .22)], 'lamp', n=12); pipe([(.05 * cos(a), 0, .46 + .05 * sin(a)) for a in [k * pi / 8 for k in range(17)]], .006, 'copper'); lathe([(.086, .06), (.096, .28)], 'glassitem', n=8)
@model
def deco4():
    """A string of lights, 3 m, that hangs at 2.1 m."""
    part('body'); P = [Vector((-1.5 + 3 * k / 24, 0, 2.15 - .28 * (1 - (k / 12 - 1) ** 2))) for k in range(25)]; pipe(P, .006, 'dark', 6); [lathe([(.012, 0), (.012, -.03), (.03, -.05), (.032, -.08), (0, -.105)], ('lamp', 'glow', 'cleanglow')[k % 3], tuple(P[2 * k + 1]), n=12) for k in range(12)]; [lathe([(0, .02), (.02, .015), (.02, 0)], 'steel', tuple(P[i]), n=8) for i in (0, 24)]
@model
def deco5():
    part('body'); lathe([(0, .05), (.16, .05), (.18, .02), (.18, 0)], 'wood', n=24); tube((0, 0, .04), (0, 0, 1.95), .018, 'wood'); tube((-.34, 0, 1.86), (.34, 0, 1.86), .013, 'gold'); lathe([(0, .08), (.03, .05), (.025, .02), (0, 0)], 'gold', (0, 0, 1.94), n=14); bm = bmesh.new()
    g = [[bm.verts.new((-.30 + .60 * i / 10, .018 * sin(i * 1.1 + j * .5) + .02, 1.85 - (1.15 + .16 * (1 - abs(i / 5 - 1))) * j / 12)) for i in range(11)] for j in range(13)]; [bm.faces.new((g[j][i], g[j][i + 1], g[j + 1][i + 1], g[j + 1][i])) for j in range(12) for i in range(10)]; ex = bmesh.ops.extrude_face_region(bm, geom=bm.faces[:]); bmesh.ops.translate(bm, vec=(0, -.008, 0), verts=[v for v in ex['geom'] if isinstance(v, bmesh.types.BMVert)]); add(bm, 'rug', 0, True)
    pipe([(.15 * sin(t) * (.4 + .6 * t / 9), .045, 1.48 - .062 * t) for t in [k * .3 for k in range(31)]], .017, 'gold', 8); [box((0, .042, z), (.56, .006, .02), 'rug2', 0) for z in (1.72, .82)]
@model
def deco6():
    part('body'); lathe([(0, 0), (.13, 0), (.17, .10), (.20, .30), (.22, .32), (.22, .36), (.19, .36), (.18, .30), (0, .30)], 'copperold', n=28); lathe([(0, .315), (.18, .31)], 'soil', n=20); random.seed(3)
    tube((0, 0, .30), (.02, 0, .74), .035, 'trunk', 10)
    for k in range(13):
        a = k * 2.4; L = random.uniform(.42, .62); up = random.uniform(.25, .65); pts = [Vector((.02 + L * t * cos(a), L * t * sin(a), .74 + up * t - .62 * t * t)) for t in [i / 8 for i in range(9)]]; pipe(pts, .006, 'leafstem', 5)
        for i in range(1, 9):
            for s in (-1, 1): d = Vector((-sin(a), cos(a), 0)) * s; q = pts[i]; l = .15 * (1.1 - abs(i / 8 - .5)); e = q + d * l + Vector((cos(a), sin(a), 0)) * .07 + Vector((0, 0, -.04)); hull([q, (q + e) / 2 + Vector((cos(a), sin(a), 0)) * .012, e, (q + e) / 2 - Vector((cos(a), sin(a), 0)) * .012], [(0, 1, 2, 3)], 'leaf', 0)
@model
def deco7():
    part('body'); lathe([(0, .02), (.26, .02), (.29, .035), (.30, .03), (.27, 0), (0, 0)], 'copper', n=40); lathe([(0, 0), (.05, .003), (.07, .04), (.065, .08), (.034, .11), (.036, .115), (0, .135)], 'mirror', (-.06, .05, .02), n=28); pipe([(.0, .05, .07), (.05, .05, .10), (.07, .05, .14)], .009, 'mirror'); [lathe([(0, .002), (.02, .004), (.025, .06), (.022, .06), (.018, .008), (0, .007)], 'glassitem', (x, y, .02), n=18) for x, y in ((.12, -.08), (.05, -.16), (-.10, -.14))]; [lathe([(0, .02), (.012, .012), (.012, 0)], 'date', (.13 + .025 * cos(k * 1.3), .10 + .025 * sin(k * 1.3), .02 + .012 * (k > 4)), n=8) for k in range(8)]
@model
def deco8():
    part('body')
    for x, y, s, m in ((-.20, 0, 1.0, 'stone'), (.18, .08, .72, 'copperold'), (.05, -.20, .5, 'rust')):
        lathe([(0, 0), (.10 * s, 0), (.17 * s, .14 * s), (.19 * s, .28 * s), (.13 * s, .44 * s), (.07 * s, .50 * s), (.075 * s, .56 * s), (.10 * s, .59 * s), (.085 * s, .59 * s), (.06 * s, .54 * s)], m, (x, y, 0), n=32); [pipe([(x + (r + .003) * s * cos(a), y + (r + .003) * s * sin(a), z * s + .012 * s * sin(a * 9)) for a in [k * pi / 24 for k in range(49)]], .006 * s, 'canvas', 5) for r, z in ((.186, .24), (.178, .34))]
@model
def deco9():
    part('body'); lathe([(0, .10), (.17, .10), (.20, .07), (.20, 0)], 'wood', n=28); pts = [(0, .10 * sin(t * 1.5) - .02, .10 + .86 * t) for t in [k / 14 for k in range(15)]]
    bm = bmesh.new(); g = [[bm.verts.new((p[0] + .10 * (1 - k / 14) ** .8 * cos(a) + .001 * cos(a), p[1] + .10 * (1 - k / 14) ** .8 * sin(a) + .001 * sin(a), p[2])) for a in [q * pi / 9 for q in range(18)]] for k, p in enumerate(pts)]; [bm.faces.new((A[q], A[(q + 1) % 18], B[(q + 1) % 18], B[q])) for A, B in zip(g, g[1:]) for q in range(18)]; add(bm, 'bone', 0, True); [lathe([(.108 - k * .006, 0), (.115 - k * .006, .012), (.108 - k * .006, .024)], 'gold', (0, -.015 + .02 * k, .13 + k * .05), n=24) for k in range(2)]; box((0, .185, .05), (.16, .012, .05), 'gold', .004)
@model
def deco10():
    part('body'); random.seed(9); bm = bmesh.new(); g = []
    for i in range(9): r = .46 * i / 8; g.append([bm.verts.new((r * cos(a) * (1 + .06 * sin(a * 3)), r * sin(a), .26 * (1 - (i / 8) ** 1.6) + .008 * random.random())) for a in [k * pi / 14 for k in range(28)]])
    [bm.faces.new((A[q], A[(q + 1) % 28], B[(q + 1) % 28], B[q])) for A, B in zip(g, g[1:]) for q in range(28)]; add(bm, 'gold', 0, True)
    for k in range(120): a = random.random() * 6.283; r = .50 * random.random() ** .5; z = .26 * (1 - (min(1, r / .46)) ** 1.6) + .008; cyl((r * cos(a), r * sin(a), z), .026, .006, 'gold', (random.uniform(-.6, .6), random.uniform(-.6, .6), 0), n=12, bevel=0)
    lathe([(0, .02), (.05, .03), (.03, .10), (.02, .13), (.07, .20), (.09, .28), (.08, .28), (.06, .21), (0, .16)], 'gold', (.14, .05, .20), (.35, .25, 0), 24); [lathe([(0, .04), (.03, .015), (0, -.03)], 'gem' if k % 2 else 'red', (.2 * cos(k * 1.7), .2 * sin(k * 1.7), .22), n=6) for k in range(5)]
@model
def deco11():
    """A golden sandworm that rises out of its stone."""
    part('body'); lathe([(0, .16), (.24, .16), (.27, .12), (.30, .02), (.30, 0)], 'tomb', n=8); P = [Vector((.10 * sin(t * 5.2), -.10 + .16 * sin(t * 3.0), .10 + .92 * t)) for t in [k / 34 for k in range(35)]]; bm = bmesh.new(); g = []
    for k, p in enumerate(P):
        d = (P[min(34, k + 1)] - P[max(0, k - 1)]).normalized(); x = d.cross(Vector((0, 1, 0))).normalized(); y = d.cross(x); r = .115 * (1 - .28 * k / 34) * (1 + .06 * (k % 2)); g.append([bm.verts.new(p + (x * cos(a) + y * sin(a)) * r) for a in [q * pi / 11 for q in range(22)]])
    e = P[-1]; d = (P[-1] - P[-2]).normalized(); x = d.cross(Vector((0, 1, 0))).normalized(); y = d.cross(x); g.append([bm.verts.new(e + d * .03 + (x * cos(a) + y * sin(a)) * .10) for a in [q * pi / 11 for q in range(22)]]); g.append([bm.verts.new(e - d * .08 + (x * cos(a) + y * sin(a)) * .04) for a in [q * pi / 11 for q in range(22)]])
    [bm.faces.new((A[q], A[(q + 1) % 22], B[(q + 1) % 22], B[q])) for A, B in zip(g, g[1:]) for q in range(22)]; add(bm, 'gold', 0, True)
    for k in range(16): a = k * pi / 8; v = x * cos(a) + y * sin(a); tube(e + d * .02 + v * .082, e + d * .075 + v * .05, .006, 'white', 5)

# ---------------- instruments, held before the body: origin = the middle of the body of the instrument, y forward, neck to the left (-x)
@model
def lyra():
    """A small pear-shaped fiddle, stood on the knee, with its bow."""
    part('body'); hull_ = [(.0, -.15), (.05, -.14), (.085, -.08), (.09, 0), (.07, .08), (.035, .15), (.022, .20)]; bm = bmesh.new()
    g = [[bm.verts.new((w * cos(a), -.055 * (w / .09) * sin(a) * 1.0, z)) for a in [pi * q / 12 for q in range(13)]] for w, z in hull_[1:]]; [bm.faces.new((A[q], A[q + 1], B[q + 1], B[q])) for A, B in zip(g, g[1:]) for q in range(12)]; add(bm, 'wood', 0, True)
    prism([(w, z) for w, z in hull_] + [(-w, z) for w, z in hull_[1:][::-1]], .008, 'rug2', (0, .006, 0), (pi / 2, 0, 0), .002); box((0, -.005, .27), (.045, .03, .16), 'wood', .008); lathe([(0, .02), (.04, .015), (.04, -.015), (0, -.02)], 'wood', (0, -.005, .37), (pi / 2, 0, 0), 18); [tube((x, .012, -.10), (x * .7, .014, .36), .0014, 'steel', 4) for x in (-.012, 0, .012)]; box((0, .014, -.05), (.05, .012, .006), 'bone', .001); [prism([(0, -.02), (.012, 0), (0, .02), (-.004, 0)], .002, 'dark', (s * .045, .0075, -.01), (pi / 2, 0, 0), 0) for s in (-1, 1)]
    part('bow', (0, .05, -.03)); pipe([(-.28 + .56 * t, .05 + .05 * (1 - (2 * t - 1) ** 2), -.03) for t in [k / 16 for k in range(17)]], .005, 'trunk', 6); box((0, .045, -.03), (.54, .003, .008), 'canvas', 0)
@model
def flute():
    """A shepherd's flute of cane."""
    part('body'); lathe([(.010, -.30), (.013, -.30), (.013, .30), (.010, .30)], 'straw', (0, 0, 0), (0, pi / 2, 0), 16); [lathe([(.0135, -.008), (.0150, 0), (.0135, .008)], 'rug', (x, 0, 0), (0, pi / 2, 0), 14) for x in (-.27, -.1, .08, .27)]; [cyl((x, 0, .0125), .0045, .003, 'dark', n=10, bevel=0) for x in (-.22, -.18, -.14, -.05, -.01, .03)]
@model
def defi():
    """A frame drum with jingles."""
    part('body'); pipe([(.19 * cos(a), 0, .19 * sin(a)) for a in [k * pi / 24 for k in range(49)]], .012, 'wood', 8); lathe([(.186, -.028), (.196, -.028), (.196, .028), (.186, .028)], 'wood', (0, 0, 0), (pi / 2, 0, 0), 48); lathe([(0, 0), (.19, 0)], 'canvas', (0, .028, 0), (-pi / 2, 0, 0), 48); [lathe([(0, .003), (.022, .001), (.022, -.001), (0, -.003)], 'gold', (.191 * cos(a) + .0, y, .191 * sin(a)), (pi / 2, 0, 0), 14) for a in [k * pi / 4 + .4 for k in range(8)] for y in (-.010, .004)]
    pipe([(.10 * sin(t) , .030, .10 * cos(t)) for t in [k * pi / 16 for k in range(33)]], .003, 'rug', 5)
@model
def lute():
    """A long-necked lute with a round back."""
    part('body'); prof = [(-.19, .0), (-.18, .07), (-.13, .13), (-.04, .155), (.06, .13), (.14, .08), (.20, .035)]; bm = bmesh.new(); g = [[bm.verts.new((-x, -.16 * (w / .155) * sin(a) * .9, w * cos(a))) for a in [pi * q / 14 for q in range(15)]] for x, w in prof[1:]]; [bm.faces.new((A[q], A[q + 1], B[q + 1], B[q])) for A, B in zip(g, g[1:]) for q in range(14)]; add(bm, 'wood', 0, True)
    prism([(-x, w) for x, w in prof] + [(-x, -w) for x, w in prof[1:][::-1]], .008, 'rug2', (0, .006, 0), (pi / 2, 0, 0), .002); lathe([(.030, 0), (.042, .002), (.030, .004)], 'dark', (-.02, .007, 0), (-pi / 2, 0, 0), 24); cyl((-.02, .0075, 0), .030, .001, 'hole', (pi / 2, 0, 0), n=20, bevel=0); box((-.48, -.004, 0), (.58, .022, .036), 'wood', .006); box((-.82, -.03, 0), (.14, .022, .045), 'dark', .005, (0, 0, -.45)); [tube((.13, .016, y), (-.77, .012, y * .7), .0013, 'steel', 4) for y in (-.012, -.004, .004, .012)]; box((.13, .012, 0), (.012, .010, .08), 'dark', .002); [tube((-.79 - .02 * k, -.02 - .01 * k, s * .02), (-.79 - .02 * k, -.02 - .01 * k, s * .055), .005, 'bone', 6) for k in range(3) for s in (-1, 1)]

if __name__ == '__main__':
    bpy.ops.wm.read_factory_settings(use_empty=True); a = sys.argv[1:]
    for n in a or M: bake(n)
