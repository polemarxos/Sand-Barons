"""Lays the finished .bytes models out on sand and renders them. python3 preview.py out.png all|tools|props [w h samples]"""
import bpy, struct, sys, os, math
from mathutils import Vector
D = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../Assets/SandBarons/Resources/Models')
C = dict(camel=('b98a58', .9, 0), chitin=('3a2414', .25, 0), paper=('9c7a4c', .9, 0), pants=('4a3a2b', .9, 0), hide=('7d6243', .9, 0), wrap=('c8811f', .9, 0), face=('8a5a3c', .6, 0), basalt=('26262a', .7, 0), canvas=('e2d3b4', .9, 0), stripe=('a8432a', .9, 0), rug=('7a2230', .95, 0), rug2=('d9a24a', .95, 0), cuff=('d98a1c', .45, .0), paint=('d98a1c', .45, .0), steel=('9a9c9e', .35, 1), dark=('2b2d30', .5, .6), rubber=('1b1b1c', .8, 0), grey=('74797d', .5, .3), white=('d5d0c4', .45, 0), rust=('8a4f2c', .75, .4), concrete=('9b9387', .9, 0), copper=('b8683c', .3, 1), red=('b02318', .4, 0), green=('4d5a34', .6, 0), glass=('24383f', .05, 0), screen=('0f2a35', .1, 0), solar=('0b1836', .15, .3), glow=('ff9a20', .4, 0, 4), lamp=('fff0d0', .3, 0, 5), heat=('ff5a10', .4, 0, 9), crystal=('62d6ff', .08, 0, .5), tubeglass=('b8e6ee', .03, 0), sand=('cf9d5f', .95, 0), spice=('c2410f', .7, 0), gold=('d9a53a', .25, 1), relicglow=('52ffd0', .3, 0, 4), stone=('b59a77', .9, 0), band=('1f1f20', .8, 0), sign=('ffb347', .4, 0, 1), cloth=('cdbfa4', .9, 0), wood=('7c5130', .6, 0), glove=('a07a4c', .8, 0), green2=('63e06a', .4, 0, 2), floodlamp=('fff4dc', .3, 0, 3), mirror=('eef4f6', .02, 1), cleanglow=('9fe6ff', .3, 0, 2), copperold=('4f8f7c', .5, .5), glassdark=('1c2c28', .08, .2), leather=('6e4526', .7, 0), visor=('d08a2a', .05, 1), gem=('a02aff', .08, 0, 1.2), egg=('8f7a55', .35, 0), eggspot=('d8a24a', .4, 0, 1), bone=('d8cbb0', .6, 0), shroom=('38c8b0', .4, 0, 1.5), rock=('7d6853', .85, 0), water=('2f8f9c', .05, 0), leaf=('4f7f2a', .6, 0), leafstem=('7f8a3c', .7, 0), trunk=('7a5c3c', .9, 0), date=('5a2c12', .35, 0), soil=('3a2a1c', .95, 0), flower=('e0508a', .6, 0), eye=('5fe0ff', .3, 0, 5), skin=('c9a878', .7, 0), hole=('050403', 1, 0), blue=('1d4fae', .4, 0))
def lin(h): return [((int(h[i:i + 2], 16) / 255 + .055) / 1.055) ** 2.4 for i in (0, 2, 4)] + [1]
VIEW = ('AgX', 'AgX - Punchy'); mats = {}
def mat(n):
    if n in mats: return mats[n]
    c = C[n]; m = mats[n] = bpy.data.materials.new(n); m.use_nodes = True; N, L = m.node_tree.nodes, m.node_tree.links; b = N['Principled BSDF']; b.inputs['Roughness'].default_value = c[1]; b.inputs['Metallic'].default_value = c[2]
    if len(c) > 3: b.inputs['Emission Color'].default_value = lin(c[0]); b.inputs['Emission Strength'].default_value = c[3]
    if n == 'tubeglass': b.inputs['Transmission Weight'].default_value = 1
    a = N.new('ShaderNodeVertexColor'); a.layer_name = 'c'; s = N.new('ShaderNodeSeparateColor'); L.new(a.outputs[0], s.inputs[0]); x = N.new('ShaderNodeMix'); x.data_type = 'RGBA'; x.inputs[6].default_value = lin(c[0]); x.inputs[7].default_value = lin('8d8a84') if n in ('paint', 'grey', 'white', 'dark') else lin(c[0]); L.new(s.outputs[1], x.inputs[0])
    y = N.new('ShaderNodeMix'); y.data_type = 'RGBA'; y.blend_type = 'MULTIPLY'; y.inputs[0].default_value = 1; L.new(x.outputs[2], y.inputs[6]); k = N.new('ShaderNodeCombineColor'); [L.new(s.outputs[0], k.inputs[i]) for i in range(3)]; L.new(k.outputs[0], y.inputs[7]); L.new(y.outputs[2], b.inputs['Base Color']); return m
