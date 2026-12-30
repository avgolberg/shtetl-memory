"""The past, told as layered paper cuts. Each scene: _bg (opaque paper), _back, _mid, _front (transparent, soft paper shadow)."""
from core import *
P = "Assets/Resources/Story/Papercuts/"
W, H = 1920, 1080
SH = '<filter id="s" x="-5%" y="-5%" width="110%" height="115%"><feDropShadow dx="5" dy="8" stdDeviation="5" flood-color="#2a160c" flood-opacity=".45"/></filter><radialGradient id="glow"><stop offset="0" stop-color="#fff1c4" stop-opacity=".95"/><stop offset="1" stop-color="#fff1c4" stop-opacity="0"/></radialGradient><radialGradient id="vig" cx=".5" cy=".45" r=".75"><stop offset=".55" stop-color="#5a3018" stop-opacity="0"/><stop offset="1" stop-color="#5a3018" stop-opacity=".45"/></radialGradient>'
WARM = ("#efdcb6", "#d2a877", "#9a5f3c", "#4b2a1d")
COLD = ("#c9ccc4", "#98a09c", "#5c676a", "#262d33")
ROSE = ("#f1dcc2", "#d9a78c", "#a4584a", "#4a2324")
def scene(name, pal, back, mid, front, glow=None):
    fib = "".join(line(x, y, x+dx, y+dy, "#ffffff", 1, 'opacity=".25"') for x, y, dx, dy in ((random.Random(i).uniform(0, W), random.Random(i+900).uniform(0, H), random.Random(i+70).uniform(-30, 30), random.Random(i+33).uniform(-12, 12)) for i in range(160)))
    b = rect(0, 0, W, H, pal[0]) + fib + (circ(glow[0], glow[1], glow[2], "url(#glow)") if glow else "") + rect(0, 0, W, H, "url(#vig)")
    art(P+name+"_bg.png", W, H, b, 1, defs=SH)
    for k, layer in (("back", back), ("mid", mid), ("front", front)):
        art(P+f"{name}_{k}.png", W, H, g(layer, "", 'filter="url(#s)"'), 1, defs=SH)
