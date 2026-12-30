from core import *
HOC = "Assets/Sprites/Interiors/House of Culture/Art/"
NEW = "Assets/Sprites/Story/"
W, H, F = 1672, 941, 753
PLASTER, TRIM, WOOD, DARK = "#c9bd9e", "#e2d8bf", "#7a5138", "#4a3125"
TEAL, RED, GREEN = "#3f6b66", "#9c3b32", "#5d7f4a"

def light(x, y, w, l, op=.16): return poly([(x, y), (x+w, y), (x+w-l*.35, y+l), (x-l*.55, y+l)], "#fff3cf", f'opacity="{op}"')
def poster(x, y, w, h, c, kind):
    s = rect(x+3, y+4, w, h, "#000", 1, 'opacity=".12"') + rect(x, y, w, h, c) + rect(x+6, y+6, w-12, h-12, "none", 0, f'stroke="{TRIM}" stroke-width="2"')
    cx, cy = x+w/2, y+h*.42
    if kind == "note": s += ell(cx-12, cy+22, 11, 8, TRIM) + rect(cx-3, cy-28, 5, 50, TRIM) + path(f"M{cx+2},{cy-28} q24,8 20,32 q-6,-14 -20,-14 z", TRIM)
    if kind == "dance": s += circ(cx, cy-26, 10, TRIM) + poly([(cx, cy-18), (cx+26, cy+26), (cx-26, cy+26)], TRIM) + line(cx, cy-10, cx+28, cy-28, TRIM, 6) + line(cx, cy-10, cx-28, cy-28, TRIM, 6)
    if kind == "flower": s += rosette(cx, cy, w*.3, TRIM, 8, False)
    for i in range(3): s += rect(x+w*.22, y+h*(.74+.07*i), w*(.56-.1*i), 4, TRIM, 2, 'opacity=".8"')
    return s
def chair(x, y, s=1, c="#7a4e33"):
    b = rect(-24, -88, 8, 88, c, 2) + rect(14, -46, 7, 46, shade(c, .8), 2) + rect(-26, -50, 50, 9, shade(c, 1.12), 2)
    b += rect(-24, -88, 8, 40, c, 2) + rect(-28, -92, 14, 18, shade(c, 1.1), 3) + rect(-17, -42, 5, 42, shade(c, .74), 2)
    return g(b, f"translate({x},{y}) scale({s})")

# ---- House of Culture, west half ----
def hall_west():
    s = rect(0, 0, W, H, PLASTER) + rect(0, 0, W, 60, shade(PLASTER, .88)) + rect(0, 54, W, 12, TRIM) + rect(0, 70, W, 4, shade(PLASTER, .84))
    s += rect(0, F-190, W, 190, shade(PLASTER, .9)) + rect(0, F-194, W, 6, shade(PLASTER, .78))
    # tall hall, window
    s += arch_window(1218, 610, 170, 520)
    s += light(1218, 610, 170, 300, .13)
    # drying papercuts on a string
    s += path("M1420,300 Q1530,352 1640,296", "none", 'stroke="#6b5a48" stroke-width="2.5"')
    for i, (x, y, c) in enumerate(((1452, 320, RED), (1504, 332, "#e9dfc8"), (1556, 333, TEAL), (1606, 318, RED))):
        s += rect(x-3, y-8, 6, 14, "#b08a5a") + g(rosette(0, 30, 26, c, 6 if i % 2 else 8, True, PLASTER), f"translate({x},{y}) rotate({(-4, 3, -2, 5)[i]})")
    # foyer under the balcony (darker)
    by = 376
    s += rect(0, by, 836, F-by, shade(PLASTER, .84)) + rect(0, F-190, 836, 190, shade(PLASTER, .76)) + rect(0, F-194, 836, 6, shade(PLASTER, .66))
    # inner archway
    s += path(f"M806,{F} V{by+30} H918 V{F} Z", shade(PLASTER, .97)) + rect(796, by+34, 26, F-by-34, TRIM) + rect(904, by+34, 26, F-by-34, TRIM)
    s += path(archpath(826, F, 74, 330), shade(PLASTER, .7)) + rect(790, by+34, 146, 16, shade(TRIM, .92), 2)
    # open door with daylight
    s += rect(0, F-318, 112, 318, "#5b3d2c") + rect(0, F-304, 98, 304, "#d8e6df") + rect(0, F-90, 98, 90, "#9db48b") + circ(26, F-120, 44, "#7f9c6c") + rect(0, F-304, 98, 60, "#e9efe2", 0, 'opacity=".6"')
    s += poly([(98, F-304), (146, F-290), (146, F+14), (98, F)], "#74503a") + poly([(106, F-280), (138, F-270), (138, F-170), (106, F-172)], "#8a6147") + circ(136, F-140, 5, "#d1a954")
    s += poly([(0, F), (98, F), (220, F+80), (0, F+80)], "#fff3cf", 'opacity=".13"')
    # under-balcony furniture: posters, coat rack, costume rail
    s += poster(178, 470, 92, 126, RED, "note") + poster(286, 458, 104, 138, TEAL, "dance") + poster(620, 470, 92, 126, "#b98a3e", "flower")
    s += rect(424, 480, 176, 12, WOOD, 3) + "".join(circ(440+i*36, 498, 5, "#d1a954") for i in range(5))
    s += path("M430,500 q-14,60 -10,110 h42 q2,-60 -14,-110 z", "#58707a") + path("M506,500 q-14,50 -12,92 h40 q0,-54 -12,-92 z", "#8c5a4a")
    s += line(690, 560, 690, F, DARK, 7) + line(790, 560, 790, F, DARK, 7) + line(684, 562, 796, 562, DARK, 7)
    for x, c, d in ((706, "#efe6d2", RED), (736, RED, "#efe6d2"), (766, "#efe6d2", TEAL)):
        s += path(f"M{x-14},572 h28 l9,120 h-46 z", c) + "".join(rect(x-18, 640+k*14, 37, 5, d) for k in range(3)) + rect(x-16, 584, 8, 30, d) + rect(x+8, 584, 8, 30, d)
    # balcony
    s += rect(0, by-4, 846, 34, "#8a5e41") + rect(0, by+22, 846, 10, "#5e3e2c") + rect(0, by-8, 852, 9, "#a27353")
    for i in range(6): s += poly([(20+i*160, by+32), (44+i*160, by+32), (24+i*160, by+74), (20+i*160, by+74)], "#5e3e2c")
    for x, k in ((90, 1), (150, 1), (210, .96), (560, 1), (610, .95)): s += chair(x, by-8, k*1.1, "#8a5a3c")
    s += chair(120, by-70, 1, "#7a4e33") + "".join(g(rect(-9, -110, 18, 110, "#d9cba8", 6) + ell(0, -110, 9, 5, "#b7a780"), f"translate({700+i*24},{by-8}) rotate({-6+i*6})") for i in range(3))
    s += rect(0, by-88, 850, 10, "#8a5e41", 3)
    s += "".join(path(f"M{x},{by-78} q-9,18 0,34 q9,18 0,36", "none", 'stroke="#75503a" stroke-width="8"') for x in range(14, 850, 34)) + rect(838, by-96, 16, 92, "#8a5e41", 3)
    # pilaster at the seam
    s += rect(1606, 66, 66, F-66, TRIM) + rect(1600, 66, 72, 34, shade(TRIM, .93)) + rect(1600, F-44, 72, 44, shade(TRIM, .9)) + rect(1624, 112, 48, F-170, shade(TRIM, .95))
    s += baseboard(1600, F, PLASTER) + plank_floor(W, F, H-F, "#8b5b3e", 3)
    s += poly([(1080, F), (1260, F), (1010, H), (760, H)], "#fff3cf", 'opacity=".1"')
    return s
