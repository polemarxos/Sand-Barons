"""How the tools look in the player's hand: same camera, positions and turns as PlayerCtl.HoldPos / HoldRot."""
import re, math, sys, bpy, preview as P
from mathutils import Matrix, Vector
s = open('../../Assets/SandBarons/Scripts/Game/PlayerCtl.cs').read(); v = lambda n: [tuple(float(x.strip().rstrip('f')) for x in m.split(',')) for m in re.findall(r'new Vector3\(([^)]*)\)', re.search(n + r' = \{(.*?)\};', s).group(1))]
pos, rot = v('HoldPos'), v('HoldRot'); SW = Matrix(((1, 0, 0), (0, 0, 1), (0, 1, 0)))
for k in range(5):
    P.scene(); P.load('tool%d' % k, (0, 0, 0)); o = bpy.data.objects['tool%d' % k]; x, y, z = [math.radians(a) for a in rot[k]]
    Rx = Matrix(((1, 0, 0), (0, math.cos(x), -math.sin(x)), (0, math.sin(x), math.cos(x)))); Ry = Matrix(((math.cos(y), 0, math.sin(y)), (0, 1, 0), (-math.sin(y), 0, math.cos(y)))); Rz = Matrix(((math.cos(z), -math.sin(z), 0), (math.sin(z), math.cos(z), 0), (0, 0, 1)))
    R = SW @ (Ry @ Rx @ Rz) @ SW; p = pos[k]; tilt = Matrix.Rotation(math.radians(-14), 3, 'X'); M = (tilt @ R).to_4x4(); q = tilt @ Vector((p[0], p[2], p[1])); M.translation = Vector((0, 0, 1.66)) + q; o.matrix_world = M
    P.shoot((0, 0, 1.66), tuple(Vector((0, 0, 1.66)) + tilt @ Vector((0, 1, 0))), 36 / 2 / (math.tan(math.radians(36)) * 16 / 9), '/tmp/h%d.jpg' % k, 800, 450, 16)
