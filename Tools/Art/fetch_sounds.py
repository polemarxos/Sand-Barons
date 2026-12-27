#!/usr/bin/env python3
"""Downloads CC0 sounds and music from freesound.org (HQ OGG previews) into Resources/Audio and writes CREDITS.txt.
Run from the repo root: python3 Tools/Assets/fetch_sounds.py [names...]
Each entry: name -> (search, count, max seconds). Files are saved as <name>_<n>.ogg; Sfx.cs loads every take."""
import os, re, sys, time, urllib.parse, urllib.request

OUT = os.path.join("Assets", "SandBarons", "Resources", "Audio")
UA = {"User-Agent": "Mozilla/5.0 (SandBarons asset fetch)"}
SOUNDS = {
    "step": ("footstep sand", 8, 1.0), "spoon": ("scoop gravel", 4, 2), "dig": ("shovel sand", 6, 2.5), "pour": ("sand pouring", 3, 5), "burst": ("dirt explosion debris", 3, 6),
    "cash": ("cash register", 2, 2.5), "build": ("metal clank heavy", 4, 2.0), "remove": ("metal drop", 3, 3), "find": ("magic chime", 2, 4), "up": ("upgrade", 2, 3), "rank": ("fanfare short", 2, 6), "click": ("ui click", 2, .4), "no": ("ui error", 1, 1.2),
    "roar": ("giant creature roar", 4, 7), "rumble": ("earthquake rumble", 2, 14), "thump": ("heavy thud", 4, 2.5), "clang": ("wrench metal", 4, 1.5), "horn": ("car horn", 1, 2), "launch": ("rocket launch", 1, 30), "sonic": ("sonar", 1, 4), "thunder": ("thunder close", 3, 12), "siren": ("siren alarm short", 1, 8), "spring": ("camera shutter", 1, 1),
    "loop_vac": ("vacuum cleaner loop", 1, 30), "loop_belt": ("conveyor belt", 1, 60), "loop_machine": ("factory machine loop", 1, 60), "loop_furnace": ("furnace fire roar", 1, 60), "loop_digger": ("excavator engine", 1, 60), "loop_buggy": ("engine loop", 1, 30), "loop_dozer": ("bulldozer", 1, 60), "loop_turbine": ("wind turbine", 1, 60), "loop_drone": ("drone flying", 1, 60), "loop_worm": ("sand sliding", 1, 40),
    "amb_day": ("desert wind", 1, 180), "amb_night": ("desert night crickets", 1, 180), "amb_storm": ("sandstorm", 1, 180),
    "music_day": ("ambient desert music", 2, 400), "music_night": ("ambient calm night music", 1, 400), "music_storm": ("dark tension drone", 1, 300), "music_menu": ("western ambient guitar", 1, 300),
}
MIN_DUR = {k: 5 for k in SOUNDS if k.startswith("loop_")}; MIN_DUR.update({"amb_day": 40, "amb_night": 40, "amb_storm": 25, "music_day": 60, "music_night": 50, "music_storm": 40, "music_menu": 30, "launch": 8, "rumble": 5})
BAD = re.compile(r"gun|bullet|scream|human|snow|water|beach|voice", re.I)

def get(url, tries=5):
    for i in range(tries):
        try:
            with urllib.request.urlopen(urllib.request.Request(url, headers=UA), timeout=60) as r:
                return r.read()
        except Exception as e:
            print("  retry", url, e); time.sleep(3 + 4 * i)
    raise SystemExit("failed: " + url)

def search(q, maxd, mind=0):
    f = f'license:"Creative Commons 0" duration:[{mind} TO {maxd}]'
    url = "https://freesound.org/search/?" + urllib.parse.urlencode({"q": q, "f": f, "s": "Downloads (most first)"})
    html = get(url).decode("utf-8", "replace")
    out, seen = [], set()
    for m in re.finditer(r'href="/people/([^/]+)/sounds/(\d+)/"[^>]*title="([^"]*)"', html):
        user, sid, title = m.group(1), m.group(2), m.group(3)
        if sid in seen: continue
        seen.add(sid)
        pm = re.search(r'previews/(\d+)/(%s_\d+)-lq\.ogg' % sid, html)
        if not pm: continue
        out.append((sid, user, title, f"https://cdn.freesound.org/previews/{pm.group(1)}/{pm.group(2)}-hq.ogg"))
    return out

def main():
    want = set(sys.argv[1:])
    os.makedirs(OUT, exist_ok=True)
    credits_path = os.path.join(OUT, "CREDITS.txt")
    credits = {}
    if os.path.exists(credits_path):
        for line in open(credits_path, encoding="utf-8"):
            if " | " in line: credits[line.split(" | ")[0]] = line.rstrip("\n")
    for name, (q, n, maxd) in SOUNDS.items():
        if want and name not in want: continue
        res = [x for x in search(q, maxd, MIN_DUR.get(name, 0)) if not BAD.search(x[2])][:n]
        if not res: print("no results:", name); continue
        for f in os.listdir(OUT):
            if re.fullmatch(re.escape(name) + r"_\d+\.ogg", f): os.remove(os.path.join(OUT, f))
        for i, (sid, user, title, url) in enumerate(res, 1):
            fn = f"{name}_{i}.ogg"
            with open(os.path.join(OUT, fn), "wb") as fh: fh.write(get(url))
            credits[fn] = f"{fn} | \"{title}\" by {user} | https://freesound.org/s/{sid}/ | CC0"
            time.sleep(1.0)
        print(name, len(res))
    with open(credits_path, "w", encoding="utf-8") as fh:
        fh.write("\n".join(credits[k] for k in sorted(credits)) + "\n")

if __name__ == "__main__":
    main()
