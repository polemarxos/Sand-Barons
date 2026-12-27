"""All machines, tools and props. python3 models.py [name ...] writes Assets/SandBarons/Resources/Models/<name>.bytes
Coordinates: x right, y forward (the side things come out), z up, metres. Unity gets (x, z, y).
A model is parts (moving pieces, each with its own pivot) of triangles grouped by material; vertex colour r = open sky, g = worn edge."""
import bpy, bmesh, math, random, struct, sys, os
from math import pi, sin, cos
from mathutils import Vector, Matrix, Euler
from mathutils.bvhtree import BVHTree
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../Assets/SandBarons/Resources/Models')
cur = None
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
        b = o.modifiers.new('b', 'BEVEL'); b.width = bevel; b.segments = seg; b.limit_method = 'ANGLE'; b.angle_limit = .6; b.harden_normals = True
    elif smooth:
        e = o.modifiers.new('e', 'EDGE_SPLIT'); e.split_angle = .7
    cur['objs'].append((o, mat)); return o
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
    part('body')
    for s in (-1, 1):
        box((s * .43, 0, .3), (.07, 1.0, .16), 'paint', .012); box((s * .43, 0, .385), (.09, 1.0, .02), 'steel', .004)
        for y in (-.3, .3): box((s * .4, y, .12), (.06, .07, .26), 'dark', .008); box((s * .4, y, .01), (.16, .16, .03), 'steel', .005)
        bolts([(s * .468, y, .3) for y in (-.42, -.14, .14, .42)], .018, rot=(0, pi / 2, 0))
    for k in range(5): cyl((0, -.4 + k * .2, .29), .05, .8, 'steel', (0, pi / 2, 0), n=12, bevel=0)
    box((0, .3, .13), (.76, .035, .035), 'dark', .005)
    part('band'); box((0, 0, .345), (.76, 1.0, .02), 'band', 0)
@model
def splitter():
    part('body'); box((0, 0, .3), (.96, .96, .2), 'paint', .03); feet((-.35, .35), (-.35, .35), .16, .18)
    box((0, 0, .42), (.8, .8, .04), 'dark', .01); frustum((0, 0, .5), (.78, .78), (.5, .5), .28, 'steel', .02); lamp((0, 0, .78))
    for a in range(4): r = (0, 0, a * pi / 2); M4 = Euler(r).to_matrix(); box(M4 @ Vector((0, .47, .45)), (.6, .05, .2), 'rubber', .006, r)
    part('arm', (0, 0, .47)); box((0, .16, .47), (.07, .5, .07), 'glow', .02)
@model
def hopper():
    part('body'); feet((-.78, .78), (-.78, .78), .5, .3)
    for x in (-.78, .78):
        for y in (-.78, .78): box((x, y, .62), (.11, .11, 1.1), 'dark', .012)
    frustum((0, 0, .62), (.5, .5), (1.9, 1.9), .85, 'paint', .02, True); box((0, 0, .5), (.56, .56, .26), 'steel', .02)
    for s in (-1, 1): box((s * .95, 0, 1.5), (.09, 2.0, .09), 'steel', .012); box((0, s * .95, 1.5), (2.0, .09, .09), 'steel', .012)
    for k in range(6): cyl((-.75 + k * .3, 0, 1.44), .018, 1.8, 'steel', (pi / 2, 0, 0), n=8, bevel=0)
    chute(1.0, .3); motor((.45, .35, .5), s=.8); tube((-.78, -.78, .3), (.78, -.78, .95), .025, 'steel'); tube((.78, -.78, .3), (-.78, -.78, .95), .025, 'steel'); panel((-.86, -.2, .95), .3, .4, (0, 0, -pi / 2))
    part('fill', (0, 0, .75)); lathe([(0, .34), (.45, .2), (.82, 0), (0, 0)], 'sand', (0, 0, .75), n=20)
@model
def digger():
    part('body')
    for s in (-1, 1):  # crawler tracks
        pr = [(-1.2 + .3 * cos(t), .3 + .3 * sin(t)) for t in [pi / 2 + pi * k / 8 for k in range(9)]] + [(1.2 + .3 * cos(t), .3 + .3 * sin(t)) for t in [-pi / 2 + pi * k / 8 for k in range(9)]]
        prism(pr, .42, 'rubber', (s * 1.02 - .21, 0, 0), (pi / 2, 0, pi / 2), .02)
        for k in range(12): box((s * 1.02, -1.15 + k * .21, .605), (.46, .1, .03), 'dark', .006)
        for y in (-1.15, -.55, 0, .55, 1.15): cyl((s * 1.24, y, .3), .19, .05, 'steel', (0, pi / 2, 0), n=20)
    box((0, 0, .55), (1.7, 2.0, .3), 'paint', .05); cyl((0, -.1, .76), .62, .16, 'dark', n=36); chute(1.5, .32, .7); box((0, .95, .55), (.7, .8, .3), 'paint', .03)
    part('turret', (0, -.1, .84)); box((0, -.3, 1.2), (1.35, 1.5, .7), 'paint', .07); box((0, -.95, 1.25), (1.3, .5, .85), 'dark', .06)
    for k in range(6): box((0, -1.21, 1.0 + k * .1), (1.0, .03, .045), 'steel', .004)
    hull([(-.62, .1, 1.5), (.05, .1, 1.5), (.05, -.55, 1.5), (-.62, -.55, 1.5), (-.58, -.02, 2.05), (.02, -.02, 2.05), (.02, -.55, 2.05), (-.58, -.55, 2.05)], [(0, 1, 2, 3), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)], 'glass', .03)
    box((-.28, -.28, 2.09), (.72, .66, .06), 'paint', .02); lamp((-.28, -.28, 2.12)); cyl((.4, -.7, 1.85), .055, .55, 'rust', n=14); cyl((.4, -.7, 2.14), .07, .05, 'dark')
    for s in (-1, 1): cyl((s * .5, .47, 1.42), .07, .06, 'lamp', (pi / 2, 0, 0), n=16)
    part('arm', (.3, .35, 1.25))
    for s in (-.13, .13): hull([(.3 + s - .04, .3, 1.1), (.3 + s + .04, .3, 1.1), (.3 + s + .04, .3, 1.42), (.3 + s - .04, .3, 1.42), (.3 + s - .04, 2.5, .72), (.3 + s + .04, 2.5, .72), (.3 + s + .04, 2.5, .92), (.3 + s - .04, 2.5, .92)], [(0, 1, 2, 3), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)], 'paint', .012)
    for k in range(6): tube((.17, .55 + k * .34, 1.22 - k * .07), (.43, .72 + k * .34, 1.18 - k * .07), .022, 'steel')
    tube((.3, .3, 1.75), (.3, 1.5, 1.12), .05, 'steel'); tube((.3, .3, 1.75), (.3, .95, 1.42), .075, 'dark')
    part('wheel', (.3, 2.55, .82)); cyl((.3, 2.55, .82), .46, .12, 'dark', (0, pi / 2, 0), n=28); cyl((.3, 2.55, .82), .12, .34, 'steel', (0, pi / 2, 0))
    for k in range(8):
        a = k * pi / 4; c = Vector((.3, 2.55 + .55 * cos(a), .82 + .55 * sin(a))); box(c, (.36, .2, .22), 'steel', .02, (a, 0, 0)); box(c + Vector((0, .1 * cos(a) - .1 * sin(a), .1 * sin(a) + .1 * cos(a))), (.38, .05, .05), 'rust', .01, (a, 0, 0))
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
    part('body'); lathe([(.95, 0), (.95, .22), (.5, .3), (.34, .34)], 'concrete', n=28); lathe([(.3, .3), (.27, 2), (.16, 8.2)], 'white', n=28); bolts([(.42 * cos(k * pi / 6), .42 * sin(k * pi / 6), .34) for k in range(12)], .03); box((0, -.3, 1.2), (.36, .06, .8), 'dark', .02)
    part('head', (0, 0, 8.3)); lathe([(0, -.95), (.2, -.9), (.27, -.4), (.27, .35), (.18, .5)], 'white', (0, 0, 8.4), (-pi / 2, 0, 0)); lamp((0, -.6, 8.66), 'red', .04)
    part('rotor', (0, .62, 8.4)); lathe([(.2, 0), (.2, .14), (.13, .3), (0, .38)], 'white', (0, .5, 8.4), (-pi / 2, 0, 0))
    for k in range(3):
        a = k * 2 * pi / 3; v = []; n = 10
        for i in range(n + 1):
            t = i / n; r = .15 + 3.3 * t; ch = (.16 + .34 * min(1, t * 6)) * (1 - .78 * t); tw = .6 * (1 - t) + .05
            for (px, py) in ((-.35, 0), (.0, .11), (.65, 0), (.0, -.05)): x = px * ch; y = py * ch; v.append((x * cos(tw) - y * sin(tw), .62 + x * sin(tw) + y * cos(tw), r))
        f = [(i * 4 + j, i * 4 + (j + 1) % 4, i * 4 + 4 + (j + 1) % 4, i * 4 + 4 + j) for i in range(n) for j in range(4)] + [(0, 1, 2, 3), (n * 4, n * 4 + 1, n * 4 + 2, n * 4 + 3)]
        o = hull(v, f, 'white', 0, True); o.data.transform(Matrix.Translation((0, 0, 8.4)) @ Matrix.Rotation(a, 4, 'Y'))