# ---- east half ----
def hall_east():
    s = rect(0, 0, W, H, PLASTER) + rect(0, 0, W, 60, shade(PLASTER, .88)) + rect(0, 54, W, 12, TRIM) + rect(0, 70, W, 4, shade(PLASTER, .84))
    s += rect(0, F-190, W, 190, shade(PLASTER, .9)) + rect(0, F-194, W, 6, shade(PLASTER, .78))
    s += arch_window(224, 610, 170, 520, bricked=.33) + arch_window(600, 610, 170, 520) + light(224, 440, 170, 420, .12) + light(600, 610, 170, 300, .13)
    # rushnyk over a frame between the windows
    s += frame(446, 330, 100, 130, circ(496, 386, 26, "#c9b892") + path("M462,452 q34,-52 68,0 z", "#9a876a"))
    s += path("M432,322 q64,-34 128,0 l6,176 h-24 l-6,-150 q-40,-18 -80,0 l-6,150 h-24 z", "#f1ead9") + "".join(rect(x, 462+k*11, 24, 5, RED) for x in (426, 542) for k in range(3))
    s += rect(0, 66, 62, F-66, TRIM) + rect(0, 66, 70, 34, shade(TRIM, .93)) + rect(0, F-44, 70, 44, shade(TRIM, .9)) + rect(0, 112, 44, F-170, shade(TRIM, .95))
    s += baseboard(1000, F, PLASTER)
    for x in range(160, 840, 62): s += chair(x, F-2, 1.05, "#7a4e33")
    # stage
    sx, st = 1010, F-66
    # plastered arch: subtle outline, slightly different plaster, hairline cracks
    ax, aw = 1200, 280
    s += path(archpath(ax-18, 312, aw+36, 254), shade(PLASTER, .9)) + path(archpath(ax, 312, aw, 236), shade(PLASTER, 1.28)) + path(archpath(ax, 312, aw, 236), "none", f'stroke="{shade(PLASTER,.74)}" stroke-width="4" stroke-dasharray="90 6 40 10"')
    s += path("M1262,300 l14,-46 l-8,-30 l20,-40", "none", f'stroke="{shade(PLASTER,.8)}" stroke-width="2.5"') + path("M1420,220 l-22,34 l10,28", "none", f'stroke="{shade(PLASTER,.8)}" stroke-width="2.5"')
    # curtain
    s += rect(1052, 336, W-1052, 22, DARK, 4)
    for i, x in enumerate(range(1060, W+20, 34)): s += path(f"M{x},350 h36 v{st-350} q-18,10 -36,0 z", (RED, shade(RED, .86), shade(RED, 1.1))[i % 3])
    s += path(f"M1056,350 h{W-1056} v40 " + "".join(f"q-28,34 -56,0 " for _ in range(11)) + "z", shade(RED, .78))
    s += "".join(rect(1056, 384+k*0, W-1056, 4, "#c99b4c") for k in range(1))
    s += rect(sx, st, W-sx, 66, "#7a4e33") + rect(sx-8, st-6, W-sx+8, 14, "#a06d49") + "".join(line(x, st+10, x, F, "#64402b", 3) for x in range(sx+50, W, 74))
    s += rect(sx-44, F-22, 44, 22, "#8b5b3e") + rect(sx-22, F-44, 22, 22, "#96654a")
    s += rect(1560, st-150, 10, 150, DARK) + rect(1544, st-10, 42, 8, DARK) + ell(1565, st-160, 13, 18, "#55565a")
    s += plank_floor(W, F, H-F, "#8b5b3e", 8)
    s += poly([(140, F), (300, F), (60, H), (-160, H)], "#fff3cf", 'opacity=".1"') + poly([(480, F), (650, F), (400, H), (150, H)], "#fff3cf", 'opacity=".1"')
    return s