def limb(pts, c, w): return path("M" + " L".join(f"{x},{y}" for x, y in pts), "none", f'stroke="{c}" stroke-width="{w}" stroke-linecap="round" stroke-linejoin="round"')
def person(x, y, h, c, cut, kind="man", arms=None, hat=None, beard=False, flip=False, lean=0, apron=False, braid=False, coat=True):
    """100 units tall, feet at 0. arms: list of [(elbow),(hand)]"""
    s = ""
    kid = kind in ("girl", "boy"); hr = 12 if kid else 8.6; hy = -100+hr
    sh = hy+hr+5; hip = -46
    if kind in ("woman", "girl", "old"):
        hem = 21 if kind != "girl" else 19; foot = -5 if kind != "girl" else -17
        s += path(f"M-9,{sh} Q-13,{hip-8} -8,{hip} L-{hem},{foot} Q0,{foot+5} {hem},{foot} L8,{hip} Q13,{hip-8} 9,{sh} Q0,{sh-7} -9,{sh} Z", c)
        s += rect(-8, foot-2, 6, -foot+2, c, 2) + rect(2, foot-2, 6, -foot+2, c, 2) + path("M-9,0 h9 v-3 h-7 z M2,0 h9 l-2,-3 h-7 z", c)
        s += "".join(path(f"M{-hem+4+i*((2*hem-8)/4):.1f},{foot-7} l3,-5 l3,5 l-3,5 z", cut) for i in range(5) if i < 5)
        if apron: s += path(f"M-7,{hip+1} L-11,{foot-16} Q0,{foot-12} 11,{foot-16} L7,{hip+1} Z", cut, 'opacity=".9"')
    else:
        L = -22 if coat else hip+4
        s += path(f"M-11,{sh+1} Q-14,{hip} -14,{L} Q0,{L+4} 14,{L} Q14,{hip} 11,{sh+1} Q0,{sh-7} -11,{sh+1} Z", c)
        s += rect(-10, L-2, 8.5, -L+2, c, 1) + rect(1.5, L-2, 8.5, -L+2, c, 1) + path("M-12,0 h11 v-4 h-9 z M1,0 h12 l-3,-4 h-9 z", c)
        s += line(0, sh+4, 0, L-3, cut, 1.1) + "".join(circ(3, sh+10+i*8, 1, cut) for i in range(3))
    s += rect(-3.5, hy+hr-3, 7, 9, c) + circ(0, hy, hr, c)
    s += path(f"M{hr*.8},{hy-1} l{hr*.42},{hr*.35} l-{hr*.42},{hr*.25} z", c)  # nose, looks right
    if beard: s += path(f"M-{hr*.2},{hy+hr*.4} L{hr},{hy+hr*.2} Q{hr*1.2},{hy+hr*1.8} {hr*.5},{hy+hr*2.3} Q-{hr*.3},{hy+hr*1.6} -{hr*.2},{hy+hr*.4} Z", c)
    if hat == "brim": s += rect(-hr*1.6, hy-hr*.75, hr*3.2, 2.8, c, 1.4) + path(f"M-{hr},{hy-hr*.6} L-{hr*.85},{hy-hr*1.75} Q0,{hy-hr*2} {hr*.85},{hy-hr*1.75} L{hr},{hy-hr*.6} Z", c) + rect(-hr*.95, hy-hr*.98, hr*1.9, 1.5, cut)
    if hat == "cap": s += path(f"M-{hr*1.1},{hy-hr*.4} Q-{hr},{hy-hr*1.6} {hr*.5},{hy-hr*1.35} Q{hr*1.2},{hy-hr*1.1} {hr*1.7},{hy-hr*.4} Z", c)
    if hat == "scarf": s += path(f"M-{hr*1.05},{hy+hr*.5} Q-{hr*1.4},{hy-hr*1.3} {hr*.3},{hy-hr*1.15} Q{hr*.95},{hy-hr*.9} {hr*.55},{hy+hr*.1} Q{hr*.2},{hy+hr*1.2} -{hr*.1},{hy+hr*1.5} L-{hr*1.7},{hy+hr*2.2} Z", c) + path(f"M{hr*.36},{hy-hr*.98} Q{hr*.1},{hy} -{hr*.1},{hy+hr*1.15}", "none", f'stroke="{cut}" stroke-width="1"')
    if hat == "nurse": s += path(f"M-{hr*.9},{hy-hr*.5} L-{hr*.7},{hy-hr*1.5} H{hr*.6} L{hr*.9},{hy-hr*.5} Z", cut) + rect(-1, hy-hr*1.25, 2, 5, c) + rect(-2.5, hy-hr*1.05, 5, 2, c)
    if hat == "bun": s += circ(-hr*.9, hy-hr*.5, hr*.5, c)
    if braid: s += path(f"M-{hr*.7},{hy+2} q-9,8 -6,24", "none", f'stroke="{c}" stroke-width="4.5" stroke-linecap="round"') + path(f"M-{hr*.7+8},{hy+25} l6,3 l-6,4 z", c)
    for a in (arms if arms is not None else [[(-14, hip-10), (-12, hip+4)], [(14, hip-10), (13, hip+4)]]):
        e = a[0]; sx = 9 if e[0] >= 0 else -9
        s += limb([(sx, sh+5)] + a, cut, 7.4) + limb([(sx, sh+5)] + a, c, 5.6) + circ(a[-1][0], a[-1][1], 3.1, c)
    k = h/100
    return g(s, f"translate({x},{y}) scale({-k if flip else k},{k}) rotate({lean})")
def house(x, y, w, h, c, cut, win=2, door=True, lit=None):
    s = poly([(x-w*.1, y-h*.55), (x+w*.5, y-h), (x+w*1.1, y-h*.55)], c) + rect(x, y-h*.56, w, h*.56, c) + rect(x+w*.7, y-h*.98, w*.1, h*.24, c)
    s += "".join(poly([(x-w*.02+i*w*.13, y-h*.55), (x+w*.045+i*w*.13, y-h*.49), (x+w*.11+i*w*.13, y-h*.55)], cut) for i in range(8))
    n = win + (1 if door else 0)
    for i in range(n):
        wx = x+w*(i+.5)/n
        if door and i == n//2: s += path(archpath(wx-w*.07, y, w*.14, h*.34), cut)
        else: s += rect(wx-w*.07, y-h*.38, w*.14, h*.19, lit or cut) + rect(wx-w*.006, y-h*.38, w*.012, h*.19, c) + rect(wx-w*.07, y-h*.295, w*.14, h*.012, c)
    return s
def tree(x, y, h, c, cut, bare=False):
    s = path(f"M{x-h*.03},{y} Q{x},{y-h*.4} {x-h*.01},{y-h*.8} H{x+h*.02} Q{x+h*.02},{y-h*.4} {x+h*.05},{y} Z", c)
    for i, (a, l) in enumerate(((-52, .4), (48, .42), (-34, .36), (30, .38), (-14, .34), (12, .36))):
        by = y-h*(.38+.075*i)
        ex, ey = x+math.sin(math.radians(a))*h*l, by-math.cos(math.radians(a))*h*l*.8
        s += path(f"M{x},{by} Q{(x+ex)/2},{by-10} {ex},{ey}", "none", f'stroke="{c}" stroke-width="{h*.016:.1f}" stroke-linecap="round"')
        if not bare:
            for t_ in (.45, .7, 1): 
                lx, ly = x+(ex-x)*t_, by+(ey-by)*t_
                for sgn in (-1, 1): s += g(path("M0,0 Q14,-16 0,-40 Q-14,-16 0,0 Z", c) + line(0, -6, 0, -28, cut, 1.6), f"translate({lx:.1f},{ly:.1f}) rotate({a+sgn*42}) scale({h/520:.2f})")
    return s