@model
def furnace():
    part('body'); box((0, 0, .14), (2.9, 2.9, .28), 'concrete', .04); box((0, -.2, 1.0), (2.1, 1.9, 1.5), 'rust', .06)
    for z in (.45, 1.0, 1.55): box((0, -.2, z), (2.2, 2.0, .1), 'dark', .015)
    for x in (-1.0, 0, 1.0): box((x, -1.17, 1.0), (.1, .06, 1.4), 'dark', .012); box((x, .77, 1.0), (.1, .06, 1.4), 'dark', .012)
    lathe([(.75, 0), (.68, .5), (.42, .85), (.3, .95), (.27, 1.9), (.33, 1.95), (.33, 2.1), (.24, 2.1), (.24, 1.7)], 'rust', (0, -.3, 1.72)); box((0, .8, .95), (.95, .1, .75), 'dark', .02); box((0, .855, .95), (.72, .03, .5), 'heat', .01)
    for k in range(5): box((-.3 + k * .15, .88, .95), (.035, .04, .54), 'dark', .006)
    hull([(-.45, .86, .75), (.45, .86, .75), (.45, .86, .5), (-.45, .86, .5), (-.3, 1.5, .62), (.3, 1.5, .62), (.3, 1.5, .36), (-.3, 1.5, .36)], [(0, 1, 2, 3), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)], 'paint', .02)
    frustum((0, -1.05, 1.75), (.5, .5), (1.0, .8), .5, 'paint', .02, True); pipe(bend([(1.05, .3, .6), (1.32, .3, .6), (1.32, .3, 1.9), (.5, -.1, 2.3)], .16), .07, 'copper'); pipe(bend([(1.05, -.5, .6), (1.32, -.5, .6), (1.32, -.5, 1.6), (.9, -.5, 1.9)], .16), .07, 'copper')
    cyl((-1.28, .2, .85), .2, 1.1, 'red', n=20, bevel=.04); cyl((-1.28, -.3, .85), .2, 1.1, 'red', n=20, bevel=.04); pipe(bend([(-1.28, .2, 1.4), (-1.28, .2, 1.6), (-.9, .2, 1.6)], .08), .02, 'copper'); panel((-1.12, .95, 1.0), .34, .5, (0, 0, 0)); lamp((.9, .6, 1.75))
@model
def grower():
    part('body'); box((0, 0, .12), (2.9, 3.9, .24), 'concrete', .03); box((0, 0, .45), (2.6, 3.5, .45), 'white', .05); box((0, 0, 2.25), (2.6, 3.5, .3), 'white', .06); chute(2.0, .3)
    for x in (-1.2, 1.2):
        for y in (-1.6, 1.6): box((x, y, 1.35), (.16, .16, 1.6), 'grey', .02)
    for i, (x, y) in enumerate(((-.62, -1), (.62, -1), (-.62, .15), (.62, .15))):
        cyl((x, y, .72), .46, .12, 'steel', n=32); cyl((x, y, 2.06), .46, .12, 'steel', n=32); cyl((x, y, 1.4), .4, 1.26, 'tubeglass', n=32, bevel=0)
    pipe(bend([(1.0, -1.75, .6), (1.0, -1.95, .6), (1.0, -1.95, 2.25), (1.0, -1.7, 2.25)], .1), .06, 'copper'); pipe(bend([(.7, -1.75, .6), (.7, -1.95, .6), (.7, -1.95, 2.25), (.7, -1.7, 2.25)], .1), .06, 'copper')
    box((0, .3, 2.55), (1.2, 1.4, .34), 'grey', .04)
    for x in (-.3, .3): cyl((x, .3, 2.74), .24, .06, 'dark', n=24)
    panel((-.8, 1.8, 1.25), .5, .6); box((0, 1.3, 1.0), (1.2, .5, .7), 'white', .05); lamp((1.1, 1.5, 2.42))
    part('crystals')
    for i, (x, y) in enumerate(((-.62, -1), (.62, -1), (-.62, .15), (.62, .15))): cluster((x, y, .78), .55, 7, 40 + i)
def cluster(at, s, n, seed):
    r = random.Random(seed)
    for k in range(n):
        a = r.random() * 6.28; t = r.random() * .5 * (k > 0); h = s * (1.6 if k == 0 else r.uniform(.6, 1.2)); w = h * r.uniform(.13, .18); d = Vector((sin(t) * cos(a), sin(t) * sin(a), cos(t)))
        b = Vector(at) + Vector((cos(a), sin(a), 0)) * s * .25 * (k > 0); lathe([(0, -.1 * h), (w * .8, 0), (w, h * .72), (0, h)], 'crystal', b, d.to_track_quat('Z', 'Y').to_euler(), n=6)
