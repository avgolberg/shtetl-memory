from core import *
O = "Assets/Sprites/Story/World/"
WOOD, DK = "#8a5e41", "#5e3e2c"
def stall(goods, c1, c2, w=640):
    h = 520; s = rect(40, 120, 18, 390, DK) + rect(w-58, 120, 18, 390, DK)
    s += rect(58, 150, w-116, 170, "#3f2a1f", 0, 'opacity=".28"')
    s += goods
    s += rect(24, 330, w-48, 22, "#a4754f", 3) + rect(36, 352, w-72, 158, WOOD) + "".join(rect(36, 352+k*40, w-72, 4, shade(WOOD, .82)) for k in range(1, 4))
    n = 10; sw = (w-20)/n
    for i in range(n):
        x = 10+i*sw; c = c1 if i % 2 else c2
        s += poly([(x+(w/2-x)*.12, 40), (x+sw+(w/2-x-sw)*.12, 40), (x+sw, 130), (x, 130)], c) + path(f"M{x:.1f},130 h{sw:.1f} v14 a{sw/2:.1f},{sw/2*.8:.1f} 0 0 1 -{sw:.1f},0 z", shade(c, .88))
    return s + rect(w*.06, 30, w*.88, 14, DK, 4)
def apple(x, y, c): return circ(x, y, 13, c) + circ(x-4, y-4, 4, shade(c, 1.35)) + line(x, y-12, x+3, y-19, DK, 3)
def crate(x, y, w, c, n=5): return "".join(apple(x+18+i*(w-36)/(n-1), y-6-(8 if i % 2 else 0), c) for i in range(n)) + rect(x, y, w, 46, "#a4754f", 2) + rect(x, y+20, w, 4, DK)
g1 = crate(70, 284, 140, "#b8443a") + crate(226, 284, 140, "#8fa24e") + crate(382, 284, 160, "#d08a3c") + "".join(line(110+i*70, 150, 110+i*70, 176, "#cdb98c", 3) + "".join(circ(110+i*70+dx, 180+dy, 9, "#efe0c0") for dx, dy in ((0, 0), (-8, 13), (8, 13), (0, 26))) for i in range(7))
art(O+"stall_fruit.png", 640, 520, stall(g1, "#9c3b32", "#efe6d2"), 1.2)
def fish(x, y, s=1, c="#8fa3a8"): return g(ell(0, 0, 46, 15, c) + poly([(38, 0), (66, -15), (66, 15)], c) + ell(-4, 5, 34, 8, shade(c, 1.4)) + circ(-32, -3, 3, "#2b2b2f") + path("M-20,-9 q8,9 0,18", "none", 'stroke="#6d8085" stroke-width="2.5"'), f"translate({x},{y}) scale({s})")
g2 = rect(70, 296, 230, 34, "#dfe6e6", 4) + fish(130, 288) + fish(222, 292, .95, "#9fb0a2") + fish(170, 276, .9) + rect(400, 200, 8, 120, "#7b8184") + rect(350, 210, 108, 6, "#7b8184") + path("M330,250 h50 q-6,22 -25,22 q-19,0 -25,-22 z", "#b98a3e") + path("M428,250 h50 q-6,22 -25,22 q-19,0 -25,-22 z", "#b98a3e") + line(355, 214, 332, 250, "#b98a3e", 2) + line(355, 214, 378, 250, "#b98a3e", 2) + line(453, 214, 430, 250, "#b98a3e", 2) + line(453, 214, 476, 250, "#b98a3e", 2) + rect(380, 314, 48, 16, DK, 3) + rect(500, 256, 70, 74, "#7a5138", 6) + rect(500, 272, 70, 5, "#55433a") + rect(500, 308, 70, 5, "#55433a")
art(O+"stall_fish.png", 640, 520, stall(g2, "#3f6b66", "#efe6d2"), 1.2)
def junk():
    s = "".join(rect(66+i*84, 154, 66, 60, "#7d5439", 2) + rect(74+i*84, 162, 50, 44, c) for i, c in enumerate(("#a9c8cf", "#d8c08a", "#9db48b", "#c98a7a", "#58707a", "#e2d8bf")))
    s += path("M84,330 v-58 q0,-20 26,-20 q26,0 26,20 v58 z", "#b98a3e") + rect(98, 236, 24, 18, "#a87a34", 3) + path("M76,270 q-22,10 0,34", "none", 'stroke="#b98a3e" stroke-width="7"') + rect(94, 206, 32, 32, "#c99b4c", 14)
    s += rect(170, 296, 90, 34, "#5e3e2c", 3) + circ(215, 280, 34, "#caa35a") + circ(215, 280, 26, "#f1e7cd") + line(215, 280, 215, 262, DK, 3) + line(215, 280, 228, 286, DK, 3)
    s += "".join(rect(280+i*4, 318-i*13, 96, 13, c) for i, c in enumerate(("#9c3b32", "#3f6b66", "#b98a3e"))) + path("M420,330 l-14,-60 q34,-22 68,0 l-14,60 z", "#7b8184") + ell(440, 266, 34, 9, "#5e6366")
    s += path("M510,330 q-10,-40 14,-52 q-18,-24 6,-40 h20 q24,16 6,40 q24,12 14,52 z", "#58707a") + ell(540, 238, 14, 4, "#3f5258")
    return s