def ground(y, c, amp=16, cut=None):
    d = f"M0,{H} V{y} " + " ".join(f"Q{x+120},{y-amp if (x//240)%2 else y+amp} {x+240},{y}" for x in range(0, W, 240)) + f" V{H} Z"
    s = path(d, c)
    if cut: s += "".join(path(f"M{x},{y+46} l9,-14 l9,14 l-9,14 z", cut) for x in range(30, W, 60)) + "".join(circ(x+30+9, y+46, 3.4, cut) for x in range(30, W, 60))
    return s
def border(c, cut):
    "Papercut frame: scalloped edge with cut flowers in the corners"
    d = f"M0,0 H{W} V{H} H0 Z M58,58 V{H-58} H{W-58} V58 Z"
    s = path(d, c, 'fill-rule="evenodd"')
    s += "".join(path(f"M{x},56 a15,15 0 0 0 30,0 z M{x},{H-56} a15,15 0 0 1 30,0 z", c) for x in range(60, W-70, 30)) + "".join(path(f"M56,{y} a15,15 0 0 1 0,30 z M{W-56},{y} a15,15 0 0 0 0,30 z", c) for y in range(60, H-70, 30))
    s += "".join(path(f"M{x},28 l8,-11 l8,11 l-8,11 z M{x},{H-28} l8,-11 l8,11 l-8,11 z", cut) for x in range(110, W-110, 40)) + "".join(path(f"M28,{y} l-11,8 l11,8 l11,-8 z M{W-28},{y} l-11,8 l11,8 l11,-8 z", cut) for y in range(110, H-110, 40))
    return s + "".join(rosette(x, y, 78, c, 8, True, cut) for x, y in ((66, 66), (W-66, 66), (66, H-66), (W-66, H-66)))
def bird(x, y, s, c, flip=False): return g(path("M0,0 Q18,-26 44,-8 Q56,-12 64,-2 L54,2 Q40,18 16,10 L-14,16 Z M14,-4 Q4,-34 -16,-40 Q4,-16 26,-4 Z", c), f"translate({x},{y}) scale({-s if flip else s},{s})")
def table(x, y, w, h, c, cut): return rect(x, y-h, w, 16, c, 3) + rect(x+18, y-h, 16, h, c) + rect(x+w-34, y-h, 16, h, c) + path(f"M{x+6},{y-h+14} " + " ".join(f"q{w/20-1.2:.1f},26 {w/10-1.2:.1f},0" for _ in range(10)) + " z", cut)
def candle(x, y, s, c, lit=True): return g(rect(-20, -8, 40, 8, c, 2) + rect(-5, -40, 10, 34, c) + ell(0, -40, 15, 5, c) + rect(-5, -78, 10, 38, c) + ((circ(0, -92, 60, "url(#glow)") + path("M0,-78 q-10,-14 0,-32 q10,18 0,32 z", "#ffd98a")) if lit else ""), f"translate({x},{y}) scale({s})")
A = lambda *p: list(p)

b, l, m, d = WARM
# Market memories ------------------------------------------------------------
roofs = lambda c, cut, y=640: house(60, y, 300, 330, c, cut) + house(420, y+10, 250, 280, c, cut) + house(1180, y+8, 280, 300, c, cut) + house(1540, y, 320, 350, c, cut) + house(780, y+6, 330, 310, c, cut)
scene("tailor", WARM,
    rect(180, 150, 1560, 700, l) + rect(720, 220, 480, 420, b) + "".join(rect(720+k*160-5, 220, 10, 420, l) for k in (1, 2)) + rect(720, 420, 480, 10, l) + house(790, 640, 150, 170, "#dcb98b", b) + house(980, 640, 170, 190, "#dcb98b", b) + "".join(rect(260, 260+k*100, 330, 14, m) + "".join(rect(276+i*50, 260+k*100-46-(i*k % 3)*7, 40, 46+(i*k % 3)*7, m, 5) for i in range(6)) for k in range(3)),
    ground(880, m) + g(path("M-60,0 L-46,-250 Q-60,-300 0,-320 Q60,-300 46,-250 L60,0 Z", m) + rect(-7, -10, 14, 120, m) + rect(-50, 100, 100, 14, m, 6) + circ(0, -340, 20, m) + line(0, -300, 0, -10, b, 4) + "".join(circ(16, -240+i*54, 6, b) for i in range(4)) + path("M-46,-250 L-88,-60 L-62,-50 L-40,-180 M46,-250 L88,-60 L62,-50 L40,-180", m) + path("M-48,-110 h30 v36 h-30 z M18,-110 h30 v36 h-30 z", "none", f'stroke="{b}" stroke-width="4"'), "translate(1420,790) scale(1.15)") + table(560, 900, 620, 250, m, b),
    ground(960, d, 12, m) + person(700, 960, 640, d, l, "man", A([(18, -56), (34, -62)], [(2, -52), (30, -58)]), "cap", True, lean=4) + path("M900,640 q120,-40 250,0 q30,60 -10,90 q-120,30 -230,0 q-40,-50 -10,-90 z", d) + "".join(line(930+i*42, 650, 926+i*42, 716, l, 4) for i in range(6)) + person(1240, 960, 400, d, l, "girl", A([(-16, -52), (-26, -60)], [(14, -40), (12, -30)]), None, braid=True, flip=True) + border(d, m), (960, 420, 520))