@model
def sifter():
    part('body'); box((0, 0, .1), (2.8, 2.8, .2), 'concrete', .03); chute(1.5, .3)
    for x in (-1.15, 1.15):
        for y in (-1.1, 1.0): box((x, y, .95), (.13, .13, 1.6), 'paint', .015)
        box((x, -.05, 1.72), (.13, 2.3, .13), 'paint', .015); tube((x, -1.1, .3), (x, 1.0, 1.6), .03, 'steel')
    frustum((0, .4, .3), (.5, .5), (1.7, 1.6), .6, 'steel', .02, True); frustum((0, -1.05, 1.7), (.5, .4), (1.1, .8), .5, 'paint', .02, True); motor((1.15, -1.1, 1.95), (pi / 2, 0, 0)); panel((-1.2, 1.12, 1.1), .34, .45); box((0, 1.05, .55), (.7, .5, .3), 'paint', .03); lamp((-1.15, 1.0, 1.78))
    part('drum', (0, -.05, 1.35)); A = (pi / 2, 0, 0)
    for y in (-1.05, -.35, .35, .95): lathe([(.76, -.045), (.82, -.045), (.82, .045), (.76, .045), (.76, -.045)], 'paint', (0, y, 1.35), A, 36)
    for k in range(30): a = 2 * pi * k / 30; box((.78 * cos(a), -.05, 1.35 + .78 * sin(a)), (.03, 2.0, .06), 'steel', .004, (0, -a, 0))
    for k in range(12): lathe([(.745, -.008), (.765, -.008), (.765, .008), (.745, .008), (.745, -.008)], 'copper', (0, -.95 + k * .165, 1.35), A, 30)
@model
def silo():
    part('body'); cyl((0, 0, .1), 1.42, .2, 'concrete', n=40); lathe([(1.2, .2), (1.2, 3.3), (1.12, 3.42), (.35, 3.95), (.3, 4.05), (0, 4.05)], 'white', n=48)
    for k in range(14): lathe([(1.2, 0), (1.235, .04), (1.2, .08)], 'white', (0, 0, .4 + k * .2), n=48)
    for z in (1.3, 2.7): lathe([(1.24, 0), (1.26, .02), (1.26, .1), (1.24, .12)], 'paint', (0, 0, z), n=48)
    chute(1.5, .3); ladder(-1.32, 0, .2, 3.5); cyl((0, 0, 4.1), .32, .1, 'dark'); rail([(.3 * cos(a) * 3.2, .3 * sin(a) * 3.2, 3.45) for a in [k * pi / 5 for k in range(11)]], .7); lamp((0, 0, 4.15))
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
    part('body'); box((0, .6, .16), (5.8, 4.6, .32), 'concrete', .05); chute(3.0, .3, .8)
    for s in (-1, 1):
        for y in (-1.4, .2, 1.8):  # ribs the worm rests between
            P = [(s * (2.5 - .25 * t * t * 0 - 1.9 * (t ** 3)), y - .9 * (1 - t) * 0, .3 + 3.6 * sin(t * pi / 2)) for t in [k / 10 for k in range(11)]]
            for a, b in zip(P, P[1:]): tube(a, b, .11, 'paint', 12)
            box((s * 2.5, y, .5), (.5, .6, .5), 'dark', .04); lamp((s * .62, y, 3.98))
        tube((s * 2.38, -1.4, 1.6), (s * 2.38, 1.8, 1.6), .06, 'steel'); tube((s * 1.6, -1.4, 3.2), (s * 1.6, 1.8, 3.2), .06, 'steel')
    hull([(-1.9, -2.9, .02), (1.9, -2.9, .02), (1.9, -1.6, .34), (-1.9, -1.6, .34), (-1.9, -2.9, 0), (1.9, -2.9, 0), (1.9, -1.6, 0), (-1.9, -1.6, 0)], [(0, 1, 2, 3), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)], 'steel', .01)
    frustum((0, 1.3, .4), (1.6, 1.0), (3.6, 2.2), 1.0, 'steel', .03, True); box((0, 2.5, .6), (1.4, .9, .6), 'paint', .05); cyl((2.4, 2.45, .95), .32, 1.3, 'spice', n=28); cyl((2.4, 2.45, 1.63), .35, .1, 'steel', n=28); panel((-2.3, 2.5, .9), .5, .7); motor((-1.1, 2.6, 1.0), s=1.2)
    for k in range(5): box((-1.5 + k * .75, -2.2, .2), (.5, .12, .02), 'glow', 0, (.24, 0, 0))
@model
def droneport():
    part('body'); cyl((0, 0, .15), 1.45, .3, 'concrete', n=8, bevel=.04); cyl((0, 0, .34), 1.25, .08, 'dark', n=48); lathe([(.95, 0), (.95, .012), (1.08, .012), (1.08, 0)], 'glow', (0, 0, .375), n=48)
    box((0, 0, .385), (.12, .8, .01), 'white', 0); box((-.3, 0, .385), (.12, .8, .01), 'white', 0); box((.3, 0, .385), (.12, .8, .01), 'white', 0); box((0, 0, .386), (.7, .12, .01), 'white', 0)
    box((-1.15, -1.1, .7), (.5, .5, .9), 'grey', .04); cyl((-1.15, -1.1, 1.9), .025, 1.6, 'steel'); lamp((-1.15, -1.1, 2.7), 'red')
@model
def drone():
    part('body'); box((0, 0, .32), (.6, .9, .22), 'white', .08); box((0, .3, .38), (.34, .3, .16), 'screen', .05); box((0, 0, .06), (.62, .72, .34), 'paint', .03)
    for x in (-1, 1):
        for y in (-1, 1): tube((x * .2, y * .25, .34), (x * .72, y * .72, .42), .04, 'dark', 10); cyl((x * .72, y * .72, .44), .07, .14, 'dark'); lathe([(.40, 0), (.44, 0), (.44, .1), (.4, .1)], 'paint', (x * .72, y * .72, .45), n=28); tube((x * .35, y * .35, .2), (x * .42, y * .42, -.18), .02, 'steel')
    for i, (x, y) in enumerate(((-1, -1), (1, -1), (-1, 1), (1, 1))): part('rotor%d' % i, (x * .72, y * .72, .52)); box((x * .72, y * .72, .52), (.76, .06, .012), 'dark', .003); box((x * .72, y * .72, .52), (.06, .76, .012), 'dark', .003)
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
    cyl((-.5, -.6, 3.3), .03, 2.6, 'steel'); lamp((-.5, -.6, 4.6), 'red'); lathe([(.0, 0), (.3, .05), (.5, .18), (.52, .2), (.3, .07), (0, .02)], 'white', (.45, -.5, 2.5), (.6, .3, 0), n=28); cyl((.45, -.5, 2.3), .03, .5, 'steel'); lamp((.35, 1.3, 1.52), 'lamp', .04)