art(O+"stall_antiques.png", 640, 520, stall(junk(), "#b98a3e", "#efe6d2"), 1.2)
# objects on the antiques cloth that wake a memory
def ob(name, w, h, b): art(O+name+".png", w, h, b, 1.5)
ob("mem_iron", 220, 180, path("M20,150 q0,-60 90,-62 h84 l10,62 z", "#4d5054") + rect(14, 148, 194, 14, "#6d7175", 4) + path("M64,92 q0,-56 54,-56 q54,0 54,54", "none", 'stroke="#5e3e2c" stroke-width="15"') + "".join(circ(60+i*28, 128, 6, "#2b2b2f") for i in range(5)) + rect(150, 64, 18, 26, "#6d7175", 3))
ob("mem_violin", 340, 130, g(path("M20,0 C20,-36 60,-46 88,-28 Q104,-20 120,-28 C150,-44 178,-30 178,0 C178,30 150,44 120,28 Q104,20 88,28 C60,46 20,36 20,0 Z", "#9a5a30") + path("M34,0 C34,-26 62,-34 88,-18 Q104,-10 120,-18 C146,-32 166,-22 166,0 C166,22 146,32 120,18 Q104,10 88,18 C62,34 34,26 34,0 Z", "#b06a3a") + rect(120, -6, 160, 12, "#3b2a22", 3) + path("M280,-7 q34,-6 36,8 q-2,14 -20,8 z", "#5e3e2c") + rect(92, -14, 6, 28, "#e2c890") + "".join(line(40, y, 288, y, "#efe6d2", 1.2) for y in (-3, 0, 3)) + path("M80,-18 q8,6 2,12 M80,18 q8,-6 2,-12", "none", 'stroke="#3b2a22" stroke-width="3"'), "translate(4,62) rotate(-6)"))
ob("mem_scales", 240, 220, rect(112, 40, 14, 150, "#a87a34") + poly([(74, 208), (164, 208), (140, 186), (98, 186)], "#8f6528") + rect(24, 44, 190, 9, "#b98a3e", 4) + circ(119, 40, 12, "#c99b4c") + "".join(line(x+dx, 100, x, 50, "#b98a3e", 2.5) for x in (36, 202) for dx in (-26, 26)) + "".join(path(f"M{x-32},100 h64 q-6,28 -32,28 q-26,0 -32,-28 z", "#c99b4c") for x in (36, 202)))
ob("mem_case", 260, 190, rect(16, 50, 228, 126, "#7a4a33", 10) + rect(16, 104, 228, 8, "#5b3827") + path("M96,50 v-22 q0,-14 14,-14 h40 q14,0 14,14 v22", "none", 'stroke="#5b3827" stroke-width="11"') + "".join(rect(x, 40, 16, 140, "#96603f", 2) for x in (52, 192)) + rect(118, 96, 26, 26, "#d1a954", 3) + rect(36, 28, 40, 24, "#9c3b32", 2, 'transform="rotate(-8 56 40)"') + rect(176, 26, 44, 24, "#3f6b66", 2, 'transform="rotate(6 198 38)"'))
ob("mem_bundle", 220, 170, path("M20,160 q-10,-70 50,-84 q40,-14 84,0 q60,18 50,84 z", "#e8dfca") + path("M20,160 q0,-40 20,-60 M110,160 v-88 M200,160 q0,-40 -22,-62", "none", 'stroke="#cbbf9f" stroke-width="5"') + path("M96,80 q-52,-50 -30,-60 q26,-6 44,52 q18,-58 46,-50 q18,12 -34,60 z", "#d9cdb0") + rect(20, 136, 184, 8, "#58707a", 0, 'opacity=".7"') + rect(18, 150, 188, 5, "#58707a", 0, 'opacity=".7"'))
# signpost: arms are lettered in Unity
def sign(two=False):
    s = rect(104, 60, 22, 430, "#6b4630", 3) + rect(98, 50, 34, 18, "#7d5439", 4) + path("M60,490 q20,-34 56,-30 q40,-6 62,30 z", "#6d7f58")
    s += poly([(30, 90), (250, 90), (296, 126), (250, 162), (30, 162)], "#a4754f") + poly([(40, 98), (246, 98), (282, 126), (246, 154), (40, 154)], "#b98a5e")
    s += circ(44, 126, 4, DK) + circ(236, 126, 4, DK)
    return s