scene("klezmer", WARM,
    roofs(l, b) + ground(650, l), ground(820, m) + "".join(person(x, 850, 250+(i*37 % 60), m, b, ("woman", "man")[i % 2], hat=("scarf", "brim")[i % 2], beard=i % 4 == 1, flip=i > 4) for i, x in enumerate((180, 290, 410, 520, 1340, 1450, 1580, 1700, 1800))) + path("M80,330 Q500,470 960,350 Q1420,470 1840,330", "none", f'stroke="{m}" stroke-width="5"') + "".join(poly([(x-22, y), (x+22, y), (x, y+44)], m) for x, y in ((200, 372), (340, 404), (490, 418), (640, 412), (800, 384), (960, 356), (1120, 384), (1280, 412), (1430, 418), (1580, 404), (1720, 372))),
    ground(950, d, 12, m)
    + person(700, 950, 520, d, l, "man", A([(20, -66), (12, -78)], [(-20, -62), (22, -64)]), "brim", True) + g(ell(0, 0, 54, 24, d) + rect(40, -5, 90, 10, d) + ell(-6, 0, 38, 12, l) + rect(-8, -14, 6, 28, d), "translate(790,572) rotate(-24)") + line(736, 690, 880, 560, d, 6)
    + person(930, 950, 500, d, l, "man", A([(14, -58), (24, -58)], [(16, -52), (28, -50)]), "cap", False) + g(rect(-9, -10, 18, 190, d, 7) + poly([(-10, 170), (10, 170), (28, 216), (-28, 216)], d) + "".join(circ(0, 30+i*30, 4, l) for i in range(5)), "translate(975,562) rotate(-32)")
    + person(1180, 950, 500, d, l, "man", A([(18, -56), (22, -50)], [(-18, -52), (-22, -46)]), "brim", True) + g(rect(-90, -56, 60, 112, d, 5) + rect(40, -56, 60, 112, d, 5) + "".join(rect(-30+i*14, -50, 8, 100, d) + rect(-22+i*14, -46, 6, 92, l) for i in range(5)), "translate(1180,706)")
    + person(1450, 950, 330, d, l, "girl", A([(-18, -66), (-30, -78)], [(18, -66), (32, -76)]), braid=True, lean=-6) + person(1590, 950, 320, d, l, "boy", A([(-18, -64), (-34, -70)], [(18, -64), (28, -80)]), "cap", lean=7, coat=False) + person(400, 950, 330, d, l, "girl", A([(-18, -64), (-32, -72)], [(18, -64), (32, -72)]), lean=6, braid=True) + border(d, m), (960, 300, 560))
def fish_(x, y, s, c, cut): return g(path("M0,0 Q40,-34 96,-4 L130,-26 L122,4 L130,32 L96,10 Q40,38 0,0 Z", c) + "".join(path(f"M{34+i*16},-10 q9,12 0,22", "none", f'stroke="{cut}" stroke-width="3"') for i in range(4)) + circ(16, -3, 4, cut), f"translate({x},{y}) scale({s})")
scene("friday", WARM,
    roofs(l, b) + ground(650, l),
    ground(840, m) + rect(1010, 330, 24, 520, m) + rect(1640, 330, 24, 520, m) + path("M970,330 L1040,240 H1640 L1710,330 " + "q-37,46 -74,0 "*10 + "z", m) + rect(990, 640, 700, 28, m) + rect(1010, 668, 660, 180, m) + "".join(fish_(1040+i*150, 620-(i % 2)*14, 1, m, b) for i in range(4)) + "".join(line(1090+i*120, 330, 1090+i*120, 400, m, 5) + g(fish_(0, 0, .8, m, b), f"translate({1090+i*120},400) rotate(90)") for i in range(5)),
    ground(960, d, 12, m) + person(1380, 960, 600, d, l, "man", A([(-20, -62), (-36, -62)], [(16, -50), (6, -44)]), "cap", True, flip=False)
    + person(760, 960, 620, d, l, "woman", A([(18, -60), (32, -64)], [(-16, -54), (-20, -38)]), "scarf", apron=False) + person(560, 960, 400, d, l, "girl", A([(18, -62), (34, -76)], [(-16, -46), (-17, -34)]), braid=True)
    + g(path("M-52,0 h104 l-14,76 h-76 z", d) + path("M-46,0 Q0,-86 46,0", "none", f'stroke="{d}" stroke-width="9"') + "".join(line(-40, 18+i*20, 40, 18+i*20, l, 3) for i in range(3)) + ell(-14, -6, 34, 18, d) + "".join(line(-34+i*12, -16, -28+i*12, 0, l, 3) for i in range(4)), "translate(960,570)") + border(d, m), (420, 330, 460))