@model
def lander():
    random.seed(3); part('body'); lathe([(0, 3.9), (.5, 3.8), (1.2, 3.1), (1.75, 1.9), (1.95, 1.2), (1.9, .95), (0, .85)], 'white', n=48); lathe([(1.97, 1.1), (2.02, 1.15), (2.02, 1.35), (1.95, 1.4)], 'rust', n=48); lathe([(.7, .9), (.95, .3), (.9, .3), (.6, .9)], 'dark', n=32)
    for k in range(4):
        a = k * pi / 2 + pi / 4; c, s = cos(a), sin(a); tube((1.5 * c, 1.5 * s, 1.5), (2.7 * c, 2.7 * s, .25), .08, 'steel', 12); tube((1.3 * c, 1.3 * s, .95), (2.7 * c, 2.7 * s, .3), .05, 'dark'); cyl((2.7 * c, 2.7 * s, .12), .42, .1, 'steel', n=24)
    for k in range(3): a = -.7 + k * .7; p = Vector((1.5 * sin(a), 1.5 * cos(a), 2.4)); cyl(p, .3, .16, 'screen', Vector((sin(a), cos(a), .45)).to_track_quat('Z', 'Y').to_euler(), n=24); cyl(p - Vector((sin(a), cos(a), .4)) * .02, .38, .14, 'dark', Vector((sin(a), cos(a), .45)).to_track_quat('Z', 'Y').to_euler(), n=24)
    ladder(0, -1.95, .1, 1.7, .5); box((0, -1.72, 2.05), (.9, .3, 1.15), 'dark', .08, (.35, 0, 0)); cyl((0, 0, 4.4), .025, 1.3, 'steel'); lamp((0, 0, 5.0), 'red')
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
    part('body'); random.seed(8)
    for s in (-1, 1):
        for k in range(6): w = 1.5 - k * .04; box((s * 2.4 + random.uniform(-.05, .05), random.uniform(-.05, .05), -1.4 + k * .92), (w, w * .95, .9), 'stone', .07, (0, 0, random.uniform(-.04, .04)))
    for k in range(7):
        a = pi * (k + .5) / 7
        if k == 4: continue
        box((2.4 * cos(a), 0, 3.95 + 1.9 * sin(a)), (.95, 1.3, 1.15), 'stone', .07, (0, pi / 2 - a, random.uniform(-.03, .03)))
    for k in range(4): box((random.uniform(-1.8, 1.8), random.uniform(1, 2.4), -.6 + .3 * k), (1.0, .8, .7), 'stone', .08, (random.random(), random.random(), random.random()))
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
@model
def suit():
    part('hips', (0, 0, .95)); capsule((-.09, 0, .95), (.09, 0, .95), .15, 'cloth'); lathe([(.19, 0), (.2, .03), (.2, .08), (.19, .1)], 'dark', (0, 0, 1.0), n=24)
    part('chest', (0, 0, 1.08)); capsule((0, 0, 1.18), (0, 0, 1.38), .19, 'cloth', .21, 24); box((0, .17, 1.32), (.3, .1, .24), 'paint', .04); box((0, -.24, 1.3), (.38, .2, .52), 'grey', .06); cyl((-.1, -.37, 1.3), .07, .44, 'paint', n=18, bevel=.03); cyl((.1, -.37, 1.3), .07, .44, 'paint', n=18, bevel=.03); box((.08, .225, 1.34), (.08, .01, .05), 'screen', .004)
    for s in (-1, 1): capsule((s * .2, 0, 1.45), (s * .23, 0, 1.44), .1, 'paint')
    part('head', (0, 0, 1.52)); lathe([(.14, 0), (.17, .02), (.17, .06), (.14, .08)], 'steel', (0, 0, 1.5), n=28); lathe([(.178 * sin(t), .01 - .178 * cos(t) * (1.0 if cos(t) < 0 else .92)) for t in [k * pi / 16 for k in range(17)]], 'white', (0, -.01, 1.7), n=36); lathe([(.142 * sin(t), .062 - .062 * cos(t)) for t in [k * pi / 16 for k in range(9)]], 'visor', (0, .185, 1.7), (pi / 2, 0, 0), n=32)
    for s, n in ((-1, 'L'), (1, 'R')):
        part('arm' + n, (s * .26, 0, 1.44)); capsule((s * .26, 0, 1.42), (s * .3, 0, 1.18), .075, 'cloth', .065); part('fore' + n, (s * .3, 0, 1.16)); capsule((s * .3, 0, 1.15), (s * .3, .02, .94), .065, 'cloth', .055); cyl((s * .3, .02, .95), .065, .05, 'dark', n=18); capsule((s * .3, .03, .87), (s * .3, .04, .83), .055, 'rubber')
        part('leg' + n, (s * .11, 0, .92)); capsule((s * .11, 0, .88), (s * .12, 0, .54), .1, 'cloth', .08); part('shin' + n, (s * .12, 0, .5)); capsule((s * .12, 0, .5), (s * .12, 0, .16), .078, 'cloth', .07); box((s * .12, .06, .52), (.12, .06, .16), 'paint', .03); box((s * .12, .04, .06), (.14, .32, .12), 'rubber', .04); cyl((s * .12, 0, .17), .085, .08, 'dark', n=18)
def glove():
    """right hand closed round a handle running along y at the origin, forearm back and down"""
    capsule((.0, -.055, -.042), (.0, .025, -.042), .034, 'glove', .032)
    for k in range(4): y = -.052 + k * .031; pipe(bend([(.038, y, -.05), (.042, y, .010), (.0, y, .031), (-.030, y, .010), (-.028, y, -.010)], .022, 4), .0125, 'glove', 12)
    pipe(bend([(-.036, -.05, -.05), (-.045, -.01, -.005), (-.02, .03, .032)], .02, 4), .0135, 'glove', 12); box((.004, -.01, -.088), (.07, .1, .02), 'paint', .008); cyl((.01, -.11, -.075), .05, .05, 'dark', (1.1, 0, 0), n=20); capsule((.015, -.13, -.085), (.06, -.42, -.22), .05, 'cloth', .075)
@model
def tool0():  # the tiny spoon, held like a pen of steel
    part('body'); glove(); pipe([(0, -.07, 0), (0, .03, .002), (0, .12, .010), (0, .185, .004)], .0046, 'steel'); bm = bmesh.new(); n = 20; m = 7; g = []
    for j in range(m):
        for i in range(n): t = j / (m - 1); a = 2 * pi * i / n; g.append(bm.verts.new((.023 * t * cos(a) * (1 - .16 * sin(a)), .214 + .032 * t * sin(a), .004 - .011 * (1 - t * t))))
    for j in range(m - 1):
        for i in range(n): a, b, c, d = g[j * n + i], g[j * n + (i + 1) % n], g[j * n + n + (i + 1) % n], g[j * n + n + i]; bm.faces.new((a, b, c, d))
    o = add(bm, 'steel', 0, True); o.modifiers.new('s', 'SOLIDIFY').thickness = .0016
@model
def tool1():
    part('body'); glove(); lathe([(.0, -.085), (.014, -.08), (.017, -.04), (.014, 0), (.017, .04), (.012, .065), (0, .066)], 'wood', (0, 0, 0), (-pi / 2, 0, 0), 18); pipe(bend([(0, .06, 0), (0, .1, 0), (0, .115, -.03), (0, .16, -.035)], .015), .006, 'steel')
    prism([(-.045, 0), (.045, 0), (.05, .03), (.0, .19), (-.05, .03)], .0035, 'steel', (0, .13, -.04), bevel=.001)