names = {}
def load(name, at, yaw=0, s=1):
    f = open(os.path.join(D, name + '.bytes'), 'rb').read(); p = 6; n = struct.unpack_from('<H', f, 4)[0]; root = bpy.data.objects.new(name, None); bpy.context.scene.collection.objects.link(root)
    def st():
        nonlocal p; l = f[p]; t = f[p + 1:p + 1 + l].decode(); p += 1 + l; return t
    for _ in range(n):
        pn = st(); px, py, pz, k = struct.unpack_from('<3fB', f, p); p += 13
        for _ in range(k):
            m = st(); nv, ni = struct.unpack_from('<II', f, p); p += 8; V = [struct.unpack_from('<6f2B', f, p + i * 26) for i in range(nv)]; p += nv * 26; I = struct.unpack_from('<%dI' % ni, f, p); p += ni * 4
            me = bpy.data.meshes.new(m); me.from_pydata([(v[0] + px, v[2] + pz, v[1] + py) for v in V], [], [(I[i], I[i + 2], I[i + 1]) for i in range(0, ni, 3)]); at_ = me.color_attributes.new('c', 'FLOAT_COLOR', 'POINT')
            for i, v in enumerate(V): at_.data[i].color = (v[6] / 255, v[7] / 255, 0, 1)
            me.validate(); me.shade_smooth(); me.normals_split_custom_set_from_vertices([(v[3], v[5], v[4]) for v in V]); me.materials.append(mat(m)); o = bpy.data.objects.new(m, me); bpy.context.scene.collection.objects.link(o); o.parent = root; names[o] = pn
    root.location = at; root.rotation_euler = (0, 0, yaw); root.scale = (s, s, s)
def scene(sky=1):
    bpy.ops.wm.read_factory_settings(use_empty=True); mats.clear(); S = bpy.context.scene; w = S.world = bpy.data.worlds.new('w'); w.use_nodes = True; e = w.node_tree.nodes.new('ShaderNodeTexEnvironment'); e.image = bpy.data.images.load('/tmp/ph/sky.hdr'); w.node_tree.links.new(e.outputs[0], w.node_tree.nodes['Background'].inputs[0]); w.node_tree.nodes['Background'].inputs[1].default_value = .7
    l = bpy.data.lights.new('s', 'SUN'); l.energy = 3.5; l.angle = .01; l.color = (1, .86, .68); o = bpy.data.objects.new('s', l); S.collection.objects.link(o); o.rotation_euler = (.95, 0, .75)
    m = bpy.data.materials.new('g'); m.use_nodes = True; N, L = m.node_tree.nodes, m.node_tree.links; t = N.new('ShaderNodeTexImage'); t.image = bpy.data.images.load('/tmp/ph/sand_02.jpg'); c = N.new('ShaderNodeTexCoord'); q = N.new('ShaderNodeMapping'); q.inputs['Scale'].default_value = (.35, .35, .35); L.new(c.outputs['Object'], q.inputs[0]); L.new(q.outputs[0], t.inputs[0]); L.new(t.outputs[0], N['Principled BSDF'].inputs['Base Color']); N['Principled BSDF'].inputs['Roughness'].default_value = .95; b = N.new('ShaderNodeBump'); b.inputs['Strength'].default_value = .6; L.new(t.outputs[0], b.inputs['Height']); L.new(b.outputs[0], N['Principled BSDF'].inputs['Normal'])
    bpy.ops.mesh.primitive_grid_add(size=160, x_subdivisions=200, y_subdivisions=200); g = bpy.context.object; g.data.materials.append(m)
    for v in g.data.vertices:
        d = max(0, v.co.length - 22); v.co.z = min(1, d / 30) * (3 + 3 * math.sin(v.co.x * .11 + v.co.y * .16 + math.sin(v.co.y * .05) * 2))
    g.data.shade_smooth()
def shoot(cam, to, lens, out, w=1600, h=900, smp=40):
    S = bpy.context.scene; c = bpy.data.cameras.new('c'); c.lens = lens; c.clip_start = .01; o = bpy.data.objects.new('c', c); S.collection.objects.link(o); o.location = cam; o.rotation_euler = (Vector(to) - Vector(cam)).to_track_quat('-Z', 'Y').to_euler(); S.camera = o; S.render.engine = 'CYCLES'; S.cycles.samples = smp; S.cycles.use_denoising = True; S.cycles.max_bounces = 4; S.render.resolution_x = w; S.render.resolution_y = h; S.view_settings.view_transform, S.view_settings.look = VIEW; S.render.filepath = out; S.render.image_settings.file_format = 'JPEG'; bpy.ops.render.render(write_still=True)
