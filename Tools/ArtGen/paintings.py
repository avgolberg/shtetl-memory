"""Prepares the generated paintings (Tools/ArtGen/paintings, made 2026-12-30 with gpt-image-2.5) for the game: cut-outs without
fringe, matching floors and colours, Ukrainian signs. Run: python Tools/ArtGen/paintings.py [filter]"""
import os, sys, numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter, ImageEnhance
from scipy import ndimage
SRC = os.path.join(os.path.dirname(os.path.abspath(__file__)), "paintings")
W, H = "Assets/Sprites/Story/World/", "Assets/Sprites/Interiors/House of Culture/Art/"
FLT = sys.argv[1] if len(sys.argv) > 1 else ""

def src(n): return Image.open(os.path.join(SRC, n + ".png"))
def save(im, path):
    if FLT in path: os.makedirs(os.path.dirname(path), exist_ok=True); im.save(path); print("ok", path, im.size)

def cut(n):
    """Transparent version: magenta removed (soft edge, colour spill cleaned), or the picture's own alpha"""
    im = src(n)
    a = np.asarray(im.convert("RGBA")).astype(float) / 255
    if im.mode != "RGBA" or a[:4, :, 3].mean() > .9:
        rgb = a[..., :3]; key = np.median(rgb[:6].reshape(-1, 3), 0)
        m = np.clip(np.minimum(rgb[..., 0], rgb[..., 2]) - rgb[..., 1], 0, 1); top = min(key[0], key[2]) - key[1]
        near = ndimage.binary_dilation(m > .6 * top, iterations=5)          # only next to the background: plums stay plum
        al = np.where(near, np.clip(1 - m / top * 1.12, 0, 1), 1)
        al = np.where(near, np.clip((ndimage.minimum_filter(al, 3) * .6 + al * .4 - .12) / .88, 0, 1), al)
        c = (rgb - (1 - al[..., None]) * key) / np.maximum(al[..., None], .05)
        sp = np.clip(np.minimum(c[..., 0], c[..., 2]) - c[..., 1], 0, 1) * near
        c[..., 0] -= sp; c[..., 2] -= sp
        a = np.dstack([np.clip(c, 0, 1), al])
    return Image.fromarray((a * 255).round().astype("uint8"), "RGBA")

def crop(im):
    return im.crop(im.getchannel("A").point(lambda v: 255 if v > 60 else 0).getbbox())

def big(im, w): return im.resize((w, round(im.height * w / im.width)), Image.LANCZOS).filter(ImageFilter.UnsharpMask(1.6, 45, 2))

def pieces(n, rows=2):
    """The separate things on a sheet, row by row"""
    im = cut(n); al = np.asarray(im)[..., 3] > 60
    lab, k = ndimage.label(ndimage.binary_dilation(al, iterations=9))
    boxes = [b for i, b in enumerate(ndimage.find_objects(lab), 1) if (al[b] & (lab[b] == i)).sum() > 1500]
    boxes.sort(key=lambda b: (int((b[0].start + b[0].stop) / 2 / im.height * rows), b[1].start))
    out = []
    for b in boxes: out.append(crop(im.crop((b[1].start, b[0].start, b[1].stop, b[0].stop))))
    return out

def sign(im, box, text, fill, size):
    """Text centred in box (given as parts of the picture)"""
    d = ImageDraw.Draw(im); x0, y0, x1, y1 = box[0]*im.width, box[1]*im.height, box[2]*im.width, box[3]*im.height
    f = ImageFont.truetype("C:/Windows/Fonts/georgiab.ttf", size)
    while d.textlength(text, f) > (x1 - x0) * .86: size -= 1; f = ImageFont.truetype("C:/Windows/Fonts/georgiab.ttf", size)
    d.text(((x0 + x1) / 2, (y0 + y1) / 2), text, fill=fill, font=f, anchor="mm")
    return im

def floor_at(im, line, to):
    """Moves the edge between wall and floor from one height to another (parts of the picture)"""
    w, h = im.size; a, b = round(line*h), round(to*h)
    out = Image.new("RGB", im.size); out.paste(im.crop((0, 0, w, a)).resize((w, b), Image.LANCZOS), (0, 0))
    out.paste(im.crop((0, a, w, h)).resize((w, h - b), Image.LANCZOS), (0, b)); return out