art(HOC+"C2_hall_west.png", W, H, hall_west(), 2)
art(HOC+"C3_hall_east.png", W, H, hall_east(), 2)

# ---- facades (door exactly centred) ----
def facade_hoc():
    w, h = 1500, 1060; wall = "#d3c29c"; roof = "#6d4336"; gy = 1040; s = ""
    s += poly([(90, 330), (240, 130), (1260, 130), (1410, 330)], roof) + poly([(90, 330), (240, 130), (300, 130), (170, 330)], shade(roof, 1.14)) + rect(70, 322, 1360, 26, shade(roof, .8), 4)
    s += "".join(line(150+i*50, 318, 262+i*41, 140, shade(roof, .88), 2) for i in range(24))
    s += rect(120, 346, 1260, gy-346, wall) + rect(120, 346, 1260, 22, shade(wall, .82)) + rect(120, gy-90, 1260, 90, shade(wall, .74)) + rect(120, gy-96, 1260, 9, TRIM)
    # raised centre with a curved parapet
    s += path("M540,346 V210 Q560,120 650,118 Q690,40 750,34 Q810,40 850,118 Q940,120 960,210 V346 Z", shade(wall, 1.12)) + path("M526,222 Q548,104 644,102 Q686,24 750,18 Q814,24 856,102 Q952,104 974,222 L956,222 Q936,122 850,122 Q808,46 750,42 Q692,46 650,122 Q564,122 544,222 Z", shade(roof, .92))
    s += circ(750, 190, 50, TRIM) + circ(750, 190, 40, "#a9c8cf") + "".join(g(rect(-2, -40, 4, 80, "#7a5a40"), f"translate(750,190) rotate({a})") for a in (0, 60, 120)) + circ(750, 190, 40, "none", 'stroke="#7a5a40" stroke-width="5"')
    s += rect(540, 346, 420, gy-346, shade(wall, 1.12)) + rect(540, 338, 420, 14, TRIM)
    for x in (540, 924, 120, 1344): s += rect(x, 352, 36, gy-352, TRIM) + rect(x-6, 352, 48, 16, shade(TRIM, .92)) + rect(x-6, gy-100, 48, 100, shade(TRIM, .86))
    s += arch_window(204, 860, 110, 430) + arch_window(382, 860, 110, 430, bricked=.36) + arch_window(1008, 860, 110, 430, bricked=.0) + arch_window(1186, 860, 110, 430)
    s += arch_window(608, 700, 60, 200, sill=True) + arch_window(832, 700, 60, 200)
    # worn plaster
    for x, y, a in ((180, 930, 40), (470, 420, 26), (1330, 520, 30), (980, 960, 24)): s += path(f"M{x},{y} q{a},-{a*.6} {a*1.6},0 q{a*.5},{a*.7} -{a*.6},{a*.8} q-{a},{a*.2} -{a},-{a*.8} z", shade(wall, .9))
    # sign, steps, door
    s += rect(612, 372, 276, 62, "#000", 6, 'opacity=".12" transform="translate(4,6)"') + rect(612, 372, 276, 62, TEAL, 6) + rect(619, 379, 262, 48, "none", 4, f'stroke="{TRIM}" stroke-width="2"') + text(750, 413, "Будинок культури", 28, "#f3ead6")
    s += path(archpath(672, gy-36, 156, 330), TRIM) + path(archpath(688, gy-36, 124, 304), "#4a2f22") + path(archpath(694, gy-36, 54, 262), "#7a4a33", 'transform="translate(0,0)"')
    s += f'<clipPath id="dc"><path d="{archpath(692, gy-36, 116, 298)}"/></clipPath>' + g(rect(692, gy-340, 57, 304, "#80503a") + rect(751, gy-340, 57, 304, "#80503a") + "".join(rect(x, y, 38, 86, "#6b412f", 3) for x in (702, 761) for y in (gy-146, gy-246)), "", 'clip-path="url(#dc)"') + circ(743, gy-160, 5, "#d1a954") + circ(757, gy-160, 5, "#d1a954")
    s += g(rect(-4, -17, 8, 34, "#8f805f", 2), f"translate(820,{gy-196}) rotate(-16)")
    s += rect(640, gy-36, 220, 18, "#b7aa8b", 2) + rect(616, gy-18, 268, 20, "#a89b7d", 2)
    s += line(900, gy-150, 900, gy-250, DARK, 5) + path(f"M890,{gy-250} h22 l5,30 h-32 z", "#e9c876")
    return w, h, s