if __name__ == '__main__':
    out, kind = sys.argv[1:3]; scene()
    if kind == 'all':
        for n, x, y, r in (('turbine', -12, 9, 3.4), ('silo', -6.5, 7, 3.1), ('outpost', -1.5, 8, 3.1), ('wormdock', 5.5, 8, 3.5), ('grower', -10, 1.5, 2.6), ('furnace', -5, 1.5, 2.7), ('sifter', -.6, 1.5, 2.6), ('digger', 4, 2, 2.4), ('thumper', 9.5, 2, 0), ('hopper', -8, -4, 2.6), ('tradepad', -2.4, -4, 0), ('droneport', 3, -4, 2.6), ('drone', 3, -4, 2.7), ('solar', 6.4, -4, -.3), ('splitter', 8.6, -5, .3), ('suit', 10.4, -5.4, 3.3)): load(n, (x, y, 0 if n != 'drone' else 1.7), r)
        for k in range(5): load('belt', (1 + k - 8, -8, 0), -math.pi / 2)
        shoot((2, -25, 11), (1, 1, 1.2), 34, out)
    elif kind == 'new':
        for n, x, y, r in (('buggy', -10, -5, 2.4), ('dozer', -4.5, -5, 2.5), ('intake', 1, -5, 2.6), ('polisher', 6, -4.6, 2.7), ('battery', 10.5, -5, 2.8), ('chipfab', -10.5, 2, 2.8), ('rocketworks', -4, 2, 2.7), ('launchpad', 4, 4, 2.6), ('rocket', 4, 4, 2.6), ('massdriver', 11.5, 3, 2.2), ('sonic', -14.5, -3, 0), ('lamp', 14.5, -5, 3), ('city_house', -13, 14, 2.8), ('city_tower', -6, 15, 0), ('city_dome', 1, 16, 2.9), ('spire', 9, 14, 0), ('fulgurite', 14, 1, 0)): load(n, (x, y, 0 if n != 'rocket' else .5), r)
        for k in range(1, 5): load('hat%d' % k, (12 + (k % 2) * .5, -8.6 + k * .3, 1.0 if 0 else 0), .4, 2)
        shoot((1, -27, 12), (0, 2, 1.6), 33, out)
    elif kind == 'v4':
        for n, x, y, r, z in (('station', -5, 3, 2.75, 0), ('loco', 5, 3, 2.3, .1), ('wagon', 9, 5.5, 2.3, .1), ('filter', -2.5, -3.6, 2.6, 0), ('cavemouth', 2.2, -3, 2.8, 0), ('find_gem', 5.2, -4, 0, 0), ('find_egg', 7, -4, 0, 0), ('cavespike', 8.8, -4, 0, 0), ('caveshroom', -4.3, -4.6, 0, 0), ('caveladder', 12, 0, 3, 0)): load(n, (x, y, z), r)
        shoot((1.5, -17, 7), (1.5, 1, .8), 30, out)
    elif kind == 'v5':
        for n, x, y, r, z in (('well', -9, 4, 2.7, 0), ('garden', -4, 4, 2.7, 0), ('robothub', 1, 3, 2.7, 0), ('harpoon', 5, 3, 2.6, 0), ('cannon', 9, 3, 2.5, 0), ('drum', -6.5, -3, 2.8, 0), ('bot', .3, -1.4, 2.8, .9), ('palm', -11.6, -1.5, 0, 0), ('grasstuft', -2.6, -3.6, 0, 0), ('bush', -1.4, -3.6, 0, 0), ('dates', 0, -4.2, 0, 0), ('shell', 1.2, -4.2, 0, .2), ('hat10', 2.2, -4.4, 2.8, .1)): load(n, (x, y, z), r)
        shoot((-1, -17, 7.5), (-1, .8, .9), 30, out)
    elif kind == 'tent':
        load('tent', (0, 0, .03), math.pi); load('suit', (1.9, -4.6, 0), .3); shoot((4.6, -10.5, 2.4), (0, 0, 1.75), 30, out)
    elif kind == 'tentin':
        load('tent', (0, 0, .03), math.pi); shoot((.6, -2.9, 1.65), (-.2, 1.2, 1.05), 20, out)
    elif kind == 'v7':
        for n, x, y, r, z in (('wall', -7.5, -2, 2.9, 0), ('tree', -4, -2.6, 0, 0), ('blower', -1.4, -2.6, 2.7, 0), ('ammonite', .7, -4, 0, .05), ('statue', 3, -2.5, 3.4, 0), ('basalt', 6.6, -2, 0, 0), ('whale', -4, 5.5, -1.75, 0), ('fountain', 5.5, 4.5, 0, 0), ('columns', 12.5, 3, .5, 0)): load(n, (x, y, z), r)
        shoot((1.5, -19, 7), (1.8, 1, .9), 27, out)
    elif kind == 'v9':
        for n, x, y, r, z in (('pump', -7, 1.5, 2.6, 0), ('nozzle', -4.4, -2, 0, 0), ('outlet', -3, 2, 2.8, 0), ('crane', 1.2, 3, 1.9, 0), ('charge', -2.6, -4.2, 0, 0), ('camel', 5, -1, 2.2, 0), ('camel', 8.6, 1, -2.2, 0), ('scorpion', .2, -4, 2.6, 0), ('probe', 11.6, -1, .4, 0), ('radio', -5.6, -3.6, 3.0, 0), ('hawk', 2.4, -3.6, 2.6, 1.3), ('lantern', 1.8, -4.6, 0, 0), ('plane', 5, 10, 2.2, 0)): load(n, (x, y, z), r)
        shoot((1.5, -18, 6), (2, 1, 1.5), 30, out)
    elif kind == 'airship':
        load('airship', (0, 0, 3), .75); load('suit', (4, -4, 0), .5); shoot((3, -26, 8), (0, 0, 7.4), 40, out)
    elif kind == 'ship':
        load('lostship', (0, 0, -3.4), 1.05); load('shiphatch', (2.2, 1.2, .3), 1.05); shoot((6, -44, 17), (0, 0, 2.5), 40, out)
    elif kind == 'hold':
        for n, x, y, r, z in (('bunk', -5, 0, 2.6, 0), ('shipengine', -2, 1, 2.4, 0), ('shipdesk', 1.6, 0, .5, 0), ('barrel', 3.4, 0, 0, 0), ('find_chest', 5, -1, .4, 0), ('shipdoor', 4.6, 2, .3, 0), ('find_key', 2.2, -2.4, 1, 0), ('find_page', 3, -2.4, .5, 0), ('tool5', -.4, -2.6, 1.2, .3)): load(n, (x, y, z), r)
        shoot((.6, -9, 3.6), (.4, 0, .8), 38, out)
    elif kind == 'beasts':
        load('camel', (-1, 1.5, 0), 1.9); load('scorpion', (1.2, -1.6, 0), 2.6, 1.5); shoot((.3, -6, 1.7), (.1, 0, 1.0), 42, out)
    elif kind == 'nomad':
        load('suit', (-.8, 0, 0), math.pi + .5); load('suit', (.1, 0, 0), .55); load('suit', (.95, 0, 0), -1.4); shoot((0, -4.3, 1.35), (.05, 0, .98), 50, out, 1500, 1100, 16)
    elif kind == 'v8':
        for n, x, y, r, z in (('truck', -3.6, 0, 2.5, 0), ('tombmouth', 1.6, 0, 3.4, 0), ('find_piece', 4.2, -2.4, 0, 0), ('find_gold', 5.4, -1.8, 3.5, 0), ('sarcophagus', 6.6, 1.2, 2.6, 0), ('shelf', 3.6, 3, 3.1, 0), ('spikes', -.6, -4, 0, 0), ('blade', 4, .4, .5, 3.1), ('torch', 6.2, -2.2, 3, 0)): load(n, (x, y, z), r)
        shoot((1.2, -13, 5), (1.2, 0, .9), 30, out, 1600, 900, 16)
    elif kind == 'titan':
        load('titan', (0, 0, 0), 2.2); load('truck', (4, -13, 0), 2.6); load('suit', (0, -13, 0), 3); shoot((8, -34, 9), (1, 0, 5), 30, out, 1600, 900, 16)
    elif kind == 'hats':
        for k in range(1, 10): load('hat%d' % k, ((k - 5) * .55, 0, .1), 2.8)
        shoot((0, -4.6, 1.5), (0, 0, .2), 40, out)
    elif kind == 'tools':
        for k in range(5): load('tool%d' % k, (-1.0 + k * .5, 0, 1), .45)
        shoot((0, -1.5, 1.75), (0, .1, 1), 40, out)
    else:
        load('find_crystal', (-3.4, -2, 0)); load('find_crate', (-1.8, -2, 0), .5); load('find_relic', (-.4, -2, 0)); load('ruin_arch', (-5, 9, 0), .3); load('ruin_hull', (7, 9, 0), 1.0); load('suit', (1.4, -2, 0), 3.3); load('digger', (4.6, 0, 0), 2.4); shoot((0, -9, 2.2), (0, 2, 1.4), 28, out)
