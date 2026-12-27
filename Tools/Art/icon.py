"""Icon ideas. python3 icon.py 1|2|3|4 out.png size samples"""
import sys, math, random, bpy, preview as P
from math import pi, sin, cos
from mathutils import Vector, noise
P.VIEW = ('Filmic', 'High Contrast'); k, out, size, smp = int(sys.argv[1]), sys.argv[2], int(sys.argv[3]), int(sys.argv[4]); random.seed(2)
import models as M
bpy.ops.wm.read_factory_settings(use_empty=True); S = bpy.context.scene
def mat(h, r=.5, m=0, e=0, h2=None, sc=4, bump=0):
    a = bpy.data.materials.new('m'); a.use_nodes = True; N, L = a.node_tree.nodes, a.node_tree.links; b = N['Principled BSDF']; b.inputs['Base Color'].default_value = P.lin(h); b.inputs['Roughness'].default_value = r; b.inputs['Metallic'].default_value = m
    if e: b.inputs['Emission Color'].default_value = P.lin(h); b.inputs['Emission Strength'].default_value = e
    if h2 or bump:
        g = N.new('ShaderNodeNewGeometry'); n = N.new('ShaderNodeTexNoise'); n.inputs['Scale'].default_value = sc; n.inputs['Detail'].default_value = 9; L.new(g.outputs['Position'], n.inputs['Vector'])
        if h2: c = N.new('ShaderNodeValToRGB'); c.color_ramp.elements[0].color = P.lin(h); c.color_ramp.elements[1].color = P.lin(h2); c.color_ramp.elements[0].position = .38; c.color_ramp.elements[1].position = .64; L.new(n.outputs[0], c.inputs[0]); L.new(c.outputs[0], b.inputs['Base Color'])
        if bump: u = N.new('ShaderNodeBump'); u.inputs['Strength'].default_value = bump; u.inputs['Distance'].default_value = .05; L.new(n.outputs[0], u.inputs['Height']); L.new(u.outputs[0], b.inputs['Normal'])
    return a
SAND = mat('f0b05a', .95, 0, 0, 'dc8f3c', 5, .5); HIDE = mat('9a6440', .7, 0, 0, '63391f', 2.2, .7); GUM = mat('d23a26', .35, 0, 0, '9c1c12', 5, .3); BONE = mat('f5e6c3', .4); STEEL = mat('e4e7ea', .12, 1); GOLD = mat('f3b32e', .2, 1); DARK = mat('140504', .8); CR = mat('38c4ff', .06, 0, 1.4); PAINT = mat('f08c17', .4, 0, 0, 'd97408', 5, .1)
def mesh(v, f, m, smooth=True):
    me = bpy.data.meshes.new('x'); me.from_pydata(v, [], f); me.update(); o = bpy.data.objects.new('x', me); S.collection.objects.link(o); me.materials.append(m)
    if smooth: me.shade_smooth()
    return o
def tube(path, rad, m, n=48, fix=None):
    v, f = [], []
    for i, p in enumerate(path):
        d = fix or (path[min(i + 1, len(path) - 1)] - path[max(i - 1, 0)]).normalized(); x = d.cross(Vector((0, 1, .01))).normalized(); y = d.cross(x)
        for j in range(n): a = 2 * pi * j / n; v.append(p + (x * cos(a) + y * sin(a)) * rad[i])
    for i in range(len(path) - 1):
        for j in range(n): q = (j + 1) % n; f.append((i * n + j, i * n + q, i * n + n + q, i * n + n + j))
    return mesh(v, f, m)
def dune(fn, m=SAND, ext=9, n=220):
    v = [((i / n - .5) * 2 * ext, (j / n - .35) * 2 * ext, 0) for j in range(n + 1) for i in range(n + 1)]; v = [(x, y, fn(x, y)) for x, y, _ in v]; return mesh(v, [(j * (n + 1) + i, j * (n + 1) + i + 1, (j + 1) * (n + 1) + i + 1, (j + 1) * (n + 1) + i) for j in range(n) for i in range(n)], m)
