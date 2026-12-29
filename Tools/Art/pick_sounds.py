"""The recordings chosen by hand (freesound ids, all checked to be CC0), then every file is trimmed, levelled and made small.
python3 Tools/Art/pick_sounds.py            downloads the picks and levels everything"""
import os, re, sys, time, html, subprocess, glob
sys.path.insert(0, os.path.dirname(__file__)); import fetch_sounds as F
P = {'slide': [489647, 488660], 'flap': [164477, 414671], 'ratchet': [551497, 616628], 'loop_pump': [854916], 'loop_crane': [683807], 'loop_cable': [379326], 'gust': [146932], 'skitter': [266014], 'sweep': [154376, 541702],
     'amb_storm': [438877], 'music_night': [447511, 883531], 'music_day': [686838, 735622, 401795], 'music_menu': [442508], 'music_end': [506495], 'loop_buggy': [748027], 'thunder': [394959, 338091, 536903], 'click': [256116], 'build': [530486, 406562, 370203],
     'spoon': [211457, 349459], 'dig': [651292, 651293, 560957], 'burst': [569510, 158466, 610473], 'cash': [512216, 338260]}
DROP = ['sonic_1', 'loop_vac_1', 'remove_1', 'rumble_2', 'click_2', 'rank_2', 'find_2']
O = F.OUT; C = os.path.join(O, 'CREDITS.txt'); cr = {l.split(' | ')[0]: l.strip() for l in open(C, encoding='utf-8') if ' | ' in l}
for k, ids in P.items():
    if all(cr.get(f'{k}_{i}.ogg', '').find(f'/s/{s}/') > 0 for i, s in enumerate(ids, 1)): continue
    for f in glob.glob(f'{O}/{k}_*.ogg'): os.remove(f); cr.pop(os.path.basename(f), None)
    n = 0
    for s in ids:
        try: h = F.get(f'https://freesound.org/s/{s}/').decode('utf-8', 'replace')
        except SystemExit as e: print('  skipped', s, e); continue
        if 'publicdomain/zero' not in h: print('NOT CC0', s); continue
        m = re.search(r'previews/(\d+)/(%d_\d+)-' % s, h); t = html.unescape(re.search(r'<title>(.*?)</title>', h, re.S).group(1)).strip(); n += 1
        open(f'{O}/{k}_{n}.ogg', 'wb').write(F.get(f'https://cdn.freesound.org/previews/{m.group(1)}/{m.group(2)}-hq.ogg')); cr[f'{k}_{n}.ogg'] = f'{k}_{n}.ogg | "{t}" | https://freesound.org/s/{s}/ | CC0'; print(k, n, t); time.sleep(5)
for d in DROP:
    if os.path.exists(f'{O}/{d}.ogg') and not cr.get(d + '.ogg', '').startswith('#'): os.remove(f'{O}/{d}.ogg'); cr.pop(d + '.ogg', None)
for f in sorted(glob.glob(O + '/*.ogg')):
    n = os.path.basename(f); lvl = subprocess.run(['ffprobe', '-v', 'error', '-show_entries', 'stream_tags=comment', '-of', 'csv=p=0', f], capture_output=True, text=True).stdout
    if 'levelled' in lvl: continue
    mus, lop = n.startswith('music'), n.startswith(('loop', 'amb')); af = 'loudnorm=I=-20:TP=-3:LRA=11' if mus else 'loudnorm=I=-24:TP=-4:LRA=7' if lop else 'silenceremove=start_periods=1:start_threshold=-42dB,loudnorm=I=-17:TP=-2:LRA=9'
    cut = ['-t', '170' if mus else '55' if lop else '9']; ch = '2' if mus or n.startswith('amb') else '1'
    r = subprocess.run(['ffmpeg', '-y', '-v', 'error', *cut, '-i', f, '-af', af, '-ar', '44100', '-ac', ch, '-c:a', 'libvorbis', '-q:a', '3', '-metadata', 'comment=levelled', '/tmp/x.ogg'], capture_output=True, text=True)
    if r.returncode: print('!', n, r.stderr[:200]); continue
    os.replace('/tmp/x.ogg', f) if os.stat('/tmp').st_dev == os.stat(O).st_dev else subprocess.run(['mv', '/tmp/x.ogg', f])
open(C, 'w', encoding='utf-8').write('\n'.join(cr[k] for k in sorted(cr)) + '\n')
