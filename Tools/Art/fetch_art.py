"""Downloads the CC0 textures and sky from Poly Haven (polyhaven.com) into Resources/Tex."""
import urllib.request, os, json, sys
R = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../Assets/SandBarons/Resources/Tex'); os.makedirs(R, exist_ok=True)
def get(u): return urllib.request.urlopen(urllib.request.Request(u, headers={'User-Agent': 'SandBarons/1.0'}), timeout=60).read()
T = {'sand': ('sand_02', '2k'), 'dune': ('aerial_sand', '2k'), 'bed': ('mud_cracked_dry_03', '2k'), 'metal': ('blue_metal_plate', '1k'), 'rust': ('rusty_metal_02', '1k'), 'concrete': ('dirty_concrete', '1k'), 'stone': ('rock_wall_08', '1k'), 'rock': ('rock_face_03', '2k'),
     'sea': ('coral_mud_01', '1k'), 'city': ('stone_floor', '1k'), 'lava': ('dark_rock_02', '1k'),
     'enamel': ('green_metal_rust', '1k'), 'flake': ('rust_coarse_01', '1k'), 'linen': ('rough_linen', '1k'), 'hessian': ('hessian_230', '1k'), 'denim': ('denim_fabric', '1k'), 'fleece': ('curly_teddy_natural', '1k'), 'leather': ('brown_leather', '1k'),
     'bark': ('palm_tree_bark', '1k'), 'planks': ('rough_wood', '1k'), 'tank': ('weathered_pvc_tank', '1k'), 'tyre': ('rubberized_track', '1k'), 'tread': ('metal_plate', '1k'), 'gravel': ('gravelly_sand', '1k'), 'cliff': ('cliff_side', '2k')}
for k, (n, res) in T.items():
    if len(sys.argv) > 1 and k not in sys.argv[1:]: continue
    f = json.loads(get('https://api.polyhaven.com/files/' + n))
    for key, s in (('Diffuse', 'diff'), ('nor_gl', 'nor'), ('Rough', 'rough')):
        if s == 'rough' and k in ('sand', 'dune', 'sea', 'city', 'lava'): continue
        open(f'{R}/{k}_{s}.jpg', 'wb').write(get(f[key][res]['jpg']['url']))
    print(k, n)