def worm(path, r, open_=1.0):
    """tube with rings, a round mouth at the end of the path"""
    d0 = (path[-1] - path[-2]).normalized(); path = path + [path[-1] + d0 * r * 1.6 * i / 12 for i in range(1, 13)]; N = len(path); rad = [r * (.96 + .07 * abs(sin(i * .55))) * min(1, .55 + i / N * .8) for i in range(N)]; d = (path[-1] - path[-2]).normalized(); tube(path, rad, HIDE); R = rad[-1]; e = path[-1]
    lip = [e + d * t for t in (0, .06 * r, .14 * r, .17 * r, .12 * r)]; tube(lip, [R, R * 1.09, R * 1.08, R * .98, R * .9], HIDE, 48, d); inn = [e + d * (.12 - t) * r for t in (0, .25, .55, .95, 1.4)]; tube(inn, [R * .9, R * .8, R * .62, R * .42, R * .2], GUM, 48, d); c = tube([e - d * 1.3 * r, e - d * 1.31 * r], [R * .3, .001], DARK)
    x = d.cross(Vector((0, 0, 1))).normalized(); y = d.cross(x)
    for ring, (n, rr, dep, L) in enumerate(((16, .93, .1, .5), (13, .72, -.3, .36), (9, .5, -.68, .24))):
        for j in range(n): a = 2 * pi * (j + ring * .5) / n; q = x * cos(a) + y * sin(a); b = e + d * dep * r + q * R * rr; t = (d * .55 - q).normalized(); pts = [b + t * L * r * s + d * .1 * r * sin(s * pi) for s in (0, .3, .6, .85, 1)]; tube(pts, [.075 * r, .068 * r, .048 * r, .024 * r, .002], BONE, 12)
def spoon(M4, s=1, m=STEEL):
    L = [Vector((0, y, .10 * sin((y + 3.2) / 3.2 * pi) * .8 + (.0 if y < -.3 else .0))) for y in [-3.2 + 3.2 * i / 20 for i in range(21)]]; v, f = [], []; n = 16
    for i, p in enumerate(L):
        t = i / 20; w = .20 - .11 * sin(min(1, t * 1.25) * pi / 2) if t < .8 else .09 + .02 * (t - .8) / .2; h = .045 + .02 * t
        if i == 0: w *= .55
        for j in range(n): a = 2 * pi * j / n; v.append(p + Vector((cos(a) * w, 0, sin(a) * h)))
    for i in range(20):
        for j in range(n): q = (j + 1) % n; f.append((i * n + j, i * n + q, i * n + n + q, i * n + n + j))
    f.append(tuple(range(n))); a = mesh(v, f, m); v, f = [], []; nr, na = 14, 48
    for i in range(nr + 1):
        for j in range(na): t = i / nr; a_ = 2 * pi * j / na; wy = 1.0 + .10 * -sin(a_); v.append((t * .68 * cos(a_) * (1 - .10 * sin(a_)), .92 + t * .96 * sin(a_), -.42 * (1 - t ** 2.4) + .02 + .06 * (1 - t) * 0))
    for i in range(nr):
        for j in range(na): q = (j + 1) % na; f.append((i * na + j, i * na + q, i * na + na + q, i * na + na + j))
    b = mesh(v, f, m); so = b.modifiers.new('s', 'SOLIDIFY'); so.thickness = .05; so.offset = -1
    for o in (a, b): o.matrix_world = M4
def grains(c, r, n, up=1.0, s=.05):
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=2, radius=1); b = bpy.context.object; b.data.materials.append(SAND); me = b.data
    for q in me.vertices: q.co *= 1 + .45 * noise.noise(q.co * 1.7)
    me.shade_smooth(); bpy.data.objects.remove(b)
    for _ in range(n): a = random.random() * 2 * pi; q = random.random() ** .5 * r; o = bpy.data.objects.new('g', me); S.collection.objects.link(o); o.location = Vector(c) + Vector((q * cos(a), q * sin(a) * .6, random.random() ** 1.6 * up)); t = s * random.uniform(.12, 1.0) ** 1.5; o.rotation_euler = (random.random() * 6, random.random() * 6, 0); o.scale = (t, t * .8, t * .9)