w, h, s = facade_hoc(); art(HOC+"C1_facade.png", w, h, s, 1.36)

def facade_college():
    w, h = 1300, 900; wall = "#b9705a"; gy = 884; s = ""
    s += poly([(60, 250), (170, 96), (1130, 96), (1240, 250)], "#4c5a5c") + poly([(60, 250), (170, 96), (224, 96), (130, 250)], "#5f7072") + rect(44, 242, 1212, 22, "#3e4a4c", 4)
    s += rect(90, 262, 1120, gy-262, wall) + rect(90, 262, 1120, 18, shade(wall, .8)) + rect(90, gy-70, 1120, 70, "#8d8577")
    rnd = random.Random(5)
    for _ in range(90): x, y = rnd.uniform(110, 1170), rnd.uniform(300, gy-90); s += rect(x, y, 26, 9, shade(wall, rnd.choice((.92, 1.08))), 1)
    s += rect(90, 560, 1120, 14, TRIM)
    s += poly([(500, 262), (650, 150), (800, 262)], wall) + poly([(480, 266), (650, 138), (820, 266), (798, 266), (650, 156), (502, 266)], TRIM) + circ(650, 222, 22, "#a9c8cf") + circ(650, 222, 22, "none", f'stroke="{TRIM}" stroke-width="6"')
    for x in (150, 290, 430, 800, 940, 1080):
        for y in (520, 790): s += rect(x-8, y-172, 86, 178, TRIM, 2) + rect(x, y-164, 70, 162, "#a9c8cf") + poly([(x, y-60), (x+70, y-140), (x+70, y-110), (x, y-26)], "#d3e6e4", 'opacity=".6"') + rect(x+32, y-164, 5, 162, "#efe6d2") + rect(x, y-110, 70, 5, "#efe6d2") + rect(x-12, y, 94, 9, shade(TRIM, .9))
    for x, c in ((290, RED), (940, TEAL)): s += rosette(x+35, 712, 24, c, 8, True, "#a9c8cf")
    s += rect(540, 580, 220, 50, "#000", 5, 'opacity=".14" transform="translate(4,5)"') + rect(540, 580, 220, 50, "#efe6d2", 5) + text(650, 613, "Коледж мистецтв", 24, "#4a3125")
    s += rect(576, 640, 148, gy-640-20, TRIM, 3) + rect(590, 654, 120, gy-654-20, "#3f5f5a") + rect(648, 654, 4, gy-674, "#2e4744") + "".join(rect(x, 668, 40, 74, "#a9c8cf", 2) for x in (600, 660)) + circ(642, 790, 5, "#d1a954") + circ(658, 790, 5, "#d1a954")
    s += rect(552, gy-20, 196, 20, "#a89b7d", 2)
    # mural of folk flowers beside the door (students' work)
    for x, y, c, r in ((180, 838, "#e6c15e", 18), (1128, 838, "#e6c15e", 18)): s += rosette(x, y-10, r, c, 6, False)
    return w, h, s
w, h, s = facade_college(); art(NEW+"World/college_facade.png", w, h, s, 1.4)

def facade_library():
    w, h = 1000, 760; wall = "#d9cda6"; gy = 744; s = ""
    s += poly([(40, 300), (150, 110), (850, 110), (960, 300)], "#8a4a37") + poly([(40, 300), (150, 110), (206, 110), (112, 300)], "#9d5a44") + "".join(line(100+i*46, 294, 190+i*36, 116, "#7a3f2f", 2) for i in range(18)) + rect(24, 292, 952, 20, "#6b3728", 4)
    s += rect(700, 60, 56, 120, "#a8694f") + rect(692, 50, 72, 18, "#8a4a37", 2)
    s += rect(70, 310, 860, gy-310, wall) + rect(70, gy-64, 860, 64, "#a3977c") + rect(70, 310, 860, 14, shade(wall, .84))
    for x in (130, 270, 650, 790):
        s += rect(x-26, 400, 24, 190, TEAL, 2) + rect(x+92, 400, 24, 190, TEAL, 2) + "".join(rect(xx, 410+k*24, 16, 4, "#2f524e") for xx in (x-22, x+96) for k in range(7))
        s += rect(x-4, 394, 98, 202, TRIM, 2) + rect(x+4, 402, 82, 186, "#c9b27a") + rect(x+4, 402, 82, 186, "#ffe3a0", 0, 'opacity=".45"') + rect(x+42, 402, 5, 186, "#efe6d2") + rect(x+4, 470, 82, 5, "#efe6d2")
        for i, c in enumerate((RED, TEAL, "#7a5138", "#b98a3e", RED, "#58707a")): s += rect(x+10+i*12, 556-(i*7 % 13), 10, 32+(i*7 % 13), c)
        s += rect(x-10, 594, 110, 10, shade(TRIM, .9)) + rect(x, 604, 90, 14, "#8a5e41", 2) + "".join(circ(x+12+i*17, 600, 9, (RED, "#e6c15e", "#d98a7a")[i % 3]) for i in range(5))
    s += rect(396, 344, 208, 46, TEAL, 4) + rect(402, 350, 196, 34, "none", 3, f'stroke="{TRIM}" stroke-width="2"') + text(500, 376, "Бібліотека", 26, "#f3ead6")
    s += rect(424, 420, 152, gy-436, TRIM, 3) + rect(438, 434, 124, gy-450, "#7a4a33", 2) + rect(452, 448, 96, 90, "#ffe3a0", 2) + rect(498, 448, 4, 90, "#7a4a33") + "".join(rect(452, 556+k*66, 96, 52, "#69402d", 3) for k in range(2)) + circ(550, 590, 5, "#d1a954")
    s += rect(400, gy-16, 200, 16, "#a89b7d", 2)
    return w, h, s