def match(im, ref, zones):
    """Shifts the colour of each horizontal zone to the mean of the same zone in ref, blended between the zones"""
    a, r = np.asarray(im).astype(float), np.asarray(ref).astype(float); h = a.shape[0]; ys = np.arange(h)
    mids, gains = [], []
    for y0, y1, xa, xr in zones:
        pick = lambda p, x: np.median(p[int(y0*h):int(y1*h), int(x[0]*p.shape[1]):int(x[1]*p.shape[1])].reshape(-1, 3), 0)
        mids += [y0*h, y1*h]; gains += [pick(r, xr) / pick(a, xa)] * 2
    g = np.stack([np.interp(ys, mids, [x[c] for x in gains]) for c in range(3)], 1)[:, None, :]
    return Image.fromarray(np.clip(a * g, 0, 255).astype("uint8"))

def grade(im, sat=1., light=1., contrast=1.):
    return ImageEnhance.Contrast(ImageEnhance.Brightness(ImageEnhance.Color(im).enhance(sat)).enhance(light)).enhance(contrast)

if __name__ == "__main__":
    save(big(grade(src("college").convert("RGB"), .82, .97), 2048), W + "college_interior.png")
    save(big(grade(src("library2").convert("RGB"), .92, 1.2, .92), 2048), W + "library_interior.png")
    west = floor_at(src("hall_west").convert("RGB"), .806, .765); east = floor_at(src("hall_east").convert("RGB"), .83, .765)
    east = match(east, west, [(.1, .5, (.35, .36), (.6, .66)), (.7, .73, (.34, .36), (.62, .68)), (.82, .98, (.2, .9), (.2, .9))])
    # one pair of equal pillars at the seam: the west one, mirrored, covers the east one
    w, h = west.size; strip = west.crop((round(.926*w), 0, w, round(.768*h))).transpose(Image.FLIP_LEFT_RIGHT); east.paste(strip, (0, 0))
    save(big(grade(west, .9), 2048), H + "C2_hall_west.png"); save(big(grade(east, .9), 2048), H + "C3_hall_east.png")
    for n in ("antiques", "fish", "fruit"): save(crop(cut("stall_" + n)).resize((1100, round(1100 * crop(cut("stall_" + n)).height / crop(cut("stall_" + n)).width)), Image.LANCZOS), W + f"stall_{n}.png")
    CREAM = (243, 230, 203)
    save(sign(big(crop(cut("f_hoc2")), 2040), (.385, .445, .62, .54), "Будинок культури", CREAM, 76), H + "C1_facade.png")
    save(sign(big(crop(cut("f_college")), 1900), (.412, .575, .588, .635), "Коледж мистецтв", (74, 48, 38), 46), W + "college_facade.png")
    save(sign(big(crop(cut("f_library")), 1700), (.395, .385, .605, .465), "Бібліотека", CREAM, 64), W + "library_facade.png")
    v = pieces("sheet_village"); print(len(v), "village pieces")
    for n, p in zip(("stork_nest", "well", "laundry", "beehives", "wattle_fence", "sunflowers", "bench_cat", "hand_cart"), v): save(p, W + n + ".png")
    p = pieces("sheet_props"); print(len(p), "props")
    for i, x in enumerate(p): print(i, x.size)
    names = [H + "C4a_oksana_desk.png", H + "C4b_workshop_table.png", H + "C4c_book_stand.png", H + "C7_notice_board.png", W + "mem_iron.png", W + "mem_violin.png", None, W + "mem_case.png", W + "mem_bundle.png"]
    if len(p) == 8: names.remove(None)
    for n, x in zip(names, p):
        if n: save(x.rotate(90, expand=True) if "violin" in n else x, n)
    save(v[1], H + "C7_well.png")
    save(src("doorpost").convert("RGB").resize((1200, 900), Image.LANCZOS), H + "C5a_doorpost_closeup.png")
    save(src("drawer").convert("RGB").resize((1200, 900), Image.LANCZOS), "Assets/Sprites/Interiors/Halyna House/drawer_open_top.png")
    save(big(src("letter_bg").convert("RGB"), 1920), "Assets/Resources/Story/UI/letter_background.png")
    t = pieces("sheet_town"); print(len(t), "town pieces")
    for n, p in zip(("bicycle", "bench", "lamp_post", "easel", "mem_scales", "stone_wall", "periwinkle", "planter"), t): save(p, W + n + ".png")
    for n, f in (("arch", "C5b_arch_closeup"), ("book", "C5c_book_closeup")): save(src(n).convert("RGB").resize((1200, 900), Image.LANCZOS), H + f + ".png")
    save(big(src("title").convert("RGB").transpose(Image.FLIP_LEFT_RIGHT), 2048), "Assets/Resources/Story/UI/title.png")
    # ---- outdoors: trees, village houses, plants, far streets
    P = W + "Painted/"
    for sheet, names in {"trees": "linden birch spruce oak apple willow bare poplar", "houses": "house_thatch house_log house_red house_blue",
                         "plants": "grass cornflowers bush poppies fern stones clover stump dry_grass blackberry leaves burdock"}.items():
        for n, x in zip(names.split(), pieces(sheet, 3 if sheet == "plants" else 2)): save(x, P + n + ".png")
    for n, x in zip(("far_town", "far_gardens"), pieces("backdrops")):
        a = np.asarray(x.convert("RGBa")).astype(float); o = 70; t = np.linspace(0, 1, o)[None, :, None]     # the ends melt into each other: repeats without a seam
        body = a[:, :-o].copy(); body[:, :o] = a[:, -o:] * (1 - t) + a[:, :o] * t
        x = Image.fromarray(body.round().astype("uint8"), "RGBa").convert("RGBA").resize((2048, round(2048 * x.height / (x.width - o))), Image.LANCZOS)
        save(x, P + n + ".png")

    # ---- ground: the shape of the old layers (colliders fit it), painted earth, grass edge or paving
    OLD = "Assets/Sprites/Background/background-elements-redux/Backgrounds/Elements/"
    def noise(h, w, sy, sx, rng):
        n = ndimage.gaussian_filter(rng.standard_normal((h, w)), (sy, sx), mode=("nearest", "wrap")); return n / n.std()
    def ground(old, name, base, grass=None, stones=0, paved=False, seed=1):
        rng = np.random.default_rng(seed); o = Image.open(OLD + old).convert("RGBA"); w = 2048; h = round(o.height * w / o.width)
        al = np.asarray(o.getchannel("A").resize((w, h), Image.LANCZOS)).astype(float) / 255
        top = np.argmax(al > .5, 0).astype(float); top = ndimage.gaussian_filter1d(top, 6, mode="wrap"); y = np.arange(h)[:, None]; d = y - top[None, :]
        tone = 1 + .016 * noise(h, w, 4, 22, rng) + .022 * noise(h, w, 16, 80, rng) + .012 * noise(h, w, .7, .7, rng) - .22 * np.clip(d / 420, 0, 1)
        tone += .07 * np.exp(-np.clip(d, 0, None) / 7)
        c = np.array(base, float)[None, None] * tone[..., None]
        if paved:
            row = 0; y0 = 5.
            while y0 < 440:
                rh = 11 + y0 * .075; n = max(6, round(w / (rh * 2.3))); cw = w / n; xs = np.arange(w)[None] + (row % 2) * cw / 2
                jit = rng.uniform(-.08, .08, n); shade = rng.uniform(.9, 1.1, n); warm = rng.uniform(-.03, .03, n)
                k = np.floor(xs / cw).astype(int) % n; fx = (xs / cw) % 1; fy = (d - y0) / rh; inside = (fy >= 0) & (fy < 1)
                ex = np.minimum(fx, 1 - fx) * cw; ey = np.minimum(fy, 1 - fy) * rh; edge = np.minimum(ex, ey)
                g = np.clip(edge / 2.2, 0, 1); lit = shade[k] * (1 + .06 * (1 - fy) - .05 * fy); fade = 1 - np.clip((y0 - 120) / 320, 0, 1) * .75
                f = 1 + (np.where(g < 1, .72 + .28 * g, 1) * lit - 1) * fade
                f = np.where(inside, f, 1); c *= np.dstack([f * (1 + np.where(inside, warm[k], 0)), f, f * (1 - np.where(inside, warm[k], 0))]); y0 += rh; row += 1
        im = Image.fromarray(np.clip(c, 0, 255).astype("uint8")).convert("RGBA"); im.putalpha(Image.fromarray((np.clip(d + 1, 0, 1) * 255).astype("uint8")))
        big_ = im.resize((w * 2, h * 2), Image.LANCZOS); dr = ImageDraw.Draw(big_)
        def wrapped(draw, x, r):
            for s in (-w, 0, w):
                if -r < x + s < w + r: draw(x + s)
        for _ in range(stones):
            x = rng.uniform(0, w); dd = 14 + rng.uniform(0, 1) ** 1.5 * 240; r = rng.uniform(2, 5) * (1 + dd / 140); yy = top[int(x)] + dd; q = rng.uniform(.82, 1.16)
            col = tuple(int(min(255, v * q)) for v in base) + (255,); dk = tuple(int(v * .74) for v in base) + (255,)
            wrapped(lambda X: (dr.ellipse([(X - r) * 2, (yy - r * .5) * 2, (X + r) * 2, (yy + r * .62) * 2], fill=dk), dr.ellipse([(X - r) * 2, (yy - r * .55) * 2, (X + r) * 2, (yy + r * .42) * 2], fill=col)), x, r)
        if grass:
            for layer in range(2):
                for _ in range(2600):
                    x = rng.uniform(0, w); hh = rng.uniform(5, 13 if layer else 17) * (1 + .5 * np.sin(x / w * 44) * np.sin(x / w * 19)); lean = rng.uniform(-5, 5); q = rng.uniform(.8, 1.0) if not layer else rng.uniform(.95, 1.22)
                    col = tuple(int(min(255, v * q)) for v in grass) + (255,); yy = top[int(x)] + rng.uniform(1, 9); b = rng.uniform(1.4, 2.6)
                    wrapped(lambda X: dr.polygon([((X - b) * 2, yy * 2), ((X + b) * 2, yy * 2), ((X + lean) * 2, max(0, yy - hh) * 2)], fill=col), x, 12)
        save(big_.resize((w, h), Image.LANCZOS), P + name + ".png")
    G1, G2 = "groundLayer1.png", "groundLayer2.png"
    ground(G1, "ground_forest", (146, 116, 86), (118, 132, 78), 130, seed=1);   ground(G1, "back_forest", (134, 146, 96), (122, 138, 84), 0, seed=2)
    ground(G1, "ground_village", (176, 138, 104), (128, 138, 82), 150, seed=3); ground(G1, "back_village", (150, 154, 104), (138, 146, 92), 0, seed=4)
    ground(G1, "ground_cemetery", (122, 112, 86), (104, 116, 76), 90, seed=5);  ground(G1, "back_cemetery", (118, 127, 90), (108, 120, 80), 0, seed=6)
    ground(G1, "ground_square", (182, 164, 142), None, 0, True, seed=7);        ground(G1, "back_square", (188, 170, 142), (150, 152, 108), 60, seed=8)
    ground(G2, "hill", (160, 170, 132), (150, 162, 120), 0, seed=9)
    # ---- flowers to pick (one plant, three colours), a leaf and the soft edge shade
    import colorsys
    f = pieces("plants", 3)[3]; a = np.asarray(f).astype(float) / 255; rgb = a[..., :3]
    red = (rgb[..., 0] > .42) & (rgb[..., 0] > rgb[..., 1] * 1.9) & (rgb[..., 0] > rgb[..., 2] * 1.5)
    soft = ndimage.gaussian_filter(red.astype(float), .8)[..., None]; v = rgb.max(-1, keepdims=True)
    for n, c in (("red", None), ("blue", (.33, .52, 1.)), ("purple", (.72, .42, .95))):
        out = rgb if c is None else rgb * (1 - soft) + np.clip(v * np.array(c) + .06, 0, 1) * soft
        save(Image.fromarray((np.dstack([np.clip(out, 0, 1), a[..., 3]]) * 255).astype("uint8"), "RGBA"), W + f"flower_{n}.png")
    im = Image.new("RGBA", (512, 512)); d = ImageDraw.Draw(im); pts = []
    for s_ in (1, -1):
        r_ = [(256 + s_ * 120 * np.sin(np.pi * t) ** .8 * (1 - .35 * t), 60 + 340 * t) for t in np.linspace(0, 1, 40)]; pts += r_ if s_ == 1 else r_[::-1]
    d.polygon(pts, fill=(235, 235, 235, 255)); d.polygon([p for p in pts[:40]] + [(256, 400), (256, 60)], fill=(255, 255, 255, 255)); d.line([(256, 70), (256, 470)], fill=(190, 190, 190, 255), width=9)
    save(im.resize((64, 64), Image.LANCZOS), "Assets/Resources/Story/UI/leaf.png")
    yy, xx = np.mgrid[-1:1:288j, -1:1:512j]; v = np.clip((np.hypot(xx * .92, yy * .98) - .62) / .75, 0, 1) ** 1.6
    save(Image.fromarray(np.dstack([np.full(v.shape + (3,), 255), v * 255]).astype("uint8"), "RGBA"), "Assets/Resources/Story/UI/vignette.png")
    # ---- hidden objects, the pictures on the Family Story board
    M = W + "Clutter/"
    names = "book letter wallet tin wool scissors spoon pen handkerchief watch postcards thread magnifier mirror scarf bell".split()
    q = pieces("clutter", 4); print(len(q), "clutter")
    for n, x in zip(names, q):
        if n == "magnifier":                                   # glass, not the pink behind it
            a = np.asarray(x).astype(float); pink = np.clip((np.minimum(a[..., 0], a[..., 2]) - a[..., 1]) / 90, 0, 1)[..., None]
            a[..., :3] = a[..., :3] * (1 - pink) + np.array([206, 218, 214]) * pink; a[..., 3:] *= 1 - .45 * pink; x = Image.fromarray(a.astype("uint8"), "RGBA")
        save(x, M + n + ".png")
    save(src("boxbg").convert("RGB").resize((1600, 1000), Image.LANCZOS), M + "box_inside.png")
    crown = src("trees").convert("RGBA"); lin = pieces("trees")[0]; c = lin.crop((95, 60, 305, 191)).convert("RGBA"); bgc = Image.new("RGBA", c.size, (70, 84, 48, 255)); bgc.alpha_composite(c)
    save(grade(bgc.convert("RGB").resize((1600, 1000), Image.BICUBIC).filter(ImageFilter.GaussianBlur(9)), .9, .72), M + "tree_inside.png")
    V = "Assets/Resources/Story/Evidence/"; cards = src("cards").convert("RGB"); cw, ch = cards.width / 3, cards.height / 2
    def card(i): x, y = i % 3 * cw + 12, i // 3 * ch + 12; k = cards.crop((round(x), round(y), round(x + cw - 24), round(y + ch - 24))); return fit(k)
    def fit(k): h = round(k.width * .75); t = (k.height - h) // 2; return k.crop((0, t, k.width, t + h)).resize((640, 480), Image.LANCZOS)
    for i, n in enumerate(("habits", "passport", "envelope", "semen_words", "petro", "notebook")): save(card(i), V + n + ".png")
    linen = src("boxbg").convert("RGB").crop((190, 190, 1340, 860)).resize((840, 490)).crop((100, 5, 740, 485))
    G = "Assets/Sprites/Items/GenericItems/PNG/Colored/"
    for n, f, h in (("prayerbook", "siddur", 400), ("candlesticks", "candles", 400)):
        o = crop(Image.open(G + f + ".png").convert("RGBA")); o = o.resize((round(o.width * h / o.height), h), Image.LANCZOS); k = linen.convert("RGBA")
        sh = Image.new("RGBA", k.size); sh.paste((50, 30, 15, 120), ((640 - o.width) // 2 + 10, 52), o.getchannel("A")); k.alpha_composite(sh.filter(ImageFilter.GaussianBlur(9))); k.alpha_composite(o, ((640 - o.width) // 2, 40)); save(k.convert("RGB"), V + n + ".png")
    k = Image.new("RGBA", (640, 480), (190, 208, 214, 255)); g = pieces("backdrops")[1]; g = g.resize((round(g.width * .95), round(g.height * .95))); k.alpha_composite(g.crop((300, 0, 940, g.height)), (0, 130))
    ImageDraw.Draw(k).rectangle([0, 385, 640, 480], fill=(134, 148, 100, 255)); o = pieces("houses")[2].transpose(Image.FLIP_LEFT_RIGHT); o = o.resize((520, round(o.height * 520 / o.width)), Image.LANCZOS); k.alpha_composite(o, (60, 430 - o.height)); save(k.convert("RGB"), V + "halyna.png")
    save(src("letter_bg").convert("RGB").crop((200, 0, 1352, 864)).resize((640, 480), Image.LANCZOS), V + "letter.png")