@model
def tool2():
    part('body'); glove(); cyl((0, .1, 0), .017, 1.0, 'wood', (pi / 2, 0, 0), n=18); cyl((0, .62, 0), .024, .16, 'steel', (pi / 2, 0, 0), n=18)
    v = []; nx, ny = 8, 10
    for th in (0, .006):
        for j in range(ny + 1):
            for i in range(nx + 1): x = (i / nx - .5); y = j / ny; w = .24 * (1 if y < .5 else max(.1, cos((y - .5) / .5 * pi / 2) ** .65)); v.append((x * w, .66 + y * .32, -.03 + th + .22 * x * x + .05 * (y - .5) ** 2 - .05 * y))
    S = (nx + 1) * (ny + 1); f = []
    for j in range(ny):
        for i in range(nx): q = j * (nx + 1) + i; f += [(q, q + 1, q + nx + 2, q + nx + 1), (S + q, S + q + nx + 1, S + q + nx + 2, S + q + 1)]
    ed = [i for i in range(nx + 1)] + [j * (nx + 1) + nx for j in range(1, ny + 1)] + [ny * (nx + 1) + i for i in range(nx - 1, -1, -1)] + [j * (nx + 1) for j in range(ny - 1, 0, -1)]
    f += [(ed[k], S + ed[k], S + ed[(k + 1) % len(ed)], ed[(k + 1) % len(ed)]) for k in range(len(ed))]; hull(v, f, 'steel', 0, True)
def vac(two):
    part('body'); glove(); box((0, 0, 0), (.032, .13, .04), 'dark', .012); box((0, .02, .075), (.12, .42, .1), 'paint', .03); box((0, -.12, .085), (.14, .16, .13), 'grey', .035); cyl((.0, -.02, .15), .04, .16, 'tubeglass', (pi / 2, 0, 0), n=20)
    for x in ((-.045, .045) if two else (0,)): cyl((x, .36, .07), .036, .32, 'steel', (pi / 2, 0, 0), n=20); lathe([(.036, 0), (.075, .1), (.07, .1), (.03, 0)], 'dark', (x, .5, .07), (-pi / 2, 0, 0), 22); lathe([(.04, 0), (.047, .01), (.04, .02)], 'glow', (x, .42, .07), (-pi / 2, 0, 0), 20)
    pipe(bend([(.03, -.2, .09), (.05, -.3, .08), (.14, -.42, -.05), (.2, -.6, -.25)], .06), .026, 'rubber'); box((-.064, .02, .085), (.01, .09, .04), 'screen', .003)
@model
def tool3(): vac(False)
@model
def tool4(): vac(True)

def wheel(name, at, r, w, mat='rubber'):
    part(name, at); A = (0, pi / 2, 0); x, y, z = at
    lathe([(r * .55, -w / 2), (r * .93, -w / 2), (r, -w * .34), (r, w * .34), (r * .93, w / 2), (r * .55, w / 2), (r * .55, -w / 2)], mat, at, A, 28)
    for k in range(18): a = 2 * pi * k / 18; box((x, y + r * cos(a), z + r * sin(a)), (w * .8, .05, .09), mat, .01, (a, 0, 0))
    s = 1 if x > 0 else -1; lathe([(0, 0), (r * .25, .0), (r * .3, .03), (r * .55, .01), (r * .56, -.05), (0, -.05)], 'steel', (x + s * w * .4, y, z), (0, s * pi / 2, 0), 24); bolts([(x + s * w * .44, y + r * .18 * cos(k * pi / 3), z + r * .18 * sin(k * pi / 3)) for k in range(6)], .015, 'dark', A)
@model
def buggy():
    part('body'); T = lambda *p: pipe(bend(list(p), .14, 5), .042, 'paint', 12)
    box((0, 0, .52), (1.05, 2.5, .1), 'dark', .03); hull([(-.5, .75, .5), (.5, .75, .5), (.5, 1.75, .55), (-.5, 1.75, .55), (-.48, .75, 1.0), (.48, .75, 1.0), (.36, 1.75, .82), (-.36, 1.75, .82)], [(0, 1, 2, 3), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)], 'paint', .05)
    for s in (-1, 1):
        T((s * .56, 1.55, .6), (s * .62, .8, .75), (s * .62, .55, 1.0), (s * .5, .1, 1.95), (s * .5, -.75, 1.95), (s * .6, -1.45, .95), (s * .55, -1.5, .55)); T((s * .62, .75, .72), (s * .66, -.2, .68), (s * .6, -1.2, .72))
        box((s * .3, -.3, .68), (.46, .5, .16), 'cloth', .06); box((s * .3, -.6, 1.0), (.46, .16, .62), 'cloth', .07, (-.2, 0, 0)); cyl((s * .27, 1.72, .8), .1, .1, 'dark', (pi / 2, 0, 0)); cyl((s * .27, 1.78, .8), .08, .02, 'lamp', (pi / 2, 0, 0), bevel=0)
        for y in (1.25, -1.2): tube((s * .45, y - .1, .62), (s * .95, y, .5), .04, 'steel'); tube((s * .45, y + .1, .56), (s * .95, y, .48), .035, 'steel'); tube((s * .5, y - .02, 1.0), (s * .85, y, .56), .055, 'red')
        hull([(s * .72, 1.72, .92), (s * 1.12, 1.72, .92), (s * 1.12, .85, 1.02), (s * .72, .85, 1.02), (s * .72, 1.72, .96), (s * 1.12, 1.72, .96), (s * 1.12, .85, 1.06), (s * .72, .85, 1.06)], [(0, 1, 2, 3), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)], 'paint', .015)
    for y in (.1, -.75): tube((-.5, y, 1.95), (.5, y, 1.95), .042, 'paint', 12)
    tube((-.62, .55, 1.0), (.62, .55, 1.0), .04, 'paint', 12); box((0, .62, .94), (1.0, .16, .2), 'dark', .04); cyl((-.3, .5, 1.05), .16, .025, 'dark', (.9, 0, 0), n=24); tube((-.3, .6, .95), (-.3, .5, 1.05), .02, 'steel')
    box((0, -1.25, .78), (.62, .6, .42), 'dark', .05); motor((0, -1.25, 1.05), s=1.0)
    for s in (-1, 1): pipe(bend([(s * .3, -1.4, .8), (s * .42, -1.75, .85), (s * .42, -1.95, 1.15)], .1), .045, 'steel')
    box((0, -.35, 1.99), (.95, .7, .03), 'paint', .012); [cyl((x, .16, 2.05), .075, .08, 'lamp', (pi / 2, 0, 0), n=16) for x in (-.3, 0, .3)]; cyl((.45, -1.4, 2.0), .012, 1.8, 'steel', n=6, bevel=0); box((.45, -1.55, 2.75), (.01, .34, .2), 'glow', 0)
    for n, x, y in (('w0', -1.02, 1.25), ('w1', 1.02, 1.25), ('w2', -1.02, -1.2), ('w3', 1.02, -1.2)): wheel(n, (x, y, .46), .46, .36)