w, h, s = facade_library(); art(NEW+"World/library_facade.png", w, h, s, 1.4)

# ---- interiors of the college and the library (one camera view each) ----
def easel(x, y, art_, s=1):
    b = line(-34, 0, -8, -170, WOOD, 8) + line(34, 0, 8, -170, WOOD, 8) + line(0, -10, 0, -176, shade(WOOD, .8), 7) + rect(-46, -72, 92, 8, shade(WOOD, 1.1), 2)
    return g(b + rect(-40, -164, 80, 92, "#efe6d2") + art_, f"translate({x},{y}) scale({s})")
def college():
    wall = "#c4bfa6"; s = rect(0, 0, W, H, wall) + rect(0, 0, W, 44, shade(wall, .86)) + rect(0, 42, W, 8, TRIM)
    s += rect(0, F-210, W, 210, "#7f9488") + rect(0, F-216, W, 8, shade("#7f9488", .8))
    s += rect(20, F-330, 150, 330, TRIM, 3) + rect(34, F-314, 122, 314, "#3f5f5a") + rect(92, F-314, 4, 314, "#2e4744") + "".join(rect(x, F-296, 42, 90, "#a9c8cf", 2) for x in (44, 102)) + circ(86, F-150, 5, "#d1a954")
    for x in (520, 1010):
        s += rect(x-10, 128, 220, 330, TRIM, 3) + rect(x, 138, 200, 310, "#a9c8cf") + rect(x, 350, 200, 98, "#9db48b", 0, 'opacity=".7"') + circ(x+40, 350, 40, "#7f9c6c", 'opacity=".9"') + poly([(x, 330), (x+200, 160), (x+200, 230), (x, 400)], "#d3e6e4", 'opacity=".5"') + "".join(rect(x+k, 138, 5, 310, "#efe6d2") for k in (64, 131)) + rect(x, 236, 200, 5, "#efe6d2") + rect(x-20, 456, 240, 14, TRIM, 2) + light(x, 470, 200, 280, .13)
    # students' papercuts
    s += "".join(frame(x, y, 104, 104, rosette(x+52, y+52, 36, c, n, True, "#e9dfc8")) for x, y, c, n in ((214, 150, RED, 8), (338, 190, TEAL, 6), (240, 286, "#4a3125", 10), (366, 318, RED, 6)))
    # the archive cupboard (register) with an old class photo above
    cx = 1330
    s += rect(cx, F-350, 210, 350, "#6b4630", 3) + rect(cx-8, F-362, 226, 18, "#7d5439", 3) + "".join(rect(cx+12+i*96, F-334, 88, 170, "#a9b9ae", 2) + rect(cx+12+i*96, F-334, 88, 170, "none", 2, 'stroke="#553625" stroke-width="7"') for i in (0, 1))
    for r in range(3):
        for k in range(12): s += rect(cx+20+k*14+(10 if k > 5 else 0), F-322+r*54, 11, 42, (RED, TEAL, "#b98a3e", "#58707a", "#8c5a4a")[(k*3+r) % 5])
        s += rect(cx+16, F-280+r*54, 178, 5, "#553625")
    s += "".join(rect(cx+14+i*94, F-146, 86, 130, "#7d5439", 3) + circ(cx+(90 if i == 0 else 118), F-84, 5, "#d1a954") for i in (0, 1))
    s += frame(1330, 210, 210, 146, rect(1342, 222, 186, 122, "#b8aa8c") + "".join(circ(1360+i*21, 268, 8, "#7d6d54") + rect(1352+i*21, 276, 17, 20, "#6b5c46", 3) for i in range(8)) + "".join(circ(1370+i*21, 300, 8, "#8a795e") + rect(1362+i*21, 308, 17, 24, "#75664e", 3) for i in range(7)))
    s += baseboard(W, F, "#7f9488") + plank_floor(W, F, H-F, "#96694a", 5)
    s += easel(250, F-4, rosette(0, -118, 30, TEAL, 8, True, "#efe6d2")) + easel(1190, F-4, circ(0, -122, 22, "#d98a4a") + path("M-34,-84 q34,-30 68,0 v10 h-68 z", GREEN))
    s += plant(452, F-2, 1.25) + plant(1600, F-2, 1.4, "#4f7350")
    # work table
    s += rect(640, F-104, 300, 14, "#a4754f", 3) + rect(660, F-90, 12, 90, "#7a5138") + rect(908, F-90, 12, 90, "#7a5138") + rect(690, F-114, 70, 10, RED) + rect(700, F-122, 66, 8, "#efe6d2") + rect(860, F-140, 34, 36, "#58707a", 4) + "".join(line(866+i*8, F-140, 862+i*11, F-176, (WOOD, "#b98a3e", RED)[i % 3], 4) for i in range(4))
    return s