def lump(c, r, m=SAND, h=.6, seed=0):
    v, f = [], []; n, R = 60, 24
    for i in range(R + 1):
        for j in range(n): t = i / R; a = 2 * pi * j / n; z = h * cos(t * pi / 2) ** 1.25; w = 1 + .06 * noise.noise(Vector((cos(a) * 2, sin(a) * 2, t * 3 + seed))); v.append((c[0] + r[0] * t * cos(a) * w, c[1] + r[1] * t * sin(a) * w, c[2] + z + .03 * noise.noise(Vector((t * cos(a) * 7, t * sin(a) * 7, seed)))))
    for i in range(R):
        for j in range(n): q = (j + 1) % n; f.append((i * n + j, i * n + q, i * n + n + q, i * n + n + j))
    return mesh(v, f, m)
def crown(at, R, s=1, tilt=(0, 0, 0)):
    v, f = [], []; n = 120
    for i in range(n):
        a = 2 * pi * i / n; tr = abs(((i / n * 5) % 1) * 2 - 1); h = .34 + .62 * (1 - tr) ** 1.0
        for (r, z) in ((R, 0), (R * (1 + .10 * h), h * R * 1.05), (R * (1 + .10 * h) - .05 * R, h * R * 1.05), (R * .93, 0)): v.append((r * cos(a), r * sin(a), z))
    for i in range(n): j = (i + 1) % n; f += [(i * 4 + t, j * 4 + t, j * 4 + (t + 1) % 4, i * 4 + (t + 1) % 4) for t in range(4)]
    o = [mesh(v, f, GOLD, False)]
    for i in range(5): a = 2 * pi * (i + .5) / 5; bpy.ops.mesh.primitive_uv_sphere_add(radius=.11 * R, location=(R * 1.1 * cos(a), R * 1.1 * sin(a), 1.06 * R)); q = bpy.context.object; q.data.shade_smooth(); q.data.materials.append(CR); o.append(q)
    for z in (.06, .27): bpy.ops.mesh.primitive_torus_add(major_radius=R * (1.0 + .1 * z), minor_radius=.035 * R, major_segments=90, location=(0, 0, z * R)); q = bpy.context.object; q.data.shade_smooth(); q.data.materials.append(GOLD); o.append(q)
    e = bpy.data.objects.new('e', None); S.collection.objects.link(e)
    for q in o: q.parent = e
    e.location = at; e.rotation_euler = tilt; e.scale = (s, s, s)
def light(at, e, sz, col=(1, 1, 1), to=(0, 0, 0)):
    d = bpy.data.lights.new('a', 'AREA'); d.energy = e; d.size = sz; d.color = col; o = bpy.data.objects.new('a', d); S.collection.objects.link(o); o.location = at; o.rotation_euler = (Vector(to) - Vector(at)).to_track_quat('-Z', 'Y').to_euler()
def sky(a, b, st=.9):
    w = bpy.data.worlds.new('w'); S.world = w; w.use_nodes = True; N, L = w.node_tree.nodes, w.node_tree.links; t = N.new('ShaderNodeTexCoord'); s = N.new('ShaderNodeSeparateXYZ'); r = N.new('ShaderNodeValToRGB'); m = N.new('ShaderNodeMapRange'); m.inputs[1].default_value = -.05; m.inputs[2].default_value = .26; r.color_ramp.elements[0].color = P.lin(a); r.color_ramp.elements[1].color = P.lin(b); L.new(t.outputs['Generated'], s.inputs[0]); L.new(s.outputs[2], m.inputs[0]); L.new(m.outputs[0], r.inputs[0]); L.new(r.outputs[0], N['Background'].inputs[0]); N['Background'].inputs[1].default_value = st