@model
def dozer():
    part('body')
    for s in (-1, 1):
        pr = [(-1.35 + .42 * cos(t), .44 + .42 * sin(t)) for t in [pi / 2 + pi * k / 8 for k in range(9)]] + [(1.25 + .42 * cos(t), .44 + .42 * sin(t)) for t in [-pi / 2 + pi * k / 8 for k in range(9)]]; prism(pr, .52, 'rubber', (s * 1.08 - .26, 0, 0), (pi / 2, 0, pi / 2), .02)
        for k in range(14): box((s * 1.08, -1.4 + k * .21, .87), (.56, .1, .04), 'dark', .008)
        for y in (-1.35, -.7, -.05, .6, 1.25): cyl((s * 1.35, y, .42), .27 if abs(y) > 1.2 else .2, .06, 'steel', (0, pi / 2, 0), n=22)
        box((s * 1.08, -.05, .98), (.6, 2.5, .05), 'paint', .015)
    box((0, 0, .8), (1.6, 2.9, .6), 'dark', .05); box((0, .85, 1.35), (1.15, 1.5, .75), 'paint', .09); [box((s * .585, .95, 1.35 + k * .11), (.03, .9, .05), 'dark', .004) for s in (-1, 1) for k in range(-2, 3)]; box((0, 1.62, 1.35), (.9, .04, .6), 'dark', .01)
    box((0, -.55, 1.25), (1.5, 1.4, .5), 'paint', .06); hull([(-.68, .05, 1.5), (.68, .05, 1.5), (.68, -1.15, 1.5), (-.68, -1.15, 1.5), (-.62, -.05, 2.5), (.62, -.05, 2.5), (.62, -1.1, 2.5), (-.62, -1.1, 2.5)], [(0, 1, 2, 3), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)], 'glass', .03)
    for x, y in ((-.68, .03), (.68, .03), (-.68, -1.14), (.68, -1.14)): tube((x, y, 1.45), (x * .92, y * .97 - .02, 2.52), .05, 'paint')
    box((0, -.55, 2.57), (1.5, 1.35, .1), 'paint', .04); lamp((0, -.55, 2.62)); cyl((.35, 1.0, 2.05), .07, .8, 'rust', n=16); [cyl((s * .5, .12, 2.62), .09, .1, 'lamp', (pi / 2, 0, 0), n=16) for s in (-1, 1)]; ladder(-1.1, -1.55, .3, 1.2, .4); [tube((s * .45, 1.3, 1.2), (s * .45, 2.1, .75), .06, 'steel') for s in (-1, 1)]
    part('blade', (0, 0, .5)); [box((s * 1.45, .85, .5), (.14, 2.5, .2), 'paint', .03) for s in (-1, 1)]; n = 8; v = []
    for th in (0, .09):
        for k in range(n + 1): a = -.75 + 1.5 * k / n; y = 2.42 - .55 * cos(a) + .55 + th * .4 - (.0); z = .62 + .78 * sin(a); v += [(-1.85, y - .5 + th, z), (1.85, y - .5 + th, z)]
    m = 2 * (n + 1); f = []
    for k in range(n): f += [(k * 2, k * 2 + 1, k * 2 + 3, k * 2 + 2), (m + k * 2, m + k * 2 + 2, m + k * 2 + 3, m + k * 2 + 1), (k * 2, k * 2 + 2, m + k * 2 + 2, m + k * 2), (k * 2 + 1, m + k * 2 + 1, m + k * 2 + 3, k * 2 + 3)]
    f += [(0, m, m + 1, 1), (2 * n, 2 * n + 1, m + 2 * n + 1, m + 2 * n)]; hull(v, f, 'paint', .01, True); box((0, 2.14, .1), (3.7, .2, .07), 'steel', .01, (.5, 0, 0)); [box((x, 1.98, .62), (.08, .14, 1.0), 'dark', .015) for x in (-1.2, -.4, .4, 1.2)]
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
def sonic():
    part('body'); box((0, 0, .1), (1.9, 1.9, .2), 'concrete', .03)
    for k in range(3): a = k * 2 * pi / 3 + pi / 2; tube((.85 * cos(a), .85 * sin(a), .15), (.16 * cos(a), .16 * sin(a), 4.6), .06, 'steel', 12)
    for z in (1.4, 2.7): r = .85 - (z - .15) / 4.45 * .69; P = [(r * cos(k * 2 * pi / 3 + pi / 2), r * sin(k * 2 * pi / 3 + pi / 2), z) for k in range(4)]; [tube(a, b, .035, 'steel') for a, b in zip(P, P[1:])]
    lathe([(.3, 4.5), (.34, 4.6), (.34, 4.9), (.12, 5.0), (.1, 6.2), (0, 6.25)], 'dark', n=28); panel((0, -.8, .8), .36, .5)
    part('rings', (0, 0, 5.1)); [lathe([(r - .05, z - .04), (r, z - .05), (r + .04, z), (r, z + .05), (r - .05, z + .04), (r - .05, z - .04)], 'paint' if k % 2 else 'glow', n=40) for k, (r, z) in enumerate(((.62, 5.1), (.5, 5.4), (.38, 5.7), (.27, 5.98)))]; [tube((.1 * cos(a), .1 * sin(a), 5.1 + k * .29), ((.6 - k * .12) * cos(a), (.6 - k * .12) * sin(a), 5.1 + k * .29), .018, 'steel') for k in range(4) for a in (0, pi / 2, pi, 3 * pi / 2)]
@model
def intake():
    part('body'); box((0, 0, .02), (3.0, 3.0, .3), 'concrete', .04); chute(1.5, .3)
    for s in (-1, 1): box((s * 1.36, 0, .24), (.2, 2.9, .16), 'paint', .03); box((0, s * 1.36, .24), (2.9, .2, .16), 'paint', .03)
    box((0, 0, .19), (2.5, 2.5, .03), 'dark', 0); [box((-1.15 + k * .23, 0, .25), (.05, 2.5, .1), 'steel', .01) for k in range(11)]; [cyl((0, -1.0 + k * .5, .24), .02, 2.5, 'steel', (0, pi / 2, 0), n=8, bevel=0) for k in range(5)]; box((1.2, 1.1, .75), (.3, .3, .9), 'grey', .04); lamp((1.2, 1.1, 1.2))
@model
def polisher():
    part('body'); box((0, 0, .1), (2.9, 2.9, .2), 'concrete', .03); box((0, -.1, .62), (2.3, 2.1, .9), 'white', .06); box((0, -.1, 1.1), (2.4, 2.2, .08), 'dark', .02); chute(1.5, .3); pipe(bend([(-1.0, .9, .6), (-1.0, .9, 2.35), (0, 0, 2.35), (0, 0, 2.1)], .2), .08, 'paint'); panel((1.0, 1.0, 1.0), .4, .6); frustum((0, -1.1, 1.1), (.6, .4), (1.2, .7), .4, 'paint', .02, True); lamp((-1.0, .9, 2.42))
    lathe([(.98, 0), (1.02, 0), (1.02, .1), (.98, .1), (.98, 0)], 'steel', (0, 0, 1.14), n=48)
    part('disc', (0, 0, 1.2)); cyl((0, 0, 1.2), .93, .05, 'mirror', n=56); cyl((0, 0, 1.24), .1, .06, 'paint', n=20)
    part('pads', (0, 0, 1.7)); cyl((0, 0, 1.95), .09, .5, 'steel'); box((0, 0, 1.7), (1.4, .12, .1), 'paint', .02); [(cyl((s * .55, 0, 1.5), .05, .35, 'steel'), cyl((s * .55, 0, 1.31), .24, .1, 'cloth', n=28, bevel=.02)) for s in (-1, 1)]