art(NEW+"World/college_interior.png", W, H, college(), 2)

def books(x, y, w, h, seed):
    rnd = random.Random(seed); s = ""; cx = x+4
    cols = (RED, TEAL, "#7a5138", "#b98a3e", "#58707a", "#8c5a4a", "#6d7f58", "#cdb98c", "#55433a")
    while cx < x+w-14:
        bw = rnd.uniform(9, 20); bh = h*rnd.uniform(.66, .93)
        if rnd.random() < .06: cx += 22; continue
        c = rnd.choice(cols); s += rect(cx, y+h-bh, bw, bh, c, 1) + rect(cx, y+h-bh*.8, bw, 3, shade(c, 1.35)) ; cx += bw+1.5
    return s
def shelf(x, w, top, rows, seed):
    rh = (F-top-16)/rows; s = rect(x-10, top-14, w+20, F-top+14, "#5e3e2c", 3) + rect(x, top, w, F-top-14, "#3f2a1f")
    for r in range(rows): s += books(x, top+r*rh, w, rh-9, seed*31+r) + rect(x, top+(r+1)*rh-9, w, 9, "#7d5439")
    return s + rect(x-16, top-26, w+32, 14, "#7d5439", 3)
def library():
    wall = "#bfa983"; s = rect(0, 0, W, H, wall) + rect(0, 0, W, 50, "#5e4030") + "".join(rect(x, 0, 40, 74, "#4a3125") for x in (190, 640, 1090, 1540))
    s += rect(20, F-330, 150, 330, "#5e3e2c", 3) + rect(34, F-316, 122, 316, "#7a4a33") + rect(48, F-300, 94, 120, "#d8e6df", 2) + rect(93, F-300, 4, 120, "#7a4a33") + rect(48, F-160, 94, 140, "#69402d", 3) + circ(146, F-160, 6, "#d1a954")
    s += shelf(230, 320, 150, 6, 1) + shelf(980, 300, 150, 6, 2) + shelf(1320, 300, 150, 6, 3)
    # window with a deep sill
    s += rect(640, 150, 260, 320, "#7d5439", 4) + rect(654, 164, 232, 292, "#cfe0d6") + rect(654, 360, 232, 96, "#9db48b") + circ(700, 356, 40, "#7f9c6c") + circ(846, 366, 34, "#6f8f62") + rect(767, 164, 7, 292, "#7d5439") + rect(654, 270, 232, 7, "#7d5439") + rect(622, 466, 296, 18, "#8f6245", 3) + light(654, 484, 232, 270, .2)
    s += path("M632,146 h50 q8,150 -34,300 h-20 z", "#8f4a3c") + path("M908,146 h-50 q-8,150 34,300 h20 z", "#8f4a3c") + rect(612, 138, 316, 12, "#4a3125", 6)
    s += plant(690, 468, .8) + rect(790, 440, 64, 10, RED) + rect(796, 430, 58, 10, TEAL)
    # ladder on the shelf
    s += line(1060, F, 1108, 160, "#a4754f", 10) + line(1140, F, 1172, 160, "#a4754f", 10) + "".join(line(1064+i*6.4, F-60-i*76, 1140+i*4.4, F-60-i*76, "#a4754f", 8) for i in range(7))
    s += baseboard(230, F, wall) + plank_floor(W, F, H-F, "#7d5138", 12)
    s += ell(770, F+70, 330, 46, "#8f4a3c") + ell(770, F+70, 300, 38, "none", 'stroke="#d8c08a" stroke-width="4"') + ell(770, F+70, 250, 28, "none", 'stroke="#3f6b66" stroke-width="6"')
    # reading table: lamp, notebook under glass
    s += rect(610, F-112, 330, 16, "#8a5a3c", 3) + rect(630, F-96, 14, 96, "#64402b") + rect(906, F-96, 14, 96, "#64402b") + rect(616, F-96, 318, 20, "#75492f")
    s += rect(660, F-120, 60, 9, "#d8c08a") + rect(666, F-128, 54, 8, TEAL)
    s += rect(862, F-176, 8, 64, "#b98a3e") + ell(866, F-114, 24, 6, "#b98a3e") + path(f"M826,{F-176} q40,-56 80,0 z", "#4f7a5c") + circ(866, F-176, 9, "#ffe9b0")
    s += circ(866, F-150, 150, "url(#lamp)")
    return s
art(NEW+"World/library_interior.png", W, H, library(), 2, defs='<radialGradient id="lamp"><stop offset="0" stop-color="#ffe3a0" stop-opacity=".45"/><stop offset="1" stop-color="#ffe3a0" stop-opacity="0"/></radialGradient>')

# ---- props ----
def desk():
    s = rect(10, 130, 580, 26, "#8a5a3c", 4) + rect(28, 156, 544, 230, "#75492f") + "".join(rect(400, 174+k*70, 150, 58, "#8a5a3c", 4) + circ(475, 203+k*70, 6, "#d1a954") for k in range(3)) + rect(50, 174, 320, 196, "#69402d", 4)
    s += rect(60, 88, 96, 42, "#3b3b3f", 8) + path("M52,92 q56,-44 112,0 l-8,14 q-48,-26 -96,0 z", "#2b2b2f") + circ(108, 112, 13, "#8b8b90") + circ(108, 112, 5, "#2b2b2f")
    s += path("M430,130 v-44 q0,-22 30,-22 q30,0 30,22 v44 z", "#b9c2c4") + path("M490,86 q34,-2 26,30", "none", 'stroke="#b9c2c4" stroke-width="9"') + path("M430,96 l-24,-14", "none", 'stroke="#b9c2c4" stroke-width="10"') + rect(450, 54, 20, 12, "#3b3b3f", 4)
    s += "".join(rect(210+k*5, 122-k*7, 130, 8, ("#efe6d2", "#d8c08a", "#efe6d2")[k]) for k in range(3)) + rect(360, 100, 30, 30, RED, 4)
    return s
