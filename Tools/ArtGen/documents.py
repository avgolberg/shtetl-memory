from core import *
R = "Assets/Resources/Story/"
INK, PAPER = "#4a3a2e", "#efe3c6"
def paper(w, h, c=PAPER, seed=1, r=6):
    rnd = random.Random(seed); s = rect(8, 12, w-16, h-16, "#2a160c", r, 'opacity=".28"') + rect(6, 4, w-14, h-14, c, r)
    s += "".join(circ(rnd.uniform(30, w-40), rnd.uniform(30, h-40), rnd.uniform(1.5, 4), shade(c, .9)) for _ in range(40))
    s += "".join(ell(rnd.uniform(w*.22, w*.76), rnd.uniform(h*.25, h*.7), rnd.uniform(w*.05, w*.16), rnd.uniform(h*.06, h*.2), shade(c, .93), 'opacity=".35" clip-path="url(#pc)"') for _ in range(5))
    return s
def pdef(w, h): return f'<clipPath id="pc"><rect x="6" y="4" width="{w-14}" height="{h-14}" rx="6"/></clipPath>'
# Search documents: the rows are laid out and lettered in Unity
def register():
    w, h = 1500, 960; s = rect(0, 0, w, h, "#5a2f2a", 18) + rect(22, 18, w-44, h-36, PAPER, 6) + rect(w/2-26, 18, 52, h-36, "#d6c7a2") + rect(w/2-3, 18, 6, h-36, "#b9a87f")
    for x0 in (60, w/2+50):
        s += line(x0, 150, x0+620, 150, "#9c3b32", 3) + "".join(line(x0, y, x0+620, y, "#9db0b8", 1.6) for y in range(226, 880, 82))
    return s + circ(w-150, h-120, 58, "none", 'stroke="#58707a" stroke-width="5" opacity=".5"') + circ(w-150, h-120, 44, "none", 'stroke="#58707a" stroke-width="3" opacity=".5"')
art(R+"Docs/register.png", 1500, 960, register())
def notebook():
    w, h = 1500, 960; s = rect(0, 0, w, h, "#2f3b38", 22) + rect(18, 16, w-36, h-32, "#e6d5ab", 8) + rect(w/2-20, 16, 40, h-32, "#c9b684") + "".join(circ(w/2, 90+i*110, 5, "#5e3e2c") + line(w/2, 90+i*110, w/2, 150+i*110, "#5e3e2c", 2) for i in range(8))
    for x0 in (60, w/2+40): s += "".join(line(x0, y, x0+630, y, "#c4af7a", 1.4) for y in range(144, 900, 41))
    return s + path("M1180,16 q80,90 302,70 v-70 z", "#a98a55", 'opacity=".35"') + circ(230, 800, 46, "none", 'stroke="#8a5e41" stroke-width="9" opacity=".18"')