@model
def chipfab():
    part('body'); box((0, 0, .1), (3.9, 2.9, .2), 'concrete', .03); box((0, -.1, 1.2), (3.6, 2.4, 2.0), 'white', .1); box((0, -.1, .4), (3.66, 2.46, .3), 'dark', .03); chute(1.5, .3); box((0, 1.12, 1.45), (2.6, .05, .8), 'cleanglow', .01); [box((-1.3 + k * .65, 1.15, 1.45), (.05, .04, .84), 'white', .008) for k in range(5)]
    for x in (-1.1, 0, 1.1): cyl((x, -.3, 2.35), .36, .3, 'grey', n=32); cyl((x, -.3, 2.52), .3, .04, 'dark', n=28)
    pipe(bend([(1.84, -.8, .5), (2.0, -.8, .5), (2.0, -.8, 2.5), (1.2, -.8, 2.5), (1.2, -.8, 2.2)], .15), .08, 'copper'); pipe(bend([(-1.84, -.5, .6), (-1.98, -.5, .6), (-1.98, -.5, 2.45), (-1.2, -.9, 2.45), (-1.2, -.9, 2.2)], .15), .06, 'copper'); panel((1.5, 1.2, .95), .4, .6); lamp((1.6, .9, 2.2), 'cleanglow'); box((-1.4, -.9, 2.5), (.5, .5, .6), 'paint', .05)
@model
def rocketworks():
    part('body'); box((0, 0, .1), (3.9, 3.9, .2), 'concrete', .04); chute(2.0, .3, .8)
    for s in (-1, 1):
        for y in (-1.6, 1.4): box((s * 1.7, y, 2.0), (.22, .22, 3.7), 'dark', .03); box((s * 1.7, y, .3), (.5, .5, .25), 'steel', .03)
        box((s * 1.7, -.1, 3.8), (.26, 3.5, .3), 'paint', .03); tube((s * 1.7, -1.6, .5), (s * 1.7, 1.4, 3.6), .05, 'steel'); tube((s * 1.7, 1.4, .5), (s * 1.7, -1.6, 3.6), .05, 'steel')
    cyl((0, -.3, .42), 1.05, .45, 'steel', n=48); cyl((0, -.3, .68), .8, .08, 'dark', n=40); panel((1.15, 1.6, 1.0), .5, .7); [lamp((s * 1.7, 1.4, 3.95)) for s in (-1, 1)]; box((-1.1, 1.5, .6), (.9, .7, .8), 'paint', .05)
    part('piece', (0, -.3, .75)); rocket_stage((0, -.3, .75), .72, 1.7)
    part('crane', (0, 0, 3.8)); box((0, -.3, 3.92), (3.5, .34, .26), 'paint', .03); box((0, -.3, 3.65), (.5, .5, .3), 'dark', .04); tube((0, -.3, 3.5), (0, -.3, 2.9), .03, 'steel'); box((0, -.3, 2.85), (.7, .12, .12), 'steel', .02)
def rocket_stage(at, r, h):
    x, y, z = at; lathe([(r, 0), (r, h)], 'white', at, n=48); [lathe([(r - .02, k), (r + .025, k), (r + .025, k + .1), (r - .02, k + .1)], 'paint', at, n=48) for k in (.05, h - .15)]; cyl((x, y, z + h - .02), r * .97, .04, 'dark', n=40); [box((x + (r + .02) * cos(a), y + (r + .02) * sin(a), z + h / 2), (.06, .1, h * .6), 'grey', .015, (0, 0, a)) for a in (0, pi)]
@model
def launchpad():
    part('body'); prism([(2.98 * cos(a + pi / 8) * 1.05, 2.98 * sin(a + pi / 8) * 1.05) for a in [k * pi / 4 for k in range(8)]], .45, 'concrete', bevel=.06); cyl((0, 0, .5), 1.5, .12, 'dark', n=48); lathe([(1.9, .45), (1.9, .47), (2.05, .47), (2.05, .45)], 'glow', n=56)
    for k in range(4): a = k * pi / 2 + pi / 4; tube((1.6 * cos(a), 1.6 * sin(a), .45), (.95 * cos(a), .95 * sin(a), 1.25), .1, 'steel', 12)
    for x in (-.35, .35):
        for y in (-2.7, -2.1): box((x, y, 5.0), (.1, .1, 9.2), 'paint', .012)
    for k in range(9):
        z = .9 + k * 1.05; [tube((sx * .35, -2.7, z), (-sx * .35, -2.1, z + 1.0), .03, 'paint') for sx in (-1, 1)]; [tube((-.35, y, z), (.35, y, z), .03, 'paint') for y in (-2.7, -2.1)]; [tube((x, -2.7, z), (x, -2.1, z), .03, 'paint') for x in (-.35, .35)]
    [box((0, -1.5, z), (.3, 1.3, .2), 'dark', .03) for z in (4.2, 7.4)]; lamp((0, -2.4, 9.6), 'red', .09); [lamp((2.6 * cos(a), 2.6 * sin(a), .45)) for a in [k * pi / 4 + .2 for k in range(8)]]; panel((2.2, -1.6, 1.0), .6, .8)
@model
def rocket():
    part('body'); rocket_stage((0, 0, 1.3), .8, 2.4); rocket_stage((0, 0, 3.7), .8, 2.4); lathe([(.8, 6.1), (.78, 6.6), (.66, 7.4), (.42, 8.2), (.15, 8.75), (0, 8.85)], 'paint', n=48); lathe([(.3, 1.3), (.35, 1.1), (.62, .62), (.58, .62), (.3, 1.15)], 'dark', n=36); [lathe([(0, 0), (.16, 0), (.2, .02), (.2, .05), (.15, .06), (0, .06)], 'screen', (0, .78, z), (-pi / 2, 0, 0), 24) for z in (5.4, 6.4)]
    for k in range(4): a = k * pi / 2 + pi / 4; o = hull([(.75, -.05, 1.3), (1.55, -.03, .75), (1.55, -.03, 1.5), (.78, -.05, 3.0), (.75, .05, 1.3), (1.55, .03, .75), (1.55, .03, 1.5), (.78, .05, 3.0)], [(0, 1, 2, 3), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)], 'red', .015); o.data.transform(Matrix.Rotation(a, 4, 'Z'))
@model
def massdriver():
    part('body'); box((0, 0, .15), (3.9, 3.9, .3), 'concrete', .05); cyl((0, 0, .45), 1.5, .35, 'dark', n=48); [box((s * 1.6, -1.5, .8), (.6, .7, 1.0), 'white', .06) for s in (-1, 1)]; panel((-1.55, 1.4, .85), .5, .7); [pipe(bend([(s * 1.6, -1.2, 1.1), (s * 1.6, -.3, 1.1), (s * .8, 0, .7)], .3), .09, 'copper') for s in (-1, 1)]
    part('gun', (0, 0, .7)); [box((s * .72, 0, 1.3), (.24, 1.3, 1.4), 'paint', .05) for s in (-1, 1)]; R = (-.95, 0, 0); D = Vector((0, sin(.95), cos(.95))); D = Vector((0, .58, .81)); c = Vector((0, -.6, .9))
    for s in (-1, 1): tube(c + Vector((s * .22, 0, 0)), c + D * 6.2 + Vector((s * .22, 0, 0)), .1, 'steel', 14)
    for k in range(8): q = c + D * (.7 + k * .72); lathe([(.4, -.13), (.55, -.13), (.55, .13), (.4, .13), (.4, -.13)], 'paint' if k % 2 else 'dark', q, D.to_track_quat('Z', 'Y').to_euler(), 32); lathe([(.555, -.03), (.57, -.03), (.57, .03), (.555, .03)], 'glow', q, D.to_track_quat('Z', 'Y').to_euler(), 32)
    box(c + D * .1, (.9, .8, .8), 'dark', .08, (-.62, 0, 0))