art(HOC+"C4a_oksana_desk.png", 600, 390, desk())
def table():
    s = rect(10, 150, 680, 26, "#a4754f", 5) + rect(40, 176, 26, 236, "#7a5138") + rect(634, 176, 26, 236, "#7a5138") + rect(50, 300, 600, 16, "#8a5e41")
    s += "".join(rect(60+k*4, 142-k*9, 130, 9, c) for k, c in enumerate((RED, "#efe6d2", TEAL, "#b98a3e", RED)))
    s += g(rosette(0, 0, 66, RED, 8, True, "#efe6d2"), "translate(350,86)") + rect(276, 138, 150, 12, "#efe6d2") + line(350, 150, 350, 138, "#7a5138", 6)
    s += g(circ(-16, 26, 13, "none", 'stroke="#3f6b66" stroke-width="8"') + circ(16, 26, 13, "none", 'stroke="#3f6b66" stroke-width="8"') + poly([(-8, 14), (12, -52), (4, -54), (-14, 8)], "#c7ccce") + poly([(8, 14), (-12, -52), (-4, -54), (14, 8)], "#dfe3e4"), "translate(520,126) rotate(74)")
    s += rect(600, 96, 54, 54, "#58707a", 6) + "".join(line(610+k*9, 98, 604+k*13, 48, ("#b98a3e", RED, WOOD, "#efe6d2")[k], 6) for k in range(4))
    return s
art(HOC+"C4b_workshop_table.png", 700, 415, table())
def stand():
    s = poly([(20, 70), (280, 70), (262, 116), (38, 116)], "#8a5a3c") + rect(130, 116, 40, 260, "#75492f") + poly([(70, 416), (230, 416), (190, 370), (110, 370)], "#64402b")
    s += path("M150,70 Q90,36 24,58 V22 Q90,2 150,34 Z", "#efe6d2") + path("M150,70 Q210,36 276,58 V22 Q210,2 150,34 Z", "#e2d6bb") + "".join(line(44, 34+k*9, 128, 38+k*8, "#a89878", 2) + line(172, 38+k*8, 256, 34+k*9, "#a89878", 2) for k in range(3))
    return s
art(HOC+"C4c_book_stand.png", 300, 420, stand())
def well():
    s = poly([(20, 150), (250, 20), (480, 150), (440, 156), (250, 52), (60, 156)], "#6b4630") + poly([(40, 152), (250, 32), (250, 60), (70, 160)], "#7d5439")
    s += rect(86, 140, 22, 260, "#7a5138") + rect(392, 140, 22, 260, "#7a5138") + rect(80, 190, 340, 16, "#8a5e41", 7) + rect(410, 184, 40, 10, "#55433a", 4) + rect(440, 184, 10, 40, "#55433a", 4) + line(250, 200, 250, 300, "#cdb98c", 5) + path("M224,296 h52 l-7,48 h-38 z", "#8a8f91") + path("M226,298 q24,-34 48,0", "none", 'stroke="#6b7072" stroke-width="4"')
    s += "".join(rect(50+c*68+(34 if r % 2 else 0)-(30 if r % 2 else 0), 384+r*46, 64, 42, shade("#a89b87", (.92, 1.08, 1)[(c+r) % 3]), 8) for r in range(3) for c in range(6)) + rect(40, 372, 422, 18, "#8f836f", 6)
    return s
art(HOC+"C7_well.png", 500, 524, well())
def board():
    s = rect(56, 60, 22, 520, "#6b4630") + rect(402, 60, 22, 520, "#6b4630") + rect(30, 70, 420, 290, "#7d5439", 4) + rect(46, 86, 388, 258, "#a4754f") + poly([(10, 74), (240, 14), (470, 74), (456, 86), (240, 34), (24, 86)], "#4c5a5c")
    for x, y, w_, h_, c, a in ((64, 104, 100, 130, "#efe6d2", -3), (184, 100, 110, 84, RED, 2), (318, 108, 96, 122, "#d8c08a", 3), (190, 206, 104, 118, TEAL, -2), (80, 250, 90, 76, "#efe6d2", 4), (320, 250, 88, 70, "#efe6d2", -4)):
        ink = "#7d6d54" if c in ("#efe6d2", "#d8c08a") else "#efe6d2"
        s += g(rect(0, 0, w_, h_, c) + "".join(rect(12, 16+k*14, w_-24-(k % 3)*12, 5, ink, 2, 'opacity=".7"') for k in range(int(h_/14)-1)) + circ(w_/2, 6, 5, RED if c != RED else "#d1a954"), f"translate({x},{y}) rotate({a})")
    return s
art(HOC+"C7_notice_board.png", 480, 584, board())