art(R+"Docs/notebook.png", 1500, 960, notebook())
# Evidence cards 4:3 ----------------------------------------------------------
def card(name, body, c="#c9b892", defs=""): art(R+f"Evidence/{name}.png", 640, 480, rect(0, 0, 640, 480, c) + "".join(line(0, y, 640, y+8, shade(c, .93), 3) for y in range(30, 480, 74)) + body, 1, defs=pdef(640, 480)+defs)
card("habits", ell(320, 300, 200, 34, "#7a5138") + ell(320, 262, 190, 56, "#e6cf9a") + ell(320, 254, 180, 48, "#f0dfb4") + "".join(circ(320+dx*26-(dy % 2)*13, 254+dy*13, 3.6, "#b98a4e") for dx in range(-5, 6) for dy in range(-2, 3)) + "".join(ell(320+x, 254+y, 16, 6, "#d1a562", 'opacity=".6"') for x, y in ((-90, 8), (60, -14), (110, 14), (-20, 24))) + rect(460, 110, 24, 90, "#efe6d2", 3) + path("M472,110 q-12,-18 0,-40 q12,20 0,40 z", "#f2b75a") + rect(446, 196, 52, 16, "#b98a3e", 4))
def passport(): return g(paper(520, 340, "#e8dcbc", 3), "translate(60,70)") + rect(96, 118, 130, 164, "#b9aa88") + circ(161, 176, 32, "#8a7a60") + path("M108,282 q53,-90 106,0 z", "#75664e") + path("M130,172 q-4,-46 32,-44 q36,0 32,42 q-12,-22 -32,-22 q-22,0 -32,24 z", "#5e503c") + "".join(rect(250, 128+i*42, w_, 5, "#a89878", 2) for i, w_ in enumerate((270, 270, 270, 200))) + circ(478, 326, 44, "none", 'stroke="#6b5c86" stroke-width="5" opacity=".6"') + circ(478, 326, 32, "none", 'stroke="#6b5c86" stroke-width="3" opacity=".6"')
card("passport", passport() + text(250, 122, "ЗОЛОТАРЬОВА", 24, INK, "Times New Roman", "start") + text(250, 164, "Фаїна Анатоліївна", 24, INK, "Times New Roman", "start") + text(250, 206, "1922, м. Ладанівка", 24, INK, "Times New Roman", "start"))
card("envelope", g(paper(500, 320, "#e3d1a4", 7) + path("M6,4 L246,176 L486,4", "none", 'stroke="#c2ad7c" stroke-width="4"') + circ(246, 168, 34, "#8f3a30") + circ(246, 168, 24, "#a84a3d") + text(246, 256, "צו מײַן טאַטן", 40, "#3d4a6e", "David", "middle", 'font-weight="bold"'), "translate(70,84) rotate(-3 250 160)"))
card("letter", "".join(g(paper(300, 390, c, i) + "".join(rect(36, 50+k*28, 228-(k*37 % 60), 4, "#3d4a6e", 2, 'opacity=".55"') for k in range(11)), f"translate({x},{y}) rotate({a})") for i, (x, y, a, c) in enumerate(((90, 60, -6, "#e6d7b0"), (250, 40, 5, "#efe3c6")))))
card("register", g(rect(0, 0, 520, 340, "#5a2f2a", 10) + rect(12, 10, 496, 320, PAPER, 4) + rect(252, 10, 16, 320, "#d6c7a2") + "".join(rect(x, 60+k*32, 190, 4, "#6b5c86", 2, 'opacity=".6"') for x in (36, 290) for k in range(8)) + rect(280, 142, 214, 30, "#f0c95a", 3, 'opacity=".55"'), "translate(60,70)"))
card("notebook", g(rect(0, 0, 520, 340, "#2f3b38", 12) + rect(12, 10, 496, 320, "#e6d5ab", 4) + rect(252, 10, 16, 320, "#c9b684") + "".join(rect(x, 50+k*34, 190-(k*53 % 70), 5, INK, 2, 'opacity=".6"') for x in (36, 290) for k in range(8)) + rect(280, 108, 214, 30, "#f0c95a", 3, 'opacity=".55"'), "translate(60,70)"))
card("semen_words", rect(70, 50, 500, 380, "#ddd0ae") + rect(200, 110, 240, 220, "#a89a76") + "".join(rect(204+c*48+(24 if r % 2 else 0), 114+r*24, 44, 20, "#b98d6d", 1) for r in range(9) for c in range(5) if 204+c*48+(24 if r % 2 else 0) < 400) + rect(200, 110, 240, 220, "none", 0, 'stroke="#8a7c5a" stroke-width="5"') + rect(70, 360, 500, 70, "#a87f5a"))
card("petro", rect(70, 60, 500, 190, "#9db48b") + poly([(170, 180), (320, 80), (470, 180)], "#6b4630") + rect(200, 176, 240, 74, "#d9cda6") + rect(70, 250, 500, 170, "#5e4836") + rect(210, 280, 220, 120, "#f0dfa8") + "".join(line(398, 292+i*22, 424, 292+i*22, "#5e4836", 5) for i in range(5)) + circ(290, 386, 6, "#f2b75a") + circ(290, 380, 50, "#fff1c4", 'opacity=".5"'))
card("halyna", rect(70, 60, 500, 360, "#cfc4a4") + poly([(130, 230), (320, 90), (510, 230)], "#4c6f69") + rect(170, 226, 300, 190, "#e6dcc0") + rect(290, 300, 62, 116, "#4c6f69") + "".join(rect(x, 270, 60, 66, "#a9c8cf") + rect(x+27, 270, 5, 66, "#efe6d2") for x in (200, 384)) + "".join(circ(190+i*34, 410, 10, ("#b8443a", "#58707a", "#7f5a8c")[i % 3]) for i in range(9)))
card("name_note", g(paper(440, 280, "#f1e7cd", 9) + text(220, 130, "נתן בן שלמה", 78, "#2f3b58", "David", "middle", 'font-weight="bold"') + text(220, 200, "Natan  ben  Shlomo", 32, "#2f3b58", "Georgia", "middle", 'font-style="italic"'), "translate(100,90) rotate(2 220 140)"))
card("stone", rect(0, 330, 640, 150, "#6d7f58") + path("M220,340 V160 q0,-90 100,-90 q100,0 100,90 V340 z", "#8f8a7c") + path("M240,340 V166 q0,-74 80,-74 q80,0 80,74 V340 z", "#a39d8c") + "".join(rect(262, 220+i*22, 116, 5, "#7a7466", 2) for i in range(4)) + "".join(ell(250+i*34, 346, 16, 10, ("#c6c0ae", "#a8a291")[i % 2]) for i in range(5)))
# Hebrew names, laid under each gravestone's photo --------------------------------
NAMES = dict(lion="יהודה בן משה", deer="צבי בן יעקב", hands="אהרן בן יצחק הכהן", squirrel="שלמה בן דוד", stork="נתן בן שלמה", bird="ציפורה בת אברהם", bear="דוב בן נתן", candles="שרה בת מרדכי", pitcher="משה בן לוי הלוי")
import base64, io
from PIL import Image
STONES = dict(zip(("bird", "deer", "x"), (0, 0, 0)))
def strip(key, name): art(R+f"Names/{key}.png", 700, 150, paper(700, 150, "#ece2c8", len(key)) + text(346, 98, name, 72, "#3b342a", "David", "middle", 'font-weight="bold"'), 1, defs=pdef(700, 150))
for k, v in NAMES.items(): strip(k, v)
# Town map ----------------------------------------------------------------------
def townmap():
    w, h = 1500, 860; c = "#e8d9b2"; s = paper(w, h, c, 4, 10) + rect(28, 26, w-58, h-58, "none", 8, 'stroke="#8a5e41" stroke-width="4"') + rect(38, 36, w-78, h-78, "none", 6, 'stroke="#8a5e41" stroke-width="1.5"')
    s += path("M1494,560 C1330,560 1310,700 1180,730 C1060,760 1040,846 1030,846 H1494 Z", "#a9c3c0") + "".join(path(f"M{x},{y} q14,-8 28,0 q14,8 28,0", "none", 'stroke="#7fa09d" stroke-width="3"') for x, y in ((1220, 770), (1330, 690), (1390, 790), (1120, 810)))
    s += path("M120,700 C300,640 360,520 520,520 C660,520 700,440 860,440 C1010,440 1040,540 1220,560", "none", 'stroke="#b98a5e" stroke-width="22" stroke-linecap="round"') + path("M120,700 C300,640 360,520 520,520 C660,520 700,440 860,440 C1010,440 1040,540 1220,560", "none", 'stroke="#d8bd8c" stroke-width="12" stroke-linecap="round"')
    s += path("M860,440 C820,330 760,270 600,250 C480,236 400,220 320,250", "none", 'stroke="#b98a5e" stroke-width="22" stroke-linecap="round"') + path("M860,440 C820,330 760,270 600,250 C480,236 400,220 320,250", "none", 'stroke="#d8bd8c" stroke-width="12" stroke-linecap="round"')
    for x, y in ((90, 600), (150, 560), (210, 610), (70, 520), (180, 500), (260, 560)): s += poly([(x-24, y), (x+24, y), (x, y-66)], "#5d7f4a") + poly([(x-19, y-26), (x+19, y-26), (x, y-82)], "#6d8f58") + rect(x-4, y, 8, 12, "#6b4630")
    for x, y, r_ in ((430, 640, "#4c6f69"), (640, 610, "#8a4a37"), (720, 580, "#4c6f69"), (930, 560, "#8a4a37"), (1010, 330, "#4c6f69"), (460, 400, "#8a4a37"), (200, 330, "#4c6f69"), (740, 160, "#8a4a37")): s += poly([(x-28, y-24), (x, y-56), (x+28, y-24)], r_) + rect(x-20, y-24, 40, 26, "#e6dcc0")
    s += g(circ(0, 0, 46, "none", 'stroke="#8a5e41" stroke-width="3"') + "".join(g(poly([(-8, 0), (0, -62), (8, 0)], "#9c3b32" if a == 0 else "#8a5e41"), f"rotate({a})") for a in (0, 90, 180, 270)) + circ(0, 0, 7, c), "translate(1370,150)")
    return s