def wall_house(w, d, h, seed, tower=False):
    r = random.Random(seed); t = .32
    for sx in (-1, 1): box((sx * (w / 2 - t / 2), 0, h / 2), (t, d, h), 'stone', .06)
    box((0, -d / 2 + t / 2, h / 2), (w, t, h), 'stone', .06); [box((s * (w / 4 + .28), d / 2 - t / 2, h / 2), (w / 2 - .56, t, h), 'stone', .06) for s in (-1, 1)]; box((0, d / 2 - t / 2, h - .45), (1.2, t, .9), 'stone', .05); box((0, d / 2 - t / 2 + .02, 1.05), (1.1, .1, 2.1), 'dark', .02); box((0, d / 2 - .1, 2.2), (1.5, .4, .22), 'stone', .04)
    for sx in (-1, 1):
        for y in (-.9, .7): box((sx * (w / 2 + .005), y, h * .6), (.05, .55, .75), 'dark', .01); box((sx * (w / 2 + .03), y, h * .6 - .43), (.14, .75, .1), 'stone', .02)
@model
def city_house():
    part('body'); wall_house(3.8, 3.8, 2.75, 1); box((0, 0, 2.8), (4.1, 4.1, .24), 'stone', .06); [box((s * 1.95, 0, 3.05), (.2, 4.1, .4), 'stone', .05) for s in (-1, 1)]; [box((0, s * 1.95, 3.05), (4.1, .2, .4), 'stone', .05) for s in (-1, 1)]; [cyl((-1.4 + k * .56, 0, 2.6), .07, 4.5, 'wood', (pi / 2, 0, 0), n=10, bevel=0) for k in range(6)]
@model
def city_tower():
    part('body'); lathe([(1.75, 0), (1.55, 2), (1.42, 5.6), (1.62, 5.75), (1.62, 6.1), (1.35, 6.15)], 'stone', n=20); [box((1.5 * cos(a), 1.5 * sin(a), 6.35), (.34, .5, .5), 'stone', .05, (0, 0, a)) for a in [k * pi / 4 for k in range(8)]]; cyl((0, 0, 6.1), 1.4, .1, 'stone', n=20); lathe([(.9, 6.1), (.95, 6.5), (.7, 7.1), (.3, 7.4), (0, 7.5)], 'gold', n=28); [box((1.5 * cos(a) , 1.5 * sin(a), z), (.3, .4, .9), 'dark', .02, (0, 0, a)) for a, z in ((pi / 2, 1.0), (.3, 3.0), (2.4, 4.4), (4.2, 3.4))]
@model
def city_dome():
    part('body'); cyl((0, 0, 1.1), 3.1, 2.2, 'stone', n=24, bevel=.06); lathe([(3.25, 2.1), (3.3, 2.2), (3.3, 2.4), (3.0, 2.45)], 'stone', n=36); lathe([(2.5 * cos(t), 2.4 + 2.1 * sin(t)) for t in [k * pi / 24 for k in range(13)]], 'copperold', n=40); lathe([(.12, 4.4), (.16, 4.6), (.04, 4.75), (.02, 5.3), (0, 5.3)], 'gold', n=20)
    for k in range(8): a = k * pi / 4 + pi / 8; cyl((3.15 * cos(a), 3.15 * sin(a), 1.1), .2, 2.2, 'stone', n=16)
    box((0, 3.05, 1.0), (1.3, .3, 2.0), 'dark', .03)
@model
def spire(): part('body'); cluster((0, 0, -.6), 2.6, 11, 9)
@model
def fulgurite():
    part('body'); r = random.Random(5)
    for k in range(6):
        a = r.random() * 6.28; p = [Vector((cos(a) * .3, sin(a) * .3, -.4))]
        for j in range(5): p.append(p[-1] + Vector((cos(a) * r.uniform(.05, .4), sin(a) * r.uniform(.05, .4), r.uniform(.25, .55)))); a += r.uniform(-.7, .7)
        pipe([tuple(q) for q in p], r.uniform(.05, .11), 'glassdark', 8)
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
def bake(name):
    global parts
    for o in list(bpy.data.objects): bpy.data.objects.remove(o)
    for m in list(bpy.data.meshes): bpy.data.meshes.remove(m)
    parts = []; random.seed(1); M[name](); dg = bpy.context.evaluated_depsgraph_get(); allv, allf, data = [], [], []
    for p in parts:
        mats = {}
        for o, mat in p['objs']:
            e = o.evaluated_get(dg); me = e.to_mesh(); me.calc_loop_triangles(); W = o.matrix_world; off = len(allv); allv += [W @ v.co for v in me.vertices]
            conv = [0.] * len(me.vertices); cnt = [0] * len(me.vertices)
            for ed in me.edges:
                a, b = ed.vertices; d = me.vertices[b].co - me.vertices[a].co; L = d.length
                if L < 1e-6: continue
                d /= L; conv[a] -= me.vertices[a].normal.dot(d); conv[b] += me.vertices[b].normal.dot(d); cnt[a] += 1; cnt[b] += 1
            cn = me.corner_normals
            for t in me.loop_triangles: allf.append([off + i for i in t.vertices]); mats.setdefault(mat, []).append([(W @ me.vertices[me.loops[l].vertex_index].co, cn[l].vector.copy(), max(0, min(1, conv[me.loops[l].vertex_index] / max(1, cnt[me.loops[l].vertex_index]) * 1.9 - .25))) for l in t.loops])
            e.to_mesh_clear()
        data.append((p, mats))
    bvh = BVHTree.FromPolygons(allv, allf); dirs = []
    for k in range(20): z = (k + .5) / 20; r = math.sqrt(1 - z * z); a = k * 2.39996; dirs.append(Vector((r * cos(a), r * sin(a), z)))
    grounded = not name.startswith(('tool', 'suit', 'drone', 'find', 'hat', 'buggy', 'dozer', 'rocket')) or name in ('droneport', 'rocketworks'); cache = {}
    def ao(p, n):
        k = (round(p.x, 3), round(p.y, 3), round(p.z, 3), round(n.x, 1), round(n.y, 1), round(n.z, 1))
        if k in cache: return cache[k]
        q = n.to_track_quat('Z', 'Y'); s = 0; R = .25 if name.startswith(('tool', 'hat')) else 1.3; w = 0
        for d in dirs:
            v = q @ d; w += d.z; h = bvh.ray_cast(p + n * .004, v, R)
            if h[0] is None and not (grounded and v.z < 0 and (p.z / -v.z) < R): s += d.z
            elif h[0] is not None: s += d.z * (h[3] / R) ** 1.5
        cache[k] = s / w; return cache[k]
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
if __name__ == '__main__':
    bpy.ops.wm.read_factory_settings(use_empty=True); a = sys.argv[1:]
    for n in a or M: bake(n)