scene("peddler", WARM,
    path("M0,600 Q500,420 960,540 Q1400,640 1920,470 V1080 H0 Z", l) + house(1450, 545, 220, 240, l, b) + house(1690, 520, 190, 210, l, b) + tree(260, 560, 420, l, b),
    path("M0,800 Q600,690 1100,780 Q1500,840 1920,740 V1080 H0 Z", m) + g(rect(-150, -170, 330, 100, m, 6) + "".join(circ(x, -40, 62, "none", f'stroke="{m}" stroke-width="13"') + "".join(g(line(0, -58, 0, 58, m, 7), f"translate({x},-40) rotate({a})") for a in (0, 45, 90, 135)) for x in (-90, 120)) + line(180, -120, 330, -150, m, 10) + "".join(circ(-110+i*52, -182-(i % 2)*10, 34, m) for i in range(5)), "translate(1500,860)"),
    ground(950, d, 12, m) + person(720, 950, 600, d, l, "man", A([(22, -66), (38, -78)], [(-18, -56), (-10, -46)]), "brim", True, lean=-3) + g(rect(-105, -130, 170, 200, d, 14) + "".join(line(-96, -90+i*44, 56, -90+i*44, l, 4) for i in range(4)) + "".join(rect(-110+i*36, -160, 26, 40, d, 4) for i in range(5)), "translate(620,560) rotate(-5)") + person(1160, 950, 590, d, l, "man", A([(20, -62), (36, -70)], [(-18, -58), (-24, -46)]), "cap", False, flip=True, coat=False) + g(path("M-60,0 q60,-30 120,0 l-10,90 q-50,20 -100,0 z", d) + "".join(path(f"M{-44+i*22},8 l8,14 l8,-14 z", l) for i in range(4)), "translate(945,480)") + border(d, m), (960, 260, 520))
scene("women", WARM,
    path("M0,520 Q400,430 900,500 Q1400,560 1920,440 V1080 H0 Z", l) + house(1480, 500, 210, 230, l, b, lit=b) + house(1700, 480, 180, 210, l, b) + circ(1180, 250, 70, "#fff1c4"),
    path("M0,770 Q300,690 700,760 Q1200,840 1920,720 V1080 H0 Z", m) + "".join(path(f"M{x},{y} q34,-13 68,0 q34,13 68,0", "none", f'stroke="{b}" stroke-width="5"') for x, y in ((980, 860), (1180, 900), (1420, 850), (1640, 890), (1240, 960), (1560, 970))) + tree(300, 790, 560, m, b) + tree(1720, 760, 430, m, b),
    path("M0,940 Q400,900 900,950 Q1100,980 1180,1080 H0 Z", d) + "".join(path(f"M{x},1000 q-6,-120 {k},-210 M{x},1000 q10,-90 {k+36},-150", "none", f'stroke="{d}" stroke-width="8" stroke-linecap="round"') for x, k in ((1120, 10), (1180, -14), (1260, 20))) + person(560, 950, 600, d, l, "woman", A([(18, -58), (10, -50)], [(-14, -56), (4, -48)]), "scarf") + person(800, 955, 580, d, l, "woman", A([(16, -62), (13, -80)], [(-14, -52), (0, -46)]), "scarf", flip=True, lean=-4) + g(path("M-60,30 q-6,-60 60,-62 q66,2 60,62 z", l) + path("M0,-32 q-30,-30 -8,-34 q10,4 8,34 q16,-32 26,-26 q8,12 -26,26 z", l), "translate(610,650)") + border(d, m), (1180, 250, 420))