from mathutils import Matrix, Euler
rip = lambda x, y: .035 * sin(x * 7 + sin(y * 2.2) * 1.2 + y * 3)
if k == 1:    # the worm rises from the sand, mouth to us
    p = [Vector((1.5 - 1.5 * sin(t * pi / 2) ** 1.0 * 1.0, 3.9 - 3.0 * t ** 1.6, -1.9 + 4.3 * sin(min(1, t * 1.12) * pi / 2) - .55 * max(0, t - .7) / .3)) for t in [i / 40 for i in range(41)]]; worm(p, 1.28); dune(lambda x, y: -.9 + rip(x, y) + .75 * math.exp(-((x - 1.0) ** 2 + (y - 1.6) ** 2) / 3.2)); grains((.9, .6, -.5), 2.6, 420, 1.9, .13); sky('ffc069', '1b86c4'); light((-5, -6, 6), 1500, 3, (1, .9, .75), (0, 0, 1)); light((5, 2, 5), 900, 3, (1, .6, .3), (0, 0, 1)); P.shoot((-.3, -9.4, 1.9), (.05, 0, 1.12), 62, out, size, size, smp)
elif k == 2:  # spoon heaped with sand, a tiny crown on it
    Mt = Matrix.Translation((.15, 0, .3)) @ Euler((.42, 0, .62)).to_matrix().to_4x4(); spoon(Mt); c = Mt @ Vector((0, .92, -.12)); lump(c, (.64, .84), h=.85, seed=3); crown(c + Vector((0, 0, .62)), .42, tilt=(.12, .10, .3)); grains(c + Vector((0, -.2, -1.2)), .9, 160, 1.3, .08); dune(lambda x, y: -1.9 + rip(x, y) + .5 * sin(x * .5 + y * .4), ext=14); sky('ffc874', '1a86bf'); light((-4, -5, 6), 900, 2.4, (1, .93, .8), (0, 0, .8)); light((5, -1, 4), 600, 3, (1, .65, .35), (0, 0, .8)); P.shoot((0, -7.4, 2.7), (-.02, 0, .52), 66, out, size, size, smp)
elif k == 3:  # crowned worm, close
    p = [Vector((.0, 5.4 - 3.7 * t, -2.0 + 3.05 * sin(t * pi / 2))) for t in [i / 40 for i in range(41)]]; worm(p, 1.45); crown((0, .05, 2.42), .92, tilt=(.22, -.10, .3)); dune(lambda x, y: -1.15 + rip(x, y) + .5 * math.exp(-(x * x + (y - 1.5) ** 2) / 5)); grains((0, -.6, -.9), 2.8, 380, 1.3, .13); sky('ffa23f', '7a2436'); light((-5, -6, 6), 1700, 3, (1, .92, .8), (0, 0, 1)); light((5, 1, 5), 1000, 3, (1, .55, .25), (0, 0, 1)); P.shoot((0, -10.4, 2.2), (0, 0, 1.18), 62, out, size, size, smp)
else:         # spoon standing in a dune, worm's back behind it
    q = [Vector((-3.4 + 6.8 * t, 2.6, -1.1 + 2.9 * sin(t * pi))) for t in [i / 60 for i in range(61)]]; tube(q, [.85 * (.95 + .07 * abs(sin(i * .5))) for i in range(61)], HIDE); spoon(Matrix.Translation((0, -.1, 1.15)) @ Euler((pi / 2 - .12, .10, 0)).to_matrix().to_4x4() @ Matrix.Rotation(0, 4, 'Y')); dune(lambda x, y: -.75 + rip(x, y) + .55 * math.exp(-(x * x + y * y) / 1.6)); grains((0, -.2, -.3), 1.5, 160, .5, .08); sky('ffc069', '1382b8'); light((-4, -7, 5), 1100, 3, (1, .93, .82), (0, 0, 1)); light((5, 3, 6), 900, 3, (1, .6, .3), (0, 0, 1)); P.shoot((0, -9.6, 1.5), (0, 0, 1.18), 66, out, size, size, smp)
