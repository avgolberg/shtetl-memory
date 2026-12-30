"""SVG -> PNG helpers for the game's original art (rasterised with headless Edge). Run: python Tools/ArtGen/build.py [filter]"""
import os, sys, subprocess, tempfile, random, math, shutil
from concurrent.futures import ThreadPoolExecutor
EDGE = r"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe"
ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
JOBS = []
def art(path, w, h, body, scale=1, bg=None, defs=""):
    JOBS.append((os.path.join(ROOT, path), w, h, body, scale, bg, defs))
def _one(job):
    out, w, h, body, scale, bg, defs = job
    os.makedirs(os.path.dirname(out), exist_ok=True)
    d = tempfile.mkdtemp(prefix="artgen_")
    html = os.path.join(d, "a.html"); png = os.path.join(d, "a.png")
    r = f'<rect width="{w}" height="{h}" fill="{bg}"/>' if bg else ""
    with open(html, "w", encoding="utf-8") as f:
        f.write(f'<!doctype html><meta charset=utf-8><style>*{{margin:0;padding:0}}body{{overflow:hidden;background:transparent}}</style>'
                f'<svg xmlns="http://www.w3.org/2000/svg" width="{w}" height="{h}" viewBox="0 0 {w} {h}"><defs>{defs}</defs>{r}{body}</svg>')
    for attempt in range(3):
        subprocess.run([EDGE, "--headless=new", "--disable-gpu", "--hide-scrollbars", f"--force-device-scale-factor={scale}",
            "--default-background-color=00000000", f"--user-data-dir={os.path.join(d,'p')}", "--no-first-run", f"--window-size={w},{h}",
            f"--screenshot={png}", "file:///" + html.replace("\\", "/")], capture_output=True, timeout=60)
        if os.path.exists(png): break
    ok = os.path.exists(png)
    if ok: shutil.copyfile(png, out)
    shutil.rmtree(d, ignore_errors=True)
    return ("ok   " if ok else "FAIL ") + os.path.relpath(out, ROOT)
def run(flt=""):
    import hashlib, json
    cache_file = os.path.join(ROOT, "Temp", "artgen_cache.json"); os.makedirs(os.path.dirname(cache_file), exist_ok=True)
    cache = json.load(open(cache_file)) if os.path.exists(cache_file) else {}
    key = lambda j: hashlib.md5(repr(j[1:]).encode()).hexdigest()
    jobs = [j for j in JOBS if flt in j[0].replace("\\", "/") and not (os.path.exists(j[0]) and cache.get(j[0]) == key(j))]
    with ThreadPoolExecutor(8) as ex:  # only drawings that changed
        for j, r in zip(jobs, ex.map(_one, jobs)):
            print(r)
            if r.startswith("ok"): cache[j[0]] = key(j)
    json.dump(cache, open(cache_file, "w"))

# ---------- shapes ----------
def rect(x, y, w, h, f, r=0, extra=""): return f'<rect x="{x:.1f}" y="{y:.1f}" width="{w:.1f}" height="{h:.1f}" rx="{r}" fill="{f}" {extra}/>'
def path(d, f="none", extra=""): return f'<path d="{d}" fill="{f}" {extra}/>'
def poly(pts, f, extra=""): return f'<polygon points="{" ".join(f"{x:.1f},{y:.1f}" for x,y in pts)}" fill="{f}" {extra}/>'
def circ(x, y, r, f, extra=""): return f'<circle cx="{x:.1f}" cy="{y:.1f}" r="{r:.1f}" fill="{f}" {extra}/>'
def ell(x, y, a, b, f, extra=""): return f'<ellipse cx="{x:.1f}" cy="{y:.1f}" rx="{a:.1f}" ry="{b:.1f}" fill="{f}" {extra}/>'
def line(x1, y1, x2, y2, c, w=2, extra=""): return f'<line x1="{x1:.1f}" y1="{y1:.1f}" x2="{x2:.1f}" y2="{y2:.1f}" stroke="{c}" stroke-width="{w}" stroke-linecap="round" {extra}/>'
def text(x, y, s, size, f, font="Georgia", anchor="middle", extra=""): return f'<text x="{x}" y="{y}" font-family="{font}" font-size="{size}" fill="{f}" text-anchor="{anchor}" {extra}>{s}</text>'
def g(body, t="", extra=""): return f'<g transform="{t}" {extra}>{body}</g>'
def shade(c, k):
    c = c.lstrip("#"); v = [int(c[i:i+2], 16) for i in (0, 2, 4)]
    v = [max(0, min(255, int(a*k if k <= 1 else a + (255-a)*(k-1)))) for a in v]
    return "#%02x%02x%02x" % tuple(v)