# ---- close-ups 4:3 ----
def cu_doorpost():
    s = rect(0, 0, 800, 600, "#cdbb94") + rect(0, 0, 290, 600, "#5b3827") + "".join(rect(30, y, 210, 250, "#6b4430", 6) + rect(48, y+18, 174, 214, "#61402c", 4) for y in (30, 320)) + rect(276, 0, 26, 600, "#3a241a")
    s += rect(302, 0, 250, 600, "#ddd0ae") + rect(302, 0, 14, 600, "#b7aa88") + rect(536, 0, 16, 600, "#c2b48f")
    for x, y, a in ((360, 90, 40), (470, 480, 50), (340, 420, 26), (620, 180, 60), (700, 430, 46)): s += path(f"M{x},{y} q{a},-{a*.6} {a*1.6},0 q{a*.5},{a*.7} -{a*.6},{a*.8} q-{a},{a*.2} -{a},-{a*.8} z", "#c9ba94" if x > 552 else "#d0c29c")
    s += g(rect(-28, -118, 56, 236, "#bfb089", 12) + rect(-20, -108, 40, 216, "#7d6b4e", 9) + rect(-20, -108, 14, 216, "#5e4f38", 7) + circ(0, -92, 6, "#3f3424") + circ(0, 92, 6, "#3f3424"), "translate(424,290) rotate(-18)")
    return s + poly([(302, 0), (800, 0), (800, 240), (302, 520)], "#fff3cf", 'opacity=".14"')
art(HOC+"C5a_doorpost_closeup.png", 800, 600, cu_doorpost(), 1.5)
def cu_arch():
    p = "#c6b996"; s = rect(0, 0, 800, 600, p) + rect(0, 0, 800, 46, shade(p, .86)) + rect(0, 42, 800, 10, TRIM)
    s += path(archpath(170, 520, 460, 420), shade(p, .88)) + path(archpath(196, 520, 408, 392), "#d9cfb2") + path(archpath(196, 520, 408, 392), "none", 'stroke="#9c8d69" stroke-width="5" stroke-dasharray="120 8 60 12"')
    s += path("M196,520 V324 A204,204 0 0 1 300,146 L320,170 A180,180 0 0 0 226,324 V520 Z", "#a89a76", 'opacity=".55"')
    for d in ("M280,470 l20,-70 l-14,-44 l34,-66", "M520,210 l-26,50 l16,40 l-22,34", "M430,470 l8,-40 l24,-22"): s += path(d, "none", 'stroke="#a5976f" stroke-width="3"')
    for x, y in ((340, 300), (380, 300), (420, 300), (360, 322), (400, 322)): s += rect(x, y, 36, 18, "#b98d6d", 2)
    s += path("M330,292 q60,-16 140,4 q10,30 -6,50 q-70,14 -130,0 q-14,-28 -4,-54 z", "none", 'stroke="#d9cfb2" stroke-width="12"')
    s += "".join(path(f"M{x},548 h56 v60 h-56 z", (RED, shade(RED, .86))[i % 2]) for i, x in enumerate(range(0, 800, 54))) + rect(0, 536, 800, 16, DARK)
    return s + poly([(0, 60), (250, 52), (800, 420), (800, 540), (0, 300)], "#fff3cf", 'opacity=".16"')
art(HOC+"C5b_arch_closeup.png", 800, 600, cu_arch(), 1.5)
def scribble(x, y, w, seed, c="#6b5c86"):
    rnd = random.Random(seed); d = f"M{x},{y}"; cx = x
    while cx < x+w:
        st = rnd.uniform(7, 13); d += f" q{st/2:.1f},{rnd.uniform(-11,-3):.1f} {st:.1f},{rnd.uniform(-2,2):.1f}"; cx += st
        if rnd.random() < .16: cx += 10; d += f" M{cx:.1f},{y}"
    return path(d, "none", f'stroke="{c}" stroke-width="2.4" stroke-linecap="round"')
def cu_book():
    s = rect(0, 0, 800, 600, "#7a5138") + "".join(line(0, y, 800, y+6, "#6b4630", 3) for y in (120, 260, 430, 560)) + rect(28, 34, 744, 536, "#5a2f2a", 14) + path("M400,60 Q220,26 48,50 V548 Q220,524 400,556 Z", "#f1e7cd") + path("M400,60 Q580,26 752,50 V548 Q580,524 400,556 Z", "#ece0c3") + path("M400,60 Q372,54 350,52 V550 Q372,552 400,556 Z", "#d9caa6") + path("M400,60 Q428,54 440,52 V550 Q428,552 400,556 Z", "#d2c29c")
    for i, (y, w_, c) in enumerate(((96, 250, "#4d5d86"), (122, 200, "#4d5d86"), (176, 262, "#6b4a3a"), (202, 240, "#6b4a3a"), (228, 120, "#6b4a3a"), (290, 230, "#4a6b52"), (316, 160, "#4a6b52"), (384, 260, "#4d5d86"), (410, 246, "#4d5d86"), (436, 150, "#4d5d86"), (496, 210, "#6b4a3a"))): s += scribble(78, y, w_, i, c)
    s += scribble(450, 88, 230, 31, "#4a6b52") + scribble(450, 112, 150, 32, "#4a6b52") + scribble(450, 510, 220, 33, "#4d5d86")
    return s
art(HOC+"C5c_book_closeup.png", 800, 600, cu_book(), 1.5)