# Prologue -------------------------------------------------------------------
HB = {"boy": ('person(960, 965, 470, d, l, "boy", A([(-12, -52), (-3, -44)], [(12, -52), (3, -44)]), None, lean=2, coat=False)', 'person(640, 965, 470, d, l, "boy", A([(18, -58), (36, -52)], [(-14, -46), (-12, -34)]), None, lean=6, coat=False)'),
      "girl": ('person(960, 965, 470, d, l, "girl", A([(-12, -52), (-3, -44)], [(12, -52), (3, -44)]), None, lean=2, braid=True)', 'person(640, 965, 470, d, l, "girl", A([(18, -58), (36, -52)], [(-14, -46), (-12, -34)]), None, lean=6, braid=True)')}
b, l, m, d = COLD
umb = lambda x, y, r, c: path(f"M{x-r},{y} A{r},{r*.8} 0 0 1 {x+r},{y} " + "q-%d,-22 -%d,0 " % (r//4, r//2)*4 + "z", c) + line(x, y-r*.8, x, y+r*1.5, c, 7)
for who in ('boy', 'girl'):
    scene("farewell_"+who, COLD,
        path("M0,640 Q500,520 960,600 Q1400,680 1920,560 V1080 H0 Z", l) + "".join(tree(x, y, h, l, b, True) for x, y, h in ((240, 620, 400), (1240, 640, 340), (1700, 600, 460))) + "".join(bird(x, y, s, l) for x, y, s in ((700, 220, .9), (810, 270, .7), (900, 210, .6))),
        path("M0,820 Q600,740 1100,800 Q1500,850 1920,780 V1080 H0 Z", m) + "".join(person(x, 840+(i % 2)*10, 360, m, l, ("woman", "man", "old")[i % 3], hat=("scarf", "brim", "scarf")[i % 3], flip=i > 2, lean=2) for i, x in enumerate((560, 660, 770, 1150, 1250, 1360))) + umb(615, 470, 130, m) + umb(1310, 460, 130, m),
        ground(960, d, 10, m) + eval(HB[who][0]) + tree(220, 980, 860, d, l, True) + border(d, m), (960, 320, 460))
b, l, m, d = ROSE
winw = lambda c, cut: rect(1180, 180, 440, 440, c) + rect(1200, 200, 400, 400, cut) + rect(1394, 200, 12, 400, c) + rect(1200, 390, 400, 12, c)
def bread(x, y, r, c, cut): return ell(x, y, r, r*.16, c) + "".join(circ(x-r*.7+i*r*.23, y-1, 2.6, cut) for i in range(7))
scene("habits", ROSE,
    rect(140, 120, 1640, 760, l) + winw(l, b) + tree(1400, 600, 330, l, b) + "".join(rect(240, 260+k*130, 420, 14, m) + "".join(path(f"M{270+i*66},{260+k*130} v-54 q16,-22 32,0 v54 z", m) for i in range(6)) for k in range(3)),
    ground(890, m) + table(560, 900, 860, 270, m, l) + candle(1300, 632, 1.4, m) ,
    ground(970, d, 10, m) + person(800, 970, 620, d, l, "old", A([(18, -58), (36, -58)], [(8, -54), (32, -54)]), "scarf", apron=True, lean=5) + bread(1080, 612, 100, d, l) + bread(1086, 594, 92, d, l) + person(1380, 970, 390, d, l, "girl", A([(18, -60), (24, -66)], [(-14, -44), (-13, -32)]), flip=True, braid=True) + border(d, m), (1400, 400, 420))
for who in ('boy', 'girl'):
    scene("box_"+who, ROSE,
        poly([(140, 1000), (140, 520), (960, 90), (1780, 520), (1780, 1000)], l) + circ(960, 380, 120, b) + rect(953, 260, 14, 240, l) + rect(840, 373, 240, 14, l) + "".join(line(140+i*137, 520-i*72, 140+i*137, 1000, m, 9) for i in range(1, 6)) + "".join(line(1780-i*137, 520-i*72, 1780-i*137, 1000, m, 9) for i in range(1, 6)),
        ground(880, m) + rect(260, 640, 260, 250, m, 6) + rect(300, 560, 180, 84, m, 6) + rect(1440, 600, 200, 290, m, 6) + "".join(circ(1540, 690+i*70, 7, l) for i in range(3)) + poly([(850, 870), (1090, 870), (1190, 380), (740, 380)], "#fff1c4", 'opacity=".5"'),
        ground(960, d, 10, m) + g(rect(-190, -170, 380, 180, d, 8) + poly([(-190, -170), (190, -170), (230, -290), (-150, -290)], d) + rect(-174, -120, 348, 6, l) + rect(-24, -150, 48, 46, l, 4) + circ(0, -130, 7, d) + rosette(-110, -60, 40, l, 8, True, d) + rosette(110, -60, 40, l, 8, True, d) + rect(-120, -215, 90, 56, l, 2, 'transform="rotate(-8)"') + rect(10, -222, 110, 60, l, 2, 'transform="rotate(5)"'), "translate(980,955)") + eval(HB[who][1]) + border(d, m), (960, 480, 520))
# Epilogue -------------------------------------------------------------------
b, l, m, d = WARM
scene("childhood", WARM,
    roofs(l, b, 600) + ground(620, l),
    ground(800, m) + rect(1120, 330, 560, 480, m) + poly([(1080, 340), (1400, 180), (1720, 340)], m) + "".join(path(archpath(1170+i*130, 620, 74, 190), b) for i in range(4)) + rect(1250, 660, 260, 40, b) + text(1380, 692, "שולע", 38, m, "David") + "".join(person(x, 830, 240, m, b, k, None, h_, flip=f_, braid=k == "girl") for x, k, h_, f_ in ((960, "boy", "cap", False), (1040, "girl", None, False), (1780, "girl", None, True))),
    ground(950, d, 12, m) + person(620, 950, 520, d, l, "girl", A([(18, -60), (22, -48)], [(-16, -58), (-26, -70)]), braid=True) + rect(690, 640, 84, 100, d, 4) + rect(702, 654, 60, 6, l) + rect(702, 670, 44, 6, l) + bird(420, 520, 1.6, d) + tree(230, 960, 700, d, l) + border(d, m), (760, 300, 520))
b, l, m, d = COLD
scene("war", COLD,
    path("M0,470 Q500,410 960,450 Q1400,500 1920,430 V1080 H0 Z", l) + "".join(tree(x, y, h, l, b, True) for x, y, h in ((200, 470, 320), (1640, 470, 340), (1800, 460, 260))) + "".join(circ(x, y, r, l, 'opacity=".55"') for x, y, r in ((300, 160, 100), (430, 130, 130), (600, 170, 110), (1400, 140, 130), (1560, 170, 110))),
    rect(0, 560, W, 520, m) + house(700, 562, 520, 420, m, l) + rect(640, 690, 640, 280, "#f0e2b4") + rect(640, 690, 640, 280, "url(#glow)", 0, 'opacity=".4"') + rect(640, 640, 640, 52, m) + "".join(rect(660+i*104, 676, 74, 14, "#3b464b") for i in range(6)),
    path(f"M0,560 H620 V990 H1300 V560 H1920 V1080 H0 Z", d) + "".join(path(f"M{x},{y} l10,-13 l10,13 l-10,13 z", m) for x in range(100, 600, 70) for y in (680, 800, 920)) + "".join(path(f"M{x},{y} l10,-13 l10,13 l-10,13 z", m) for x in range(1360, 1850, 70) for y in (680, 800, 920)) + "".join(line(1200, 700+i*42, 1270, 700+i*42, d, 9) for i in range(7)) + line(1200, 640, 1200, 990, d, 10) + line(1270, 640, 1270, 990, d, 10)
    + g(path("M-60,0 Q-66,-80 -20,-104 L20,-100 Q58,-60 74,0 Z", d) + circ(8, -128, 28, d) + path("M-14,-116 q-22,18 -16,56", "none", f'stroke="{d}" stroke-width="12" stroke-linecap="round"') + path("M-4,-78 Q44,-60 52,-34", "none", f'stroke="{b}" stroke-width="4"'), "translate(850,990)") + candle(1010, 990, .9, d) + border(d, m), (960, 800, 300))
b, l, m, d = ROSE
scene("hospital", ROSE,
    rect(140, 120, 1640, 760, l) + "".join(rect(x, 200, 300, 380, b) + rect(x+146, 200, 9, 380, l) + rect(x, 380, 300, 9, l) for x in (300, 810, 1320)),
    ground(880, m) + "".join(rect(x, 690, 420, 26, m) + rect(x, 600, 14, 290, m) + rect(x+410, 660, 14, 230, m) + rect(x+20, 650, 90, 44, m, 14) + path(f"M{x+90},692 q30,-52 150,-46 q120,0 160,46 z", m) for x in (180, 1300)),
    ground(960, d, 10, m) + rect(960, 700, 500, 34, d) + rect(960, 760, 14, 200, d) + rect(1446, 660, 14, 300, d) + rect(1340, 640, 110, 62, d, 18) + path("M980,704 q60,-74 230,-64 q100,4 150,64 z", d) + circ(1360, 616, 42, d) + rect(1322, 588, 78, 16, l, 4) + path("M1290,690 Q1180,640 1090,600", "none", f'stroke="{d}" stroke-width="28" stroke-linecap="round"') + person(840, 965, 600, d, l, "woman", A([(20, -60), (38, -60)], [(-14, -54), (-12, -40)]), "nurse", apron=True) + border(d, m), (960, 380, 460))
scene("newlife", ROSE,
    "".join(rect(x, y, w, 900-y, l) + "".join(rect(x+22+i*54, y+30+k*72, 28, 42, b) for i in range(int((w-30)/54)) for k in range(int((640-y)/72)+1)) for x, y, w in ((80, 300, 260), (360, 220, 230), (1180, 260, 250), (1450, 180, 230), (1700, 330, 200))),
    ground(830, m) + tree(700, 850, 540, m, b) + tree(1290, 850, 500, m, b) + rect(980, 740, 220, 14, m) + rect(980, 700, 220, 12, m) + rect(1000, 700, 12, 130, m) + rect(1168, 700, 12, 130, m),
    ground(950, d, 12, m) + person(800, 950, 600, d, l, "man", A([(16, -54), (22, -42)], [(-16, -52), (-18, -38)]), "cap") + line(712, 730, 690, 950, d, 9) + person(1000, 950, 570, d, l, "woman", A([(-16, -54), (-22, -44)], [(18, -56), (26, -46)]), "bun") + person(1190, 950, 300, d, l, "girl", A([(-18, -66), (-34, -86)], [(16, -48), (18, -36)])) + border(d, m), (960, 320, 520))
scene("silence", ROSE,
    rect(140, 120, 1640, 760, l) + winw(l, b) + "".join(rect(x, y, w, h, m) + rect(x+10, y+10, w-20, h-20, b) + circ(x+w/2, y+h*.42, w*.15, m) + path(f"M{x+w*.24},{y+h-12} q{w*.26},-{h*.44} {w*.52},0 z", m) for x, y, w, h in ((300, 240, 150, 180), (500, 290, 120, 140))),
    ground(890, m) + table(820, 900, 620, 260, m, l) + candle(1340, 642, 1.3, m, False) + candle(1240, 642, 1.3, m, False),
    ground(970, d, 10, m) + person(740, 970, 600, d, l, "old", A([(18, -58), (34, -58)], [(8, -54), (30, -54)]), "bun", lean=6) + g(rect(-110, -100, 220, 110, d, 6) + rect(-104, -122, 208, 26, d, 5) + rosette(0, -46, 34, l, 8, True, d), "translate(1060,640)") + border(d, m), (1400, 400, 380))
b, l, m, d = WARM
scene("candles", WARM,
    rect(140, 120, 1640, 760, l) + winw(l, b) + "".join(rect(1200+i*8, 580-(i*41 % 90), 40, 20+(i*41 % 90), l) for i in range(0, 50, 6)),
    ground(890, m) + table(480, 900, 960, 270, m, b),
    ground(980, d, 10, m) + "".join(g(rect(-34, -12, 68, 14, d, 3) + path("M-8,-12 q-14,-26 0,-50 q-16,-24 -6,-54 h28 q10,30 -6,54 q14,24 0,50 z", d) + ell(0, -118, 26, 8, d) + rect(-9, -200, 18, 80, b, 2), f"translate({x},632)") for x in (860, 1060)) + border(d, m), (960, 420, 520))

b, l, m, d = ("#f0dcb4", "#c79a6b", "#7d4a35", "#2f2230")
scene("menu", (b, l, m, d),
    path("M0,620 Q500,500 980,590 Q1450,680 1920,540 V1080 H0 Z", l) + "".join(house(x, y, w, h_, l, b, lit="#fff1c4") for x, y, w, h_ in ((980, 600, 190, 220), (1190, 625, 220, 250), (1430, 630, 170, 200), (1620, 600, 210, 250))) + "".join(bird(x, y, s_, l) for x, y, s_ in ((1100, 230, 1), (1230, 180, .8), (1330, 260, .7))),
    path("M0,820 Q500,700 1000,790 Q1500,880 1920,760 V1080 H0 Z", m) + house(1230, 830, 400, 430, m, b, lit="#ffe08a") + tree(1760, 800, 480, m, b) + tree(1080, 810, 330, m, b),
    path("M0,960 Q480,900 960,960 Q1440,1010 1920,940 V1080 H0 Z", d) + person(1010, 965, 300, d, l, "girl", A([(14, -48), (15, -36)], [(-14, -48), (-15, -36)]), None, braid=True) + rect(1042, 850, 46, 36, d, 4) + path("M1052,850 v-10 h26 v10", "none", f'stroke="{d}" stroke-width="6"') + "".join(path(f"M{x},{y} q-6,-60 -{k},-96 M{x},{y} q8,-50 {k},-80", "none", f'stroke="{d}" stroke-width="6" stroke-linecap="round"') for x, y, k in ((760, 940, 22), (1330, 980, 26), (1480, 985, 18), (1700, 965, 24))) + border(d, m), (1180, 330, 620))