def archpath(x, y, w, h):
    "Arched opening: x,y = bottom left; h includes the round top"
    r = w/2
    return f"M{x},{y} V{y-h+r} A{r},{r} 0 0 1 {x+w},{y-h+r} V{y} Z"
def arch_window(x, y, w, h, frame="#7a5a40", glass="#a9c8cf", glow="#cfe3e2", surround="#e2d8bf", bars=2, sill=True, bricked=0):
    s = path(archpath(x-w*.14, y+4, w*1.28, h+w*.16), surround)
    s += path(archpath(x-w*.05, y+2, w*1.10, h+w*.06), shade(surround, .84))
    s += path(archpath(x, y, w, h), glass)
    s += f'<clipPath id="c{int(x)}_{int(y)}"><path d="{archpath(x, y, w, h)}"/></clipPath>'
    inner = poly([(x-20, y-h*.55), (x+w*.75, y-h-10), (x+w*1.05, y-h-10), (x-20, y-h*.25)], glow, 'opacity=".55"')
    inner += rect(x, y-h*.12, w, h*.12, "#9fb98f", extra='opacity=".45"')
    for i in range(1, bars+1): inner += rect(x+w*i/(bars+1)-2.5, y-h, 5, h, frame)
    n = max(3, int(h/(w*.75)))
    for i in range(1, n): inner += rect(x, y-h*i/n-2.5, w, 5, frame)
    if bricked:
        inner += rect(x-2, y-h*bricked, w+4, h*bricked+4, shade(surround, .93))
        for i in range(5): inner += line(x+w*(.1+.17*i), y-h*bricked*(.2+.13*i), x+w*(.24+.17*i), y-h*bricked*(.2+.13*i), shade(surround, .8), 2)
    s += g(inner, "", f'clip-path="url(#c{int(x)}_{int(y)})"')
    s += path(archpath(x, y, w, h), "none", f'stroke="{frame}" stroke-width="6"')
    if sill: s += rect(x-w*.18, y, w*1.36, 12, shade(surround, .9), 2)
    return s
def plank_floor(w, y, h, c, seed=1):
    rnd = random.Random(seed); s = rect(0, y, w, h, c); yy = y
    rows = [0, .12, .28, .5, .76, 1]
    for a, b in zip(rows, rows[1:]):
        s += rect(0, y+h*a, w, h*(b-a), shade(c, 1-.05*(rows.index(a) % 2)))
        s += line(0, y+h*a, w, y+h*a, shade(c, .84), 2)
        x = rnd.uniform(0, 180)
        while x < w:
            s += line(x, y+h*a, x-(6+8*a), y+h*b, shade(c, .86), 2); x += rnd.uniform(170, 330)
    return s + rect(0, y, w, 5, shade(c, .72))
def baseboard(w, y, wall): return rect(0, y-22, w, 22, shade(wall, .78)) + rect(0, y-22, w, 4, shade(wall, .92))
def frame(x, y, w, h, inner, wood="#6b4630", mat="#e9dfc8"):
    return rect(x+3, y+5, w, h, "#000", 2, 'opacity=".12"') + rect(x, y, w, h, wood, 2) + rect(x+6, y+6, w-12, h-12, mat) + inner
def rosette(cx, cy, r, c, n=8, holes=True, bg="#f3ead6"):
    s = ""
    for i in range(n):
        a = 360/n*i
        s += g(path(f"M0,0 C{r*.28},{-r*.3} {r*.26},{-r*.8} 0,{-r} C{-r*.26},{-r*.8} {-r*.28},{-r*.3} 0,0 Z", c) + (ell(0, -r*.62, r*.07, r*.16, bg) if holes else ""), f"translate({cx},{cy}) rotate({a})")
        s += g(circ(0, -r*.82, r*.1, c), f"translate({cx},{cy}) rotate({a+180/n})")
    return s + circ(cx, cy, r*.24, c) + circ(cx, cy, r*.1, bg)
def plant(x, y, s=1, c="#5d7f4a"):
    b = ""
    for a, l in ((-55, 60), (-30, 84), (-8, 96), (16, 88), (38, 74), (62, 54)):
        b += g(path(f"M0,0 C{l*.2},{-l*.4} {l*.12},{-l*.85} 0,{-l} C{-l*.16},{-l*.8} {-l*.14},{-l*.35} 0,0 Z", c if a % 4 else shade(c, 1.15)), f"rotate({a})")
    return g(g(b, "translate(0,-46)") + poly([(-26, -50), (26, -50), (19, 0), (-19, 0)], "#b0663f") + rect(-30, -56, 60, 12, "#c1764b", 2), f"translate({x},{y}) scale({s})")