art(R+"UI/town_map.png", 1500, 860, townmap(), 1, defs=pdef(1500, 860))
def pin(name, body): art(R+f"UI/pin_{name}.png", 170, 150, body, 1.2)
pin("forest", poly([(20, 130), (80, 130), (50, 30)], "#4f7350") + poly([(84, 134), (150, 134), (117, 14)], "#5d7f4a") + rect(46, 128, 9, 16, "#6b4630") + rect(113, 132, 9, 14, "#6b4630"))
pin("street", poly([(10, 78), (84, 16), (158, 78)], "#4c6f69") + rect(28, 76, 112, 66, "#efe6d2") + rect(74, 100, 24, 42, "#4c6f69") + rect(40, 92, 22, 24, "#a9c8cf") + rect(110, 92, 22, 24, "#a9c8cf"))
pin("square", poly([(8, 60), (84, 20), (160, 60)], "#6d4336") + rect(20, 58, 130, 84, "#d3c29c") + path("M58,60 V34 q26,-34 54,0 V60 z", "#dccda9") + "".join(path(archpath(x, 116, 18, 46), "#a9c8cf") for x in (30, 122)) + path(archpath(70, 142, 28, 50), "#6b4630"))
pin("school", rect(16, 44, 138, 98, "#b9705a") + poly([(6, 48), (30, 16), (140, 16), (164, 48)], "#4c5a5c") + "".join(rect(x, y, 18, 24, "#a9c8cf") for x in (30, 58, 98, 126) for y in (58, 98)) + rect(74, 102, 22, 40, "#3f5f5a"))
pin("cemetery", "".join(path(f"M{x},142 V{y+20} q0,-20 20,-20 q20,0 20,20 V142 z", c_) for x, y, c_ in ((14, 60, "#8f8a7c"), (62, 36, "#a39d8c"), (112, 66, "#8f8a7c"))) + rect(6, 136, 158, 10, "#5d7f4a", 5))
# Logo ornament for the menu
art(R+"UI/ornament.png", 700, 90, "".join(rosette(350+dx, 45, r_, "#7d4a35", n, True, "#f0dcb4") for dx, r_, n in ((0, 42, 10), (-92, 28, 8), (92, 28, 8), (-160, 18, 6), (160, 18, 6))) + line(20, 45, 160, 45, "#7d4a35", 3) + line(540, 45, 680, 45, "#7d4a35", 3))
card("prayerbook", g(rect(0, 0, 330, 380, "#4b2f2a", 12) + rect(14, 14, 302, 352, "#6b4036", 8) + rect(30, 30, 270, 320, "none", 6, 'stroke="#c9a45c" stroke-width="4"') + text(165, 170, "סידור", 84, "#d9b76a", "David", "middle", 'font-weight="bold"') + rosette(165, 262, 44, "#c9a45c", 8, True, "#6b4036") + rect(326, 16, 14, 350, "#e6d7b0", 3), "translate(155,48) rotate(-4 165 190)"))
card("candlesticks", rect(70, 380, 500, 40, "#7a5138", 6) + "".join(g(ell(0, 0, 62, 16, "#a07c3a") + path("M-16,-6 q-16,-34 0,-60 q-20,-26 -8,-62 h48 q12,36 -8,62 q16,26 0,60 z", "#c79c4b") + ell(8, -130, 34, 10, "#d9b564") + rect(-3, -206, 22, 76, "#efe6d2", 3) + path("M-3,-190 q-8,20 -2,44 l4,10 z", "#fbf5e6") + path("M8,-206 v-14", "none", 'stroke="#3b2a22" stroke-width="3"'), f"translate({x},384)") for x in (235, 395)))
art(R+"UI/flame.png", 92, 184, path("M46,4 C78,70 90,104 82,138 C76,166 62,180 46,180 C30,180 16,166 10,138 C2,104 16,70 46,4 z", "#f0913f") + path("M46,54 C66,96 72,118 66,144 C62,164 54,174 46,174 C38,174 30,164 26,144 C20,118 26,96 46,54 z", "#ffd76a") + ell(46, 150, 11, 20, "#fff7d8"), 1)
art(R+"UI/glow.png", 256, 256, circ(128, 128, 128, "url(#gl)"), 1, defs='<radialGradient id="gl"><stop offset="0" stop-color="#fff" stop-opacity="1"/><stop offset=".35" stop-color="#fff" stop-opacity=".45"/><stop offset="1" stop-color="#fff" stop-opacity="0"/></radialGradient>')
art("Assets/Sprites/Story/World/shine.png", 256, 256, circ(128, 128, 128, "url(#gl)"), 1, defs='<radialGradient id="gl"><stop offset="0" stop-color="#ffe9a0" stop-opacity=".95"/><stop offset=".5" stop-color="#ffdf8a" stop-opacity=".4"/><stop offset="1" stop-color="#ffdf8a" stop-opacity="0"/></radialGradient>')