art(O+"signpost.png", 310, 492, sign(), 1.3)
art(O+"lamp_post.png", 120, 560, rect(54, 90, 12, 460, "#3f4547") + rect(40, 536, 40, 18, "#33383a", 3) + rect(48, 440, 24, 10, "#33383a", 2) + path("M36,30 h48 l-8,62 h-32 z", "#f3dd9c") + path("M36,30 h48 l-8,62 h-32 z", "none", 'stroke="#3f4547" stroke-width="6"') + poly([(28, 32), (92, 32), (60, 4)], "#3f4547"), 1.2)
art(O+"bench.png", 360, 170, "".join(rect(10, 20+k*28, 340, 18, "#a4754f", 4) for k in range(2)) + rect(4, 88, 352, 18, "#b5835a", 4) + "".join(rect(x, 14, 12, 150, "#55433a", 3) for x in (44, 304)) + "".join(rect(x, 100, 12, 64, "#3f3029", 3) for x in (70, 278)), 1.2)
art(O+"bicycle.png", 400, 250, "".join(circ(x, 170, 68, "none", 'stroke="#3b3b3f" stroke-width="9"') + circ(x, 170, 7, "#6d7175") + "".join(g(line(0, -64, 0, 64, "#9aa0a3", 1.6), f"translate({x},170) rotate({a})") for a in range(0, 180, 30)) for x in (86, 314)) + "".join(line(*p, "#3f6b66", 10) for p in ((86, 170, 160, 82), (160, 82, 274, 78), (274, 78, 196, 172), (196, 172, 86, 170), (160, 70, 196, 172), (268, 48, 314, 170))) + rect(130, 58, 58, 13, "#5e3e2c", 7) + path("M268,48 q26,-20 46,2", "none", 'stroke="#3b3b3f" stroke-width="8"') + circ(196, 172, 15, "none", 'stroke="#6d7175" stroke-width="6"') + rect(290, 78, 62, 42, "#b98a5e", 5), 1.2)
art(O+"pebble.png", 120, 80, path("M10,60 q-6,-38 40,-46 q54,-6 60,30 q4,28 -46,28 q-46,4 -54,-12 z", "#a8a291") + path("M26,38 q18,-18 48,-14", "none", 'stroke="#c6c0ae" stroke-width="7" stroke-linecap="round"'), 1.2)
art(O+"cemetery_gate.png", 620, 470, "".join(rect(x, 90, 66, 372, "#8f8a7c", 3) + rect(x-10, 76, 86, 24, "#a39d8c", 4) + circ(x+33, 58, 20, "#a39d8c") + "".join(rect(x+(6 if r % 2 else 26), 116+r*44, 30, 18, "#807b6e", 2) for r in range(8)) for x in (30, 524)) + path("M98,120 Q310,20 522,120", "none", 'stroke="#4a4f50" stroke-width="12"') + path("M98,146 Q310,50 522,146", "none", 'stroke="#4a4f50" stroke-width="6"') + g("".join(line(x, y0, x, 456, "#4a4f50", 8) + poly([(x-7, y0), (x+7, y0), (x, y0-22)], "#4a4f50") for x, y0 in ((116, 220), (142, 206), (168, 200), (194, 206), (220, 220))) + rect(108, 250, 122, 8, "#4a4f50") + rect(108, 420, 122, 8, "#4a4f50")) + "".join(path(f"M{x},462 q8,-44 -8,-60 M{x},462 q2,-40 16,-52 M{x},462 q-10,-24 -26,-30", "none", 'stroke="#5d6f4e" stroke-width="6" stroke-linecap="round"') for x in (96, 514, 590)), 1.2)
